Mô hình thiết kế API chuẩn cho Tekla :

---

### Kiến trúc tổng quan (Architecture)

1. **API Service (ASP.NET Core Web API):** Đóng vai trò là Server nhận request HTTP (GET, POST) từ Client (Web React, Mobile App, Postman...).
2. **Tekla Bridge / Engine:** Server này chạy trực tiếp trên máy máy tính/server **đã cài Tekla Structures và có License**. Khi API được gọi, nó sử dụng `Tekla.Structures.Model.dll` để truy vấn/ghi dữ liệu vào Tekla.

---

### Hướng dẫn từng bước dựng RESTful API cho Tekla

#### Tạo dự án ASP.NET Core Web API (.NET 8 hoặc .NET Framework 4.8)

> **Lưu ý quan trọng:** Để tương thích tốt nhất với Tekla OpenAPI DLLs hiện tại, nên tạo Project **ASP.NET Core Web API** với Target Framework là **.NET Framework 4.8** hoặc **.NET 8** (nếu dùng Tekla phiên bản mới tương thích).

1. Mở Visual Studio -> **Create a new project**.
2. Chọn **ASP.NET Core Web API**.
3. Add Reference (Project -> Dependencies -> Add Project Reference) tới các file DLL của Tekla (trong thư mục cài đặt Tekla, ví dụ `Tekla\2023.0\nt\bin\plugins`):
* `Tekla.Structures.dll`
* `Tekla.Structures.Model.dll`

