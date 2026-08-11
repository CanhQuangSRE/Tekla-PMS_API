Hướng dẫn tạo **Endpoint Test Connection** .

---

### BƯỚC 1: Tạo DTO Kết Quả Connection

Tạo file `ConnectionStatusDto.cs` trong thư mục `DTOs` để chứa thông tin phản hồi:

```csharp
namespace TeklaApiServer.DTOs
{
    public class ConnectionStatusDto
    {
        public bool IsConnected { get; set; }
        public string Message { get; set; } = string.Empty;
        public string ModelName { get; set; } = string.Empty;
        public string ModelPath { get; set; } = string.Empty;
    }
}

```

---

### BƯỚC 2: Viết Logic Test Connection trong Service

Tạo Interface `ITeklaService.cs` và Class `TeklaService.cs` trong thư mục `Services`:

#### `ITeklaService.cs`

```csharp
using TeklaApiServer.DTOs;

namespace TeklaApiServer.Services
{
    public interface ITeklaService
    {
        ConnectionStatusDto TestConnection();
    }
}

```

#### `TeklaService.cs`

```csharp
using Tekla.Structures.Model;
using TeklaApiServer.DTOs;

namespace TeklaApiServer.Services
{
    public class TeklaService : ITeklaService
    {
        public ConnectionStatusDto TestConnection()
        {
            var response = new ConnectionStatusDto();

            try
            {
                Model model = new Model();

                // Kiểm tra trạng thái kết nối tới Tekla đang mở
                if (model.GetConnectionStatus())
                {
                    ModelInfo info = model.GetInfo();

                    response.IsConnected = true;
                    response.Message = "Kết nối thành công tới Tekla Structures!";
                    response.ModelName = info.ModelName;
                    response.ModelPath = info.ModelPath;
                }
                else
                {
                    response.IsConnected = false;
                    response.Message = "Không thể kết nối! Hãy đảm bảo phần mềm Tekla Structures đang chạy và đã mở một Model.";
                }
            }
            catch (Exception ex)
            {
                response.IsConnected = false;
                response.Message = $"Lỗi hệ thống khi kết nối Tekla: {ex.Message}";
            }

            return response;
        }
    }
}

```

---

### BƯỚC 3: Tạo Controller để Phơi API (Endpoint)

Tạo file `TeklaConnectionController.cs` trong thư mục `Controllers`:

```csharp
using Microsoft.AspNetCore.Mvc;
using TeklaApiServer.DTOs;
using TeklaApiServer.Services;

namespace TeklaApiServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TeklaConnectionController : ControllerBase
    {
        private readonly ITeklaService _teklaService;

        public TeklaConnectionController(ITeklaService teklaService)
        {
            _teklaService = teklaService;
        }

        /// <summary>
        /// API Kiểm Tra Kết Nối Tới Tekla Structures
        /// GET: api/TeklaConnection/test
        /// </summary>
        [HttpGet("test")]
        public ActionResult<ConnectionStatusDto> TestConnection()
        {
            var result = _teklaService.TestConnection();

            if (!result.IsConnected)
            {
                // Trả về HTTP 503 (Service Unavailable) hoặc 200 kèm trạng thái false
                return StatusCode(503, result);
            }

            return Ok(result);
        }
    }
}

```

---

### BƯỚC 4: Đăng Ký Service và Lưu Ý Đặc Biệt Cho .NET 8 với Tekla

Trong file `Program.cs`,  đăng ký `TeklaService`:

```csharp
using TeklaApiServer.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Đăng ký Tekla Service
builder.Services.AddScoped<ITeklaService, TeklaService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();

```

---

### LƯU Ý RẤT QUAN TRỌNG KHI CHẠY DỰ ÁN .NET 8 VỚI TEKLA:

1. **Target Architecture (x64):**
* Tekla Structures là ứng dụng **64-bit**.
* Trong Visual Studio, hãy chuyển cấu hình Build từ **`Any CPU`** sang **`x64`**.
* Nếu để `x86` hoặc `Any CPU`, API sẽ báo lỗi `BadImageFormatException` hoặc không load được các DLL của Tekla.


2. **Chạy API dưới quyền Admin / Đúng Session với Tekla:**
* Hãy mở phần mềm Tekla Structures và một **Model thực tế** lên trước.
* Sau đó mới ấn **F5 (Run)** dự án Web API trên Visual Studio.



---

### KẾT QUẢ THỬ NGHIỆM TRÊN SWAGGER UI

Khi  chạy dự án (F5), giao diện Swagger sẽ hiện ra.  gọi endpoint **`GET /api/TeklaConnection/test`**:

#### **Trường hợp thành công (Tekla đang mở Model):**

* **Status Code:** `200 OK`
* **Response Body:**

```json
{
  "isConnected": true,
  "message": "Kết nối thành công tới Tekla Structures!",
  "modelName": "Structure_Project_SRE",
  "modelPath": "C:\\TeklaStructuresModels\\Structure_Project_SRE\\"
}

```

#### **Trường hợp thất bại (Chưa mở Tekla hoặc chưa mở Model):**

* **Status Code:** `503 Service Unavailable`
* **Response Body:**

```json
{
  "isConnected": false,
  "message": "Không thể kết nối! Hãy đảm bảo phần mềm Tekla Structures đang chạy và đã mở một Model.",
  "modelName": "",
  "modelPath": ""
}

```

 hãy chạy thử Endpoint này xem kết nối với Tekla trên máy  đã báo `isConnected: true` chưa !