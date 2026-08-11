Thiết kế kiến trúc chuẩn Rest API để thực hiện tính năng **Export IFC**, bao gồm:

1. **Kiến trúc Clean Architecture** được tái cấu trúc chuyên nghiệp cho `TeklaAgent` (.NET 4.8).
2. Code thực thi Export IFC trong `TeklaAgent`.
3. DTOs, Service & Controller trong `Web API` (.NET 8).

---

## 1. Thiết Kế Kiến Trúc `TeklaAgent` (.NET 4.8)

Chia `TeklaAgent` theo các layer rõ ràng:

```text
TeklaAgent/
├── Controllers/              <-- Nhận HTTP Request và định tuyến
│   └── IfcExportController.cs
├── Services/                 <-- Logic tương tác trực tiếp Tekla OpenAPI
│   ├── ITeklaService.cs
│   └── TeklaService.cs
├── DTOs/                     <-- Data Transfer Objects
│   ├── IfcExportRequestDto.cs
│   └── ExportResultDto.cs
└── Program.cs                <-- Khởi chạy HTTP Listener & Routing

```

---

## 2. Mã Nguồn Chi Tiết Cho `TeklaAgent` (.NET 4.8)

### DTOs (`IfcExportRequestDto.cs` & `ExportResultDto.cs`)

```csharp
namespace TeklaAgent.DTOs
{
    public class IfcExportRequestDto
    {
        public string TargetFilePath { get; set; } = string.Empty;
        public string Format { get; set; } = "IFC2X3"; // "IFC2X3" hoặc "IFC4"
        public int ScopeIndex { get; set; } = 0;       // 0: All, 1: Selected
        public string ObjectColor { get; set; } = "standard";
    }

    public class ExportResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string OutputFilePath { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
    }
}

```

---

### Service Layer (`Services/TeklaService.cs`)

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tekla.Structures.Model;
using Tekla.Structures.Model.Operations;
using TeklaAgent.DTOs;

namespace TeklaAgent.Services
{
    public class TeklaService
    {
        public ExportResultDto ExportIfc(IfcExportRequestDto request)
        {
            try
            {
                Model model = new Model();
                if (!model.GetConnectionStatus())
                {
                    return new ExportResultDto
                    {
                        Success = false,
                        Message = "Chưa kết nối được với Tekla Structures. Hãy đảm bảo Model đã mở."
                    };
                }

                // Tự tạo đường dẫn mặc định nếu Client truyền rỗng
                string targetPath = request.TargetFilePath;
                if (string.IsNullOrWhiteSpace(targetPath))
                {
                    string modelPath = model.GetInfo().ModelPath;
                    string exportDir = Path.Combine(modelPath, "IFC_Exports");
                    Directory.CreateDirectory(exportDir);
                    targetPath = Path.Combine(exportDir, $"TeklaExport_{DateTime.Now:yyyyMMdd_HHmmss}.ifc");
                }

                // Xóa file cũ nếu đã tồn tại
                if (File.Exists(targetPath))
                {
                    File.Delete(targetPath);
                }

                // Cấu hình Flags
                var flags = new Operation.IFCExportFlags
                {
                    IncludeAssemblyHierarchy = true,
                    IsBoltsEnabled = true,
                    IsRebarsEnabled = true,
                    IsWeldsEnabled = true,
                    IsGridsEnabled = true,
                    IsPoursEnabled = true,
                    IsSpacesEnabled = false,
                    IsSurfaceTreatmentsAndSurfacesEnabled = true,
                    UseIfcMapConversion = true
                };

                Operation.IFCExportVersionEnum version =
                    request.Format?.ToUpper() == "IFC4"
                        ? Operation.IFCExportVersionEnum.IFC4
                        : Operation.IFCExportVersionEnum.IFC2x3;

                string objectColor = string.IsNullOrWhiteSpace(request.ObjectColor) ? "standard" : request.ObjectColor;

                bool success;
                if (request.ScopeIndex == 0)
                {
                    // Export toàn bộ Model
                    success = Operation.CreateIFC4ExportFromAll(
                        targetPath,
                        Operation.IFCExportViewTypeEnum.REFERENCE_VIEW,
                        version,
                        Enumerable.Empty<string>(),
                        Enumerable.Empty<string>(),
                        Operation.ExportBasePoint.GLOBAL,
                        "__Name__",
                        objectColor,
                        flags,
                        string.Empty);
                }
                else
                {
                    // Export các đối tượng đang chọn (Selected)
                    success = Operation.CreateIFC4ExportFromSelected(
                        targetPath,
                        Operation.IFCExportViewTypeEnum.REFERENCE_VIEW,
                        version,
                        Enumerable.Empty<string>(),
                        Enumerable.Empty<string>(),
                        Operation.ExportBasePoint.GLOBAL,
                        "__Name__",
                        objectColor,
                        flags,
                        string.Empty);
                }

                bool fileExists = File.Exists(targetPath);
                if (success && fileExists)
                {
                    FileInfo fi = new FileInfo(targetPath);
                    return new ExportResultDto
                    {
                        Success = true,
                        Message = "Xuất file IFC thành công!",
                        OutputFilePath = targetPath,
                        FileSizeBytes = fi.Length
                    };
                }

                return new ExportResultDto
                {
                    Success = false,
                    Message = "Hàm Export không báo lỗi nhưng không tìm thấy file IFC đầu ra."
                };
            }
            catch (Exception ex)
            {
                return new ExportResultDto
                {
                    Success = false,
                    Message = $"Lỗi Exception khi xuất IFC: {ex.Message}"
                };
            }
        }

        public List<string> GetColorSettings()
        {
            List<string> colors = new List<string> { "By object class", "By class", "By phase", "standard" };
            try
            {
                Model model = new Model();
                if (model.GetConnectionStatus())
                {
                    string modelPath = model.GetInfo().ModelPath;
                    string attrDir = Path.Combine(modelPath, "attributes");
                    if (Directory.Exists(attrDir))
                    {
                        var repFiles = Directory.GetFiles(attrDir, "*.rep")
                                                .Select(Path.GetFileNameWithoutExtension);
                        foreach (var f in repFiles)
                        {
                            if (!colors.Contains(f)) colors.Add(f);
                        }
                    }
                }
            }
            catch { }
            return colors;
        }
    }
}

```

---

### Controller Routing trong Agent (`Controllers/IfcExportController.cs`)

```csharp
using System.IO;
using System.Net;
using System.Text;
using Newtonsoft.Json;
using TeklaAgent.DTOs;
using TeklaAgent.Services;

namespace TeklaAgent.Controllers
{
    public class IfcExportController
    {
        private readonly TeklaService _teklaService = new TeklaService();

        public void HandleRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            string path = request.Url.AbsolutePath.ToLower();

            object responseData = null;

            if (path == "/api/ifc/export" && request.HttpMethod == "POST")
            {
                using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
                {
                    string body = reader.ReadToEnd();
                    var dto = JsonConvert.DeserializeObject<IfcExportRequestDto>(body) ?? new IfcExportRequestDto();
                    responseData = _teklaService.ExportIfc(dto);
                }
            }
            else if (path == "/api/ifc/colors" && request.HttpMethod == "GET")
            {
                responseData = _teklaService.GetColorSettings();
            }
            else
            {
                response.StatusCode = (int)HttpStatusCode.NotFound;
                responseData = new { Message = "Endpoint không tồn tại trên Agent" };
            }

            string json = JsonConvert.SerializeObject(responseData);
            byte[] buffer = Encoding.UTF8.GetBytes(json);

            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.OutputStream.Close();
        }
    }
}

```

---

### Program chính (`Program.cs`)

```csharp
using System;
using System.Net;
using TeklaAgent.Controllers;

namespace TeklaAgent
{
    internal class Program
    {
        private static readonly string Prefix = "http://localhost:8080/";

        static void Main(string[] args)
        {
            Console.Title = "Tekla Agent (.NET 4.8) - Bridge Server";
            HttpListener listener = new HttpListener();
            listener.Prefixes.Add(Prefix);
            listener.Start();

            Console.WriteLine("===================================================");
            Console.WriteLine($"[Tekla Agent] Đang chạy tại: {Prefix}");
            Console.WriteLine("===================================================");

            var ifcController = new IfcExportController();

            while (true)
            {
                try
                {
                    HttpListenerContext context = listener.GetContext();
                    
                    // Route đơn giản
                    if (context.Request.Url.AbsolutePath.StartsWith("/api/ifc"))
                    {
                        ifcController.HandleRequest(context);
                    }
                    else
                    {
                        // Endpoint Test Connection mặc định
                        string json = "{\"isConnected\": true, \"message\": \"Tekla Agent Active\"}";
                        byte[] buffer = System.Text.Encoding.UTF8.GetBytes(json);
                        context.Response.ContentType = "application/json";
                        context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                        context.Response.OutputStream.Close();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Lỗi Agent]: {ex.Message}");
                }
            }
        }
    }
}

```

---

## 3. Mã Nguồn Cho Web API (.NET 8)

### DTOs (`DTOs/IfcExportDto.cs`) trong Web API .NET 8

```csharp
namespace SRE_Tekla_API.DTOs
{
    public class IfcExportRequestDto
    {
        public string TargetFilePath { get; set; } = string.Empty;
        public string Format { get; set; } = "IFC2X3"; // "IFC2X3" hoặc "IFC4"
        public int ScopeIndex { get; set; } = 0;       // 0: All, 1: Selected
        public string ObjectColor { get; set; } = "standard";
    }

    public class ExportResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string OutputFilePath { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
    }
}

```

---

### Service (`Services/TeklaService.cs`) trong Web API .NET 8

Thêm các hàm mới vào `ITeklaService` và `TeklaService`:

```csharp
// ITeklaService.cs
public interface ITeklaService
{
    Task<ConnectionStatusDto> TestConnectionAsync();
    Task<ExportResultDto> ExportIfcAsync(IfcExportRequestDto request);
    Task<List<string>> GetColorSettingsAsync();
}

// TeklaService.cs
public async Task<ExportResultDto> ExportIfcAsync(IfcExportRequestDto request)
{
    try
    {
        var response = await _httpClient.PostAsJsonAsync("http://localhost:8080/api/ifc/export", request);
        return await response.Content.ReadFromJsonAsync<ExportResultDto>() 
               ?? new ExportResultDto { Success = false, Message = "Không thể parse dữ liệu từ Agent." };
    }
    catch (Exception ex)
    {
        return new ExportResultDto { Success = false, Message = $"Lỗi kết nối Agent: {ex.Message}" };
    }
}

public async Task<List<string>> GetColorSettingsAsync()
{
    try
    {
        return await _httpClient.GetFromJsonAsync<List<string>>("http://localhost:8080/api/ifc/colors") 
               ?? new List<string>();
    }
    catch
    {
        return new List<string>();
    }
}

```

---

### Controller (`Controllers/IfcExportController.cs`) trong Web API .NET 8

```csharp
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Services;

namespace SRE_Tekla_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class IfcExportController : ControllerBase
    {
        private readonly ITeklaService _teklaService;

        public IfcExportController(ITeklaService teklaService)
        {
            _teklaService = teklaService;
        }

        /// <summary>
        /// Thực hiện xuất file IFC từ Tekla Model
        /// </summary>
        [HttpPost("export")]
        public async Task<ActionResult<ExportResultDto>> ExportIfc([FromBody] IfcExportRequestDto request)
        {
            var result = await _teklaService.ExportIfcAsync(request);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách Preset màu (.rep) hiện có
        /// </summary>
        [HttpGet("colors")]
        public async Task<ActionResult<List<string>>> GetColorSettings()
        {
            var colors = await _teklaService.GetColorSettingsAsync();
            return Ok(colors);
        }
    }
}

```

---

## 4. Thử Nghiệm Qua Swagger (.NET 8)

1. Khởi chạy cả 2 dự án (**Multi-Startup Project**).
2. Mở Swagger UI của .NET 8 Web API.
3. Thử nghiệm Endpoint `POST /api/IfcExport/export` với Payload JSON:

```json
{
  "targetFilePath": "D:\\01-Tekla\\F4-OSS-JK-PP\\test\\ExportResult.ifc",
  "format": "IFC2X3",
  "scopeIndex": 0,
  "objectColor": "standard"
}

```

**Kết Quả Trả Về (`200 OK`):**

```json
{
  "success": true,
  "message": "Xuất file IFC thành công!",
  "outputFilePath": "D:\\01-Tekla\\F4-OSS-JK-PP\\test\\ExportResult.ifc",
  "fileSizeBytes": 1548230
}

```