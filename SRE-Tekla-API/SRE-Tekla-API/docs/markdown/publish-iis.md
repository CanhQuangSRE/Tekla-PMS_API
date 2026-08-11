Để triển khai hệ thống gồm **Web API (.NET 8)** và **Tekla Agent (.NET 4.8)** lên IIS (Internet Information Services),  cần lưu ý một điểm **rực kỳ quan trọng về mặt kiến trúc**:

> **LƯU Ý QUAN TRỌNG VỀ TEKLA STRUCTURES API:**
> * **`SRE-Tekla-API` (.NET 8 Web API)**: Triển khai lên IIS dưới dạng **IIS Web Application** như thông thường.
> * **`TeklaAgent` (.NET Framework 4.8)**: **KHÔNG NÊN** host trực tiếp dưới dạng Web Site trên IIS. Nguyên nhân là IIS App Pool chạy như một **Windows Background Service** (không có Desktop Session/UI Interactive User), trong khi Tekla Open API yêu cầu kết nối với một tiến trình `tekla_structures.exe` đang chạy trong **User Desktop Session**.
> * **Giải pháp chuẩn chuẩn hóa**: Host **TeklaAgent** dạng **Console App / Windows Service (chạy dưới User Session)** hoặc cấu hình IIS App Pool chạy bằng chính User Account đang mở Tekla Structures.
> 
> 

Dưới đây là hướng dẫn chi tiết cách cấu hình Publish cả 2 ứng dụng lên máy chủ/máy làm việc có IIS.

---

## PHẦN 1: Publish `SRE-Tekla-API` (.NET 8) lên IIS

### Bước 1: Cài đặt IIS & ASP.NET Core Hosting Bundle

1. Bật tính năng IIS trên Windows (*Control Panel -> Programs -> Turn Windows features on or off -> World Wide Web Services*).
2. Tải và cài đặt **[ASP.NET Core 8.0 Hosting Bundle](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)** (Bắt buộc phải cài để IIS hiểu được .NET 8 Kestrel).
	Truy cập link > Ctrl + F Hosting Bundle > Chọn **Hosting Bundle** > Download > Run Installer.
3. Reset IIS qua Command Prompt (Admin): `iisreset`.

### Bước 2: Publish Web API từ Visual Studio

1. Chuột phải vào dự án `SRE-Tekla-API` ➔ Chọn **Publish...**
2. Target: **Folder** ➔ Đường dẫn ví dụ: `C:\inetpub\wwwroot\SRE-Tekla-API`
3. Configuration: `Release` | Target Framework: `net8.0`| x64 | Deployment Mode: `Framework-dependent`.
4. Bấm **Publish**.

### Bước 3: Cấu hình Site / App trên IIS Manager

1. Mở **IIS Manager** (`inetmgr`).
2. Vào **Application Pools** ➔ Thêm mới:
* **Name**: `SRE_API_AppPool`
* **.NET CLR Version**: `No Managed Code` (Vì .NET 8 tự quản lý runtime).


3. Chuột phải vào **Sites** ➔ **Add Website...**:
* **Site name**: `SRE-Tekla-API`
* **Application pool**: Chọn `SRE_API_AppPool`
* **Physical path**: `C:\inetpub\wwwroot\SRE-Tekla-API`
* **Binding**: Port `5000` (hoặc port bất kỳ  chọn).



---

## PHẦN 2: Cấu hình `TeklaAgent` (.NET Framework 4.8)

Do `TeklaAgent` của  dùng **`HttpListener`** trực tiếp để lắng nghe port `8080`,  có **2 cách triển khai**:

---

### 🔹 CÁCH 1: Triển khai dạng Windows Service / Startup App 
Đây là cách ổn định nhất vì `HttpListener` tự bản thân nó đã là một HTTP Server mini, không bắt buộc phải nấp sau IIS.

1. Publish/Build dự án `TeklaAgent` ở chế độ **Release**.
2. Copy toàn bộ thư mục `bin/Release` sang máy chạy Tekla (ví dụ: `C:\TeklaAgent`).
3. Đăng ký cho phép `HttpListener` lắng nghe Port 8080 mà không cần quyền Administrator bằng lệnh **Command Prompt (Run as Administrator)**:
```cmd
netsh http add urlacl url=http://localhost:8080/ user=Everyone

```


4. Tạo file `.bat` để tự động chạy `TeklaAgent.exe` cùng Windows Startup khi user làm việc đăng nhập vào máy.

---

### CÁCH 2: Nếu BẮT BUỘC phải đưa `TeklaAgent` vào IIS

Nếu quy định công ty bắt buộc mọi API phải qua IIS quản lý,  phải cấu hình IIS App Pool chạy dưới dạng **Interactive User Identity**:

1. Đưa thư mục Build `TeklaAgent` vào IIS Site mới (Ví dụ: Port `8080`).
2. Trong IIS Manager ➔ **Application Pools** ➔ Chọn AppPool của TeklaAgent ➔ **Advanced Settings...**:
* **.NET CLR Version**: `.NET CLR Version v4.0.30319`
* **Identity**: Chuyển từ `ApplicationPoolIdentity` sang **`Custom account`**.
* Điền Tài khoản & Mật khẩu của **Windows User đang dùng để mở Tekla Structures**.


3. **Bật Load User Profile**: Tìm mục `Load User Profile` ➔ Chọn `True`.

---

## PHẦN 3: Cấu hình CORS & Chuỗi kết nối (Connection Strings)

Sau khi đưa lên IIS, nhớ cập nhật file `appsettings.json` / `appsettings.Production.json` của `SRE-Tekla-API`:

1. **Chuỗi kết nối SQL Server**:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=YOUR_SERVER_NAME;Database=SRE_Tekla_DB;Integrated Security=True;TrustServerCertificate=True;"
}

```


2. **Cấu hình Agent URL**:
Xác định URL của `TeklaAgent` mà Web API sẽ gọi tới (nếu cùng máy là `http://localhost:8080/api`).

---

## BƯỚC KIỂM TRA LẠI (CHECKLIST)

| Hạng mục | Đường dẫn Test | Kết quả mong đợi |
| --- | --- | --- |
| **Web API Connection** | `http://localhost:5000/swagger` | Hiển thị bảng điều khiển Swagger UI |
| **Agent Direct Check** | `http://localhost:8080/` | Trả về JSON `{"isConnected": true, "message": "Tekla Agent Active"}` |
| **UDA API Check** | `POST http://localhost:5000/api/Uda/get-by-tab` | Trả về mảng thuộc tính UDA từ file `.inp` |