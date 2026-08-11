 **Mô hình (Bridge / Agent Architecture)**

Mô hình này giúp **tách biệt hoàn toàn (Decouple)** giữa Web API hiện đại (.NET 8) và lõi giao tiếp Tekla (.NET Framework 4.8). Nhờ đó:

* **Web API (.NET 8):** Rất nhẹ, chạy siêu nhanh, sử dụng được mọi thư viện mới nhất, dễ dàng scale hoặc deploy Docker/Cloud sau này.
* **Tekla Agent (.NET 4.8):** Làm nhiệm vụ duy nhất là một "trạm trung chuyển" (Bridge) ngồi cùng máy với Tekla Structures để gọi `Tekla.Structures.Model.dll`.

Dưới đây là hướng dẫn chi tiết từng bước để triển khai Mô hình đơn giản và hiệu quả nhất bằng **HTTP Rest Local (HttpListener)**.

---

### SƠ ĐỒ HOẠT ĐỘNG

```text
[ Client / Postman / Swagger ]
             │
             │ (1) Request: GET /api/tekla/test
             ▼
┌─────────────────────────────────────────┐
│     Project 1: Web API (.NET 8)         │
│  - Chạy trên port 5000                  │
│  - Nhận Request, chuyển tiếp qua Agent  │
└────────────────────┬────────────────────┘
                     │
                     │ (2) HTTP Internal Call: http://localhost:8080/test
                     ▼
┌─────────────────────────────────────────┐
│  Project 2: Tekla Agent (.NET 4.8)      │
│  - Chạy Console App (Port 8080)         │
│  - Mở sẵn kết nối trực tiếp với Tekla   │
└────────────────────┬────────────────────┘
                     │
                     │ (3) Call Tekla OpenAPI (System.Runtime.Remoting)
                     ▼
┌─────────────────────────────────────────┐
│      Tekla Structures 2026 Process      │
└─────────────────────────────────────────┘

```

---

### BƯỚC 1: Tạo Project 2 - `TeklaAgent` (.NET Framework 4.8)

1. **Tạo Project Console App:**
Tạo một folder hoặc project mới trong Solution đặt tên là `TeklaAgent`.
2. **Cấu hình `.csproj` (`TeklaAgent.csproj`):**

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net48</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <PlatformTarget>x64</PlatformTarget>
  </PropertyGroup>

  <ItemGroup>
    <!-- Reference Tekla DLLs -->
    <Reference Include="Tekla.Structures">
      <HintPath>C:\Program Files\Tekla Structures\2026.0\bin\Net48Runtime\Tekla.Structures.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="Tekla.Structures.Model">
      <HintPath>C:\Program Files\Tekla Structures\2026.0\bin\Tekla.Structures.Model.dll</HintPath>
      <Private>False</Private>
    </Reference>
  </ItemGroup>

  <ItemGroup>
    <!-- Dùng Newtonsoft.Json để Serialize dữ liệu trả về -->
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
  </ItemGroup>

</Project>

```

3. **Viết mã nguồn `Program.cs` cho `TeklaAgent`:**

```csharp
using System;
using System.IO;
using System.Net;
using System.Text;
using Newtonsoft.Json;
using Tekla.Structures.Model;

namespace TeklaAgent
{
    internal class Program
    {
        private static readonly string AgentUrl = "http://localhost:8080/";

        static void Main(string[] args)
        {
            Console.Title = "Tekla Agent (.NET 4.8) - Bridge Server";
            
            HttpListener listener = new HttpListener();
            listener.Prefixes.Add(AgentUrl);
            listener.Start();

            Console.WriteLine($"===================================================");
            Console.WriteLine($"[Tekla Agent] Đang chạy tại: {AgentUrl}");
            Console.WriteLine($"[Tekla Agent] Sẵn sàng nhận Request từ Web API .NET 8...");
            Console.WriteLine($"===================================================");

            while (true)
            {
                try
                {
                    // Lắng nghe Request từ Web API .NET 8
                    HttpListenerContext context = listener.GetContext();
                    HttpListenerRequest request = context.Request;
                    HttpListenerResponse response = context.Response;

                    string rawPath = request.Url.AbsolutePath.ToLower();
                    object responseData = null;

                    // Điều hướng Endpoint nội bộ
                    if (rawPath == "/test")
                    {
                        responseData = HandleTestConnection();
                    }
                    else
                    {
                        responseData = new { isConnected = false, message = "Endpoint Agent không tồn tại." };
                    }

                    // Trả kết quả JSON về cho Web API .NET 8
                    string jsonResponse = JsonConvert.SerializeObject(responseData);
                    byte[] buffer = Encoding.UTF8.GetBytes(jsonResponse);

                    response.ContentType = "application/json";
                    response.ContentLength64 = buffer.Length;
                    response.OutputStream.Write(buffer, 0, buffer.Length);
                    response.OutputStream.Close();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Lỗi Agent]: {ex.Message}");
                }
            }
        }

        private static object HandleTestConnection()
        {
            try
            {
                Model model = new Model();
                if (model.GetConnectionStatus())
                {
                    ModelInfo info = model.GetInfo();
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Request TestConnection -> THÀNH CÔNG ({info.ModelName})");
                    
                    return new
                    {
                        isConnected = true,
                        message = "Kết nối thành công tới Tekla Structures 2026 qua Tekla Agent!",
                        modelName = info.ModelName,
                        modelPath = info.ModelPath
                    };
                }

                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Request TestConnection -> THẤT BẠI (Tekla chưa kết nối Model)");
                return new
                {
                    isConnected = false,
                    message = "Tekla đang mở nhưng không thể kết nối Model.",
                    modelName = "",
                    modelPath = ""
                };
            }
            catch (Exception ex)
            {
                return new
                {
                    isConnected = false,
                    message = $"Lỗi tại Agent: {ex.Message}",
                    modelName = "",
                    modelPath = ""
                };
            }
        }
    }
}

```

4. ** Add Nuget and Dll Tekla DLLs:**
 - Install NuGet package `Newtonsoft.Json` (Version 13.0.3) để serialize dữ liệu JSON.
 - Thêm reference đến các file DLL của Tekla Structures (ví dụ: Tekla.Structures.dll, Tekla.Structures.Model.dll, v.v.)
---

### BƯỚC 2: Cập nhật Project 1 - `Web API` (.NET 8)

Web API .NET 8 hoàn toàn **KHÔNG CẦN reference bất kỳ file DLL nào của Tekla**. Nó chỉ làm nhiệm vụ gọi HttpClient sang `TeklaAgent` (Port 8080).

1. **Cập nhật `TeklaService.cs` trong Web API .NET 8:**

```csharp
using System.Net.Http.Json;
using TeklaApiServer.DTOs;

namespace TeklaApiServer.Services
{
    public class TeklaService : ITeklaService
    {
        private readonly HttpClient _httpClient;
        private const string AgentBaseUrl = "http://localhost:8080/";

        public TeklaService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<ConnectionStatusDto> TestConnectionAsync()
        {
            try
            {
                // Gọi sang TeklaAgent (.NET 4.8)
                var response = await _httpClient.GetFromJsonAsync<ConnectionStatusDto>($"{AgentBaseUrl}test");
                
                return response ?? new ConnectionStatusDto
                {
                    IsConnected = false,
                    Message = "Không nhận được phản hồi từ Tekla Agent."
                };
            }
            catch (HttpRequestException)
            {
                return new ConnectionStatusDto
                {
                    IsConnected = false,
                    Message = "Lỗi: Không thể kết nối tới Tekla Agent! Hãy đảm bảo ứng dụng TeklaAgent (.NET 4.8) đang chạy."
                };
            }
            catch (Exception ex)
            {
                return new ConnectionStatusDto
                {
                    IsConnected = false,
                    Message = $"Lỗi Web API: {ex.Message}"
                };
            }
        }
    }
}

```

2. **Cập nhật Interface `ITeklaService.cs`:**

```csharp
using TeklaApiServer.DTOs;

namespace TeklaApiServer.Services
{
    public interface ITeklaService
    {
        Task<ConnectionStatusDto> TestConnectionAsync();
    }
}

```

3. **Cập nhật `TeklaConnectionController.cs`:**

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

        [HttpGet("test")]
        public async Task<ActionResult<ConnectionStatusDto>> TestConnection()
        {
            var result = await _teklaService.TestConnectionAsync();

            if (!result.IsConnected)
            {
                return StatusCode(503, result);
            }

            return Ok(result);
        }
    }
}

```

4. **Đăng ký HttpClient trong `Program.cs` của Web API (.NET 8):**

```csharp
builder.Services.AddHttpClient<ITeklaService, TeklaService>();

```

---

### BƯỚC 3: QUY TRÌNH CHẠY & VẬN HÀNH

Để test thành công, mở 3 cửa sổ theo đúng thứ tự:

1. **Mở Tekla Structures 2026:** Mở sẵn một Model bất kỳ.
2. **Chạy Project `TeklaAgent` (.NET 4.8):**
* Mở Terminal/CMD tại folder `TeklaAgent`: `dotnet run`
* Màn hình Console hiển thị: `[Tekla Agent] Đang chạy tại: http://localhost:8080/`


3. **Chạy Web API (.NET 8):**
* Mở Terminal/CMD tại folder Web API: `dotnet run`


4. **Thử nghiệm API:**
* Mở Swagger UI hoặc Postman gọi endpoint: `GET http://localhost:5000/api/TeklaConnection/test`



**KẾT QUẢ TRẢ VỀ (`200 OK`):**

```json
{
  "isConnected": true,
  "message": "Kết nối thành công tới Tekla Structures 2026 qua Tekla Agent!",
  "modelName": "Structure_Project_SRE",
  "modelPath": "C:\\TeklaStructuresModels\\Structure_Project_SRE\\"
}

```

