Mô hình đồng bộ **Bất đồng bộ hóa (Asynchronous / Queue-based Decoupling)** là phương án hợp lý và chuẩn mực nhất cho bài toán này.

Trong môi trường **Tekla Multi-User**, việc Tekla Model không mở 24/7 là điều hiển nhiên. Nếu thiết kế API theo dạng đồng步 cưỡng bức (PMS gọi -> bắt buộc Tekla 3D ghi ngay lập tức), hệ thống PMS sẽ liên tục bị tắc nghẽn hoặc báo lỗi 500/503 mỗi khi các kỹ sư tắt máy hoặc đóng Tekla.

---

##  1. SƠ ĐỒ FLOW ĐỒNG BỘ TỔNG THỂ

```
                       [ Yêu cầu Update từ PMS ]
                                   │
                                   ▼
                         [ SRE-Tekla-API ]
                                   │
                    ┌──────────────┴──────────────┐
                    ▼                             ▼
       [ 1. Cập nhật Database ]          [ 2. Kiểm tra TeklaAgent ]
       (Trạng thái: Pending/Synced)         (Ping Agent / Check Model)
                                                  │
                                ┌─────────────────┴─────────────────┐
                                ▼                                   ▼
                        【 MODEL ĐANG MỞ 】                 【 MODEL ĐÓNG / AGENT OFF 】
                        (Online Sync)                      (Deferred / Pending Sync)
                                │                                   │
                                ▼                                   ▼
                       • Đẩy ghi vào Tekla 3D              • Đánh dấu DB:
                       • DB: SyncStatus = Synced             SyncStatus = PendingWriteToTekla (1)
                       • Trả 200 OK cho PMS                • Trả 200 OK cho PMS (Báo chờ Sync)
                                                                    │
                                                                    ▼
                                                          【 NGUYÊN TẮC CATCH-UP 】
                                                          (Khi Kỹ sư mở Tekla Model lên
                                                           hoặc chạy Auto-Sync Job)
                                                                    │
                                                                    ▼
                                                           TeklaAgent tự quét DB 
                                                           lấy danh sách Pending (1) 
                                                           và ghi bù (Bulk Write)

```

---

## 2. CHI TIẾT CÁC LUỒNG XỬ LÝ (USE CASES)

### Luồng 1: PMS gọi API Cập nhật (PMS -> Database -> Tekla)

Khi PMS gửi Request (ví dụ: Kết quả Cắt `CuttingCheckedResult` hoặc Kiểm định `FitupCheckResult`):

1. **Ghi Database trước (Source of Truth cho dữ liệu số nghiệp vụ):**
* API ghi toàn bộ thông tin mới vào `Tekla_PieceMarkDatas` / `Tekla_JointDatas`.


2. **Kiểm tra trạng thái TeklaAgent:**
* API thử `ping` tới `TeklaAgent` trên máy Server hoặc máy làm việc của Kỹ sư.


3. **Phân nhánh xử lý:**
* **Trường hợp A (Tekla Model ĐANG MỞ):**
* `SRE-Tekla-API` gửi request đẩy UDA xuống `TeklaAgent`.
* `TeklaAgent` ghi thành công vào Model 3D (`part.Modify()`, `model.CommitChanges()`).
* Cập nhật DB: `SyncStatus = Synced (0)`.
* Trả về PMS: `200 OK - Synced directly to 3D Model`.


* **Trường hợp B (Tekla Model ĐÓNG / Agent Offline / Lỗi mạng):**
* Cập nhật DB: `SyncStatus = PendingWriteToTekla (1)`.
* Trả về PMS: `200 OK - Saved to Database, Pending Write to Tekla Model` *(PMS không bị treo hay báo thất bại!)*.





---

### Luồng 2: Cơ chế Ghi Bù (Catch-up Sync khi Mở Model hoặc Theo Chu kỳ)

Để xử lý các bản ghi đang ở trạng thái `PendingWriteToTekla (1)`, áp dụng 1 trong 2 cơ chế (hoặc kết hợp cả hai):

#### Option A: Tự động Catch-up khi Kỹ sư mở Model Tekla (Khuyên dùng)

* Trong ứng dụng `TeklaAgent` (hoặc C# Plugin cài trên Tekla), khi lắng nghe thấy sự kiện `Model.GetConnectionStatus() == true` (Kỹ sư vừa mở Model trên máy):
1. `TeklaAgent` gọi API: `GET /api/sync/get-pending-writes?projectCode=...`
2. API trả về tất cả bản ghi có `SyncStatus == PendingWriteToTekla (1)`.
3. `TeklaAgent` chạy vòng lặp cập nhật đồng loạt (Bulk Update) lên Mô hình 3D Tekla và `CommitChanges()`.
4. Sau khi ghi xong, `TeklaAgent` gửi thông báo cập nhật lại DB: `SyncStatus = Synced (0)`.



#### Option B: Cấu hình 1 máy Server chuyên dụng (Dedicated Background Tekla Worker)

* Đặt 1 máy Server (hoặc máy trạm) bật ứng dụng Tekla Structures ở chế độ Multi-User Model đó liên tục.
* `TeklaAgent` trên máy này sẽ đóng vai trò như một **Background Service**, cứ 1 - 5 phút quét DB 1 lần để thực hiện tự động ghi các bản ghi `PendingWriteToTekla`.

---

### Luồng 3: Đồng bộ Ngược (Tekla 3D -> Database)

Khi Kỹ sư dựng hình, thay đổi mã Piecemark, tên Joint hoặc chỉnh sửa UDA trực tiếp trên bản vẽ Tekla:

1. Kỹ sư bấm nút **"Sync Model to DB"** trên Plugin Tekla hoặc API thực hiện Scan định kỳ.
2. `SRE-Tekla-API` nhận dữ liệu từ Model, thực hiện Upsert vào Database.
3. Đánh dấu bản ghi: `SyncStatus = Synced (0)`.

---

## 3. VÒNG ĐỜI TRẠNG THÁI `SyncStatus`

Bảng chuyển đổi trạng thái (State Transition) chuẩn xác cho Enum của :

| Trạng thái (`SyncStatus`) | Ý nghĩa nghiệp vụ | Hành động tiếp theo của Hệ thống |
| --- | --- | --- |
| **`Synced (0)`** | Dữ liệu trên DB và Mô hình 3D Tekla hoàn toàn khớp nhau. | Không cần làm gì. |
| **`PendingWriteToTekla (1)`** | PMS đã cập nhật DB thành công, nhưng Tekla chưa nhận (Model đóng). | `TeklaAgent` sẽ đọc và ghi bù vào Tekla 3D ngay khi Model mở. |
| **`PendingWriteToDb (2)`** | Kỹ sư chỉnh sửa trên Tekla 3D, chưa lưu/đẩy lên DB. | API quét Model sẽ đọc và Cập nhật ngược lại DB. |
| **`Error (3)`** | Ghi thất bại (Lệch mã, sai kiểu dữ liệu UDA, Model bị Lock). | Cần Admin/User kiểm tra log lỗi (`SyncErrorMessage`) trên Dashboard. |
| **`Updated (4)`** | Dữ liệu vừa được PMS/User cập nhật trong DB, đang chờ xử lý phân loại Sync. | Trạng thái trung gian trong quá trình xử lý giao dịch (Transaction). |

---

##  4. ĐỀ XUẤT CÁC BƯỚC TRIỂN KHAI TIẾP THEO

1. **Bổ sung API lấy danh sách Chờ Ghi bù**:
* Tạo Endpoint `GET /api/pms/pending-tekla-writes?projectCode=...` để `TeklaAgent` gọi lấy danh sách bản ghi `SyncStatus == 1`.


2. **Bổ sung API cập nhật Trạng thái Sync từ Agent**:
* Tạo Endpoint `POST /api/pms/confirm-tekla-synced` để `TeklaAgent` báo về Server khi đã ghi thành công trên Model.


3. **Thêm trường `SyncErrorMessage**`:
* Lưu lại nguyên nhân nếu trạng thái bị văng về `Error (3)` (ví dụ: `PartId không tồn tại trên Model`).