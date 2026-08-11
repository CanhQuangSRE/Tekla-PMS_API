Dưới đây là hướng dẫn chi tiết từng bước để tạo và cấu hình các **API Request trên Postman** để kiểm thử (test) tính năng **Phân quyền (RBAC)** và **Truy vấn UDA theo Tab Name** vừa lập trình.

---

## 🛠️ Chuẩn bị chung trong Postman

1. Mở Postman, chọn **Workspaces** ➔ **Create Workspace** (đặt tên ví dụ: `Tekla API Testing`).
2. Chọn nút **New ➔ Collection** (đặt tên: `SRE-Tekla-API`).
3. Tạo 1 **Environment** (hoặc dùng biến Collection Variable) để lưu Token và URL cho tiện:
* `base_url`: `http://localhost:5000` *(Địa chỉ Web API .NET 8 hiện tại)*
* `token`: *(Sẽ tự động hoặc dán thủ công sau khi Login)*



---

## 🔑 BƯỚC 1: Đăng ký & Đăng nhập (Lấy JWT Token)

### 1.1. API Đăng ký (Register)

* **Method**: `POST`
* **URL**: `{{base_url}}/api/Auth/register`
* **Headers**: `Content-Type: application/json`
* **Body** (`raw` ➔ `JSON`):
```json
{
  "username": "admin_user",
  "email": "admin@sre.com",
  "password": "Password123!"
}

```


* **Thực hiện**: Bấm **Send**. *(Response nhận được `200 OK`)*.

---

### 1.2. API Đăng nhập (Login)

* **Method**: `POST`
* **URL**: `{{base_url}}/api/Auth/login`
* **Headers**: `Content-Type: application/json`
* **Body** (`raw` ➔ `JSON`):
```json
{
  "username": "admin_user",
  "password": "Password123!"
}

```


* **Thực hiện**: Bấm **Send**.
* **Kết quả**: Sẽ nhận được Response chứa chuỗi Token:
```json
{
  "token": "eyJhbGciOiJIUzI1NiR5cCI6...",
  "username": "admin_user",
  "role": "User"
}

```



**Copy toàn bộ chuỗi `token` này** để gắn vào Authorization cho các Request bên dưới.

---

## 🛡️ BƯỚC 2: Test API Phân quyền (UserController & Authorize)

*(Mặc định khi đăng ký mới, Role sẽ là `User`. Vào SQL Server đổi trực tiếp cột `Role` của user này thành `Admin`, sau đó **Login lại** để lấy Token mới chứa Role Admin).*

### 2.1. API Lấy danh sách Người dùng (Chỉ Admin)

* **Method**: `GET`
* **URL**: `{{base_url}}/api/User`
* **Authorization Tab**:
* **Type**: `Bearer Token`
* **Token**: *[Dán chuỗi JWT Token của Admin vào đây]*


* **Thực hiện**: Bấm **Send**.
* **Kịch bản kiểm thử**:
* **Nếu Dùng Token Admin**: Trả về `200 OK` + Danh sách User.
* **Nếu Dùng Token User thường**: Trả về `403 Forbidden` *(Từ chối truy cập vì không đủ quyền Admin)*.
* **Nếu Không truyền Token**: Trả về `401 Unauthorized`.



---

### 2.2. API Nâng/Hạ quyền Role người dùng (Chỉ Admin)

* **Method**: `PUT`
* **URL**: `{{base_url}}/api/User/change-role`
* **Authorization Tab**: `Bearer Token` ➔ *[Token của Admin]*
* **Headers**: `Content-Type: application/json`
* **Body** (`raw` ➔ `JSON`):
```json
{
  "userId": 2,
  "newRole": "BIMManager"
}

```


* **Thực hiện**: Bấm **Send** ➔ Trả về `200 OK` kèm thông báo đã cập nhật Role thành công.

---

## BƯỚC 3: Test API Truy vấn UDA theo Tab Name (`/api/Uda/get-by-tab`)

API này yêu cầu người dùng phải Đăng nhập (truyền JWT Token) và sẽ kết nối tới `TeklaAgent` (đang chạy cổng `8080`) để đọc file `objects.inp`.

> **Lưu ý**: Hãy đảm bảo **`TeklaAgent.exe` đang chạy** trước khi gửi Request này!

### 3.1. API Lấy danh sách thuộc tính UDA theo Tab (Không lấy giá trị Part)

* **Method**: `POST`
* **URL**: `{{base_url}}/api/Uda/get-by-tab`
* **Authorization Tab**: `Bearer Token` ➔ *[Token đã đăng nhập]*
* **Headers**: `Content-Type: application/json`
* **Body** (`raw` ➔ `JSON`):
```json
{
  "tabName": "pipe_attributes"
}

```


* **Thực hiện**: Bấm **Send**.
* **Kịch bản Response mẫu (`200 OK`)**:
```json
{
  "rawTabId": "pipe_attributes",
  "displayTabName": "SRE Pipe",
  "attributes": [
    {
      "attributeName": "pipe_type",
      "label": "Pipe Type",
      "dataType": "option",
      "options": [
        "Seamless",
        "Welded",
        "Spiral"
      ],
      "defaultIndex": 0,
      "currentValue": null
    },
    {
      "attributeName": "pipe_pressure",
      "label": "Working Pressure",
      "dataType": "string",
      "options": [],
      "defaultIndex": 0,
      "currentValue": null
    }
  ]
}

```



---

### 3.2. API Lấy thuộc tính UDA + Đọc giá trị thực tế của 1 Part trong Tekla Model

*(Nếu đang mở Tekla Structures và muốn đọc luôn giá trị UDA hiện tại của 1 Part cụ thể)*:

* **Method**: `POST`
* **URL**: `{{base_url}}/api/Uda/get-by-tab`
* **Authorization Tab**: `Bearer Token` ➔ *[Token đã đăng nhập]*
* **Headers**: `Content-Type: application/json`
* **Body** (`raw` ➔ `JSON`):
```json
{
  "tabName": "Parameters",
  "partId": 123456
}

```


*(Thay `123456` bằng ID của một Part đang chọn trong mô hình Tekla).*

---

## Mẹo nhỏ trên Postman (Tự động gán Token)

Để không phải copy-paste Token thủ công mỗi lần Đăng nhập:

1. Tại Request **Login**, chuyển sang tab **Tests** (bên cạnh tab Body).
2. Dán đoạn script sau vào:
```javascript
var jsonData = pm.response.json();
if (jsonData.token) {
    pm.environment.set("token", jsonData.token);
    console.log("Đã lưu Token tự động vào biến môi trường!");
}

```


3. Ở các Request khác (như `/api/User` hay `/api/Uda/get-by-tab`), trong tab **Authorization** ➔ chọn `Bearer Token` và nhập: `{{token}}`. Postman sẽ tự động điền Token mới nhất !