Để tích hợp cơ chế xác thực **API Key (có thời hạn - Expiry Date)** cho phía PMS mà vẫn giữ nguyên luồng JWT cũ cho User Web, chúng ta sẽ xây dựng một mô hình linh hoạt bao gồm:

1. **Bảng Database `ApiKey**` lưu danh sách key, thời gian hết hạn, mô tả và trạng thái Active.
2. **API Key Authentication Middleware / Handler** kiểm tra Header `X-API-KEY`.
3. **API quản lý API Key trong `AuthController**` (Tạo Key mới, Gia hạn, Thu hồi Key).
4. **Cập nhật Swagger** để cho phép test đồng thời cả `Bearer Token` lẫn `X-API-KEY`.

---

### 1. Tạo Entity `ApiKey.cs`

Tạo file `SRE-Tekla-API/Entities/ApiKey.cs`:

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SRE_Tekla_API.Entities
{
    [Table("SYS_ApiKey")]
    public class ApiKey : BaseEntity
    {
        [Key]
        public long Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Key { get; set; } = string.Empty; // Chuỗi API Key bí mật

        [Required]
        [MaxLength(100)]
        public string ClientName { get; set; } = string.Empty; // Tên ứng dụng sử dụng (VD: PMS-System, SAP-Connector)

        public DateTime ExpirationDate { get; set; } // Ngày hết hạn

        public bool IsActive { get; set; } = true; // Trạng thái kích hoạt
    }
}

```

---

### 2. Cập nhật `ApplicationDbContext.cs`

Thêm `DbSet<ApiKey>` vào `SRE-Tekla-API/Data/ApplicationDbContext.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using SRE_Tekla_API.Entities;

namespace SRE_Tekla_API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<SYS_User> Users { get; set; }
        public DbSet<Tekla_PieceMarkData> Tekla_PieceMarkDatas { get; set; }
        public DbSet<Tekla_JointData> Tekla_JointDatas { get; set; }
        public DbSet<ApiKey> ApiKeys { get; set; } // Thêm bảng API Key

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Index cho Key để truy vấn nhanh hơn
            modelBuilder.Entity<ApiKey>()
                .HasIndex(a => a.Key)
                .IsUnique();
        }
    }
}

```

> **Lưu ý:** Mở Terminal tại thư mục project `SRE-Tekla-API` và chạy lệnh Migration:
> ```bash
> dotnet ef migrations add AddApiKeyTable
> dotnet ef database update
> 
> ```
> 
> 

---

### 3. Tạo DTOs Quản lý API Key (`AuthDtos.cs`)

Cập nhật hoặc thêm DTOs vào `SRE-Tekla-API/DTOs/AuthDtos.cs`:

```csharp
namespace SRE_Tekla_API.DTOs
{
    public class CreateApiKeyDto
    {
        public string ClientName { get; set; } = string.Empty;
        public int ValidDays { get; set; } = 30; // Số ngày có hiệu lực (Mặc định 30 ngày)
    }

    public class ApiKeyResponseDto
    {
        public long Id { get; set; }
        public string Key { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public DateTime ExpirationDate { get; set; }
        public bool IsActive { get; set; }
        public bool IsExpired => DateTime.Now > ExpirationDate;
    }
}

```

---

### 4. Bổ sung Logic vào Service (`IAuthService.cs` & `AuthService.cs`)

Khai báo phương thức trong `SRE-Tekla-API/Services/IAuthService.cs`:

```csharp
using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto> LoginAsync(LoginDto dto);

        // API Key Management Methods
        Task<ApiKeyResponseDto> CreateApiKeyAsync(CreateApiKeyDto dto, string createdBy);
        Task<List<ApiKeyResponseDto>> GetAllApiKeysAsync();
        Task<bool> RevokeApiKeyAsync(long id, string updatedBy);
    }
}

```

Triển khai các phương thức trong `SRE_Tekla_API/Services/AuthService.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using SRE_Tekla_API.Data;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Entities;
using System.Security.Cryptography;

namespace SRE_Tekla_API.Services
{
    public partial class AuthService : IAuthService
    {
        // Giữ nguyên các hàm Register/Login cũ...

        public async Task<ApiKeyResponseDto> CreateApiKeyAsync(CreateApiKeyDto dto, string createdBy)
        {
            // Gen chuỗi Key ngẫu nhiên an toàn (64 ký tự Hex)
            string generatedKey = $"SRE_{Convert.ToHexString(RandomNumberGenerator.GetBytes(32))}";

            var apiKey = new ApiKey
            {
                Key = generatedKey,
                ClientName = dto.ClientName,
                ExpirationDate = DateTime.Now.AddDays(dto.ValidDays > 0 ? dto.ValidDays : 365),
                IsActive = true,
                CreatedBy = createdBy,
                CreatedAt = DateTime.Now
            };

            _context.ApiKeys.Add(apiKey);
            await _context.SaveChangesAsync();

            return new ApiKeyResponseDto
            {
                Id = apiKey.Id,
                Key = apiKey.Key,
                ClientName = apiKey.ClientName,
                ExpirationDate = apiKey.ExpirationDate,
                IsActive = apiKey.IsActive
            };
        }

        public async Task<List<ApiKeyResponseDto>> GetAllApiKeysAsync()
        {
            return await _context.ApiKeys
                .Select(k => new ApiKeyResponseDto
                {
                    Id = k.Id,
                    Key = k.Key,
                    ClientName = k.ClientName,
                    ExpirationDate = k.ExpirationDate,
                    IsActive = k.IsActive
                })
                .ToListAsync();
        }

        public async Task<bool> RevokeApiKeyAsync(long id, string updatedBy)
        {
            var key = await _context.ApiKeys.FindAsync(id);
            if (key == null) return false;

            key.IsActive = false;
            key.UpdatedBy = updatedBy;
            key.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            return true;
        }
    }
}

```

---

### 5. Tạo Custom Authentication Handler cho API Key

Tạo file `SRE-Tekla-API/Services/ApiKeyAuthenticationHandler.cs`:

```csharp
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SRE_Tekla_API.Data;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace SRE_Tekla_API.Services
{
    public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions { }

    public class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
    {
        private const string API_KEY_HEADER_NAME = "X-API-KEY";
        private readonly ApplicationDbContext _dbContext;

        public ApiKeyAuthenticationHandler(
            IOptionsMonitor<ApiKeyAuthenticationOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ISystemClock clock,
            ApplicationDbContext dbContext) : base(options, logger, encoder, clock)
        {
            _dbContext = dbContext;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(API_KEY_HEADER_NAME, out var apiKeyHeaderValues))
            {
                return AuthenticateResult.NoResult(); // Không có header X-API-KEY -> Nhường cho Scheme khác (JWT)
            }

            var providedApiKey = apiKeyHeaderValues.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(providedApiKey))
            {
                return AuthenticateResult.NoResult();
            }

            // Kiểm tra Key trong Database
            var keyEntity = await _dbContext.ApiKeys
                .FirstOrDefaultAsync(k => k.Key == providedApiKey);

            if (keyEntity == null)
            {
                return AuthenticateResult.Fail("API Key không hợp lệ.");
            }

            if (!keyEntity.IsActive)
            {
                return AuthenticateResult.Fail("API Key đã bị thu hồi.");
            }

            if (DateTime.Now > keyEntity.ExpirationDate)
            {
                return AuthenticateResult.Fail("API Key đã hết hạn sử dụng.");
            }

            // Tạo Identity Claim đại diện cho Client PMS
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, keyEntity.Id.ToString()),
                new Claim(ClaimTypes.Name, keyEntity.ClientName),
                new Claim(ClaimTypes.Role, "PMSClient")
            };

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }
    }
}

```

---

### 6. Cập nhật `AuthController.cs`

Bổ sung các Endpoint cấp phát Key trong `SRE-Tekla-API/Controllers/AuthController.cs`:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Services;

namespace SRE_Tekla_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto dto)
        {
            var result = await _authService.RegisterAsync(dto);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto dto)
        {
            var result = await _authService.LoginAsync(dto);
            if (!result.Success) return Unauthorized(result);
            return Ok(result);
        }

        // ========================================================
        // ENDPOINTS QUẢN LÝ API KEY CHO BÊN BÊN NGOÀI (PMS/SAP)
        // ========================================================

        /// <summary>
        /// Tạo mới API Key có thời hạn (Yêu cầu đăng nhập Admin)
        /// </summary>
        [Authorize]
        [HttpPost("api-key/generate")]
        public async Task<ActionResult<ApiKeyResponseDto>> GenerateApiKey([FromBody] CreateApiKeyDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.ClientName))
            {
                return BadRequest(new { Message = "ClientName không được để trống." });
            }

            string currentUser = User?.Identity?.Name ?? "Admin";
            var result = await _authService.CreateApiKeyAsync(dto, currentUser);
            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách tất cả API Keys
        /// </summary>
        [Authorize]
        [HttpGet("api-key/list")]
        public async Task<ActionResult<List<ApiKeyResponseDto>>> GetAllApiKeys()
        {
            var result = await _authService.GetAllApiKeysAsync();
            return Ok(result);
        }

        /// <summary>
        /// Thu hồi/Vô hiệu hóa API Key
        /// </summary>
        [Authorize]
        [HttpDelete("api-key/revoke/{id}")]
        public async Task<IActionResult> RevokeApiKey(long id)
        {
            string currentUser = User?.Identity?.Name ?? "Admin";
            var success = await _authService.RevokeApiKeyAsync(id, currentUser);
            if (!success) return NotFound(new { Message = "Không tìm thấy API Key." });

            return Ok(new { Message = "Đã thu hồi API Key thành công." });
        }
    }
}

```

---

### 7. Cập nhật `Program.cs` Đầy Đủ

Cập nhật `SRE-Tekla-API/Program.cs` để hỗ trợ **cả JWT Bearer và API Key**:

```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SRE_Tekla_API.Data;
using SRE_Tekla_API.Services;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// 1. Cấu hình EF Core với SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Cấu hình Multi-Authentication (JWT Bearer + API Key)
var jwtKey = builder.Configuration["Jwt:Key"];

builder.Services.AddAuthentication(options =>
{
    // Cấu hình Default Scheme kiểm tra JWT trước, nếu không có sẽ qua ApiKey
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!))
    };
})
.AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>("ApiKey", options => { });

// 3. Register Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddHttpClient<ITeklaService, TeklaService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ITeklaSyncService, TeklaSyncService>();

// 4. Cấu hình Swagger hỗ trợ nhập cả JWT Bearer và Header X-API-KEY
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Tekla Web API", Version = "v1" });

    // Cấu hình Swagger cho JWT Bearer Token
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "nhập Token theo định dạng: Bearer {your_jwt_token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    // Cấu hình Swagger cho X-API-KEY Header (Cho PMS)
    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = "Nhập API Key cấp cho PMS (VD: SRE_a1b2c3...)",
        Name = "X-API-KEY",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        },
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

```

---

### 8. Cách bảo vệ Controller cho phép dùng API Key

Khi muốn bảo vệ Controller nào (như `SyncController`) cho phép **User dùng JWT** HOẶC **PMS dùng API Key**,  khai báo thuộc tính `[Authorize]` chỉ định cả 2 Scheme:

```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = "Bearer,ApiKey")] // Chấp nhận cả Token JWT và X-API-KEY Header
public class SyncController : ControllerBase
{
    // Các API đồng bộ dữ liệu với PMS...
}

```

---

### 🧪 Hướng dẫn cấp và sử dụng API Key cho bên PMS

1. **Bước 1 (Admin cấp Key):**
* Admin gọi API `POST /api/Auth/api-key/generate`
* Body:
```json
{
  "clientName": "PMS-System-V1",
  "validDays": 90
}

```


* Trả về: `Key: "SRE_6F9D1E8A..."` và thời gian hết hạn (`ExpirationDate`).


2. **Bước 2 (Bên PMS gọi API):**
* Phía PMS chỉ cần thêm HTTP Header khi gọi bất kỳ API nào:
```http
POST /api/Sync/push-to-tekla HTTP/1.1
Host: localhost:7062
X-API-KEY: SRE_6F9D1E8A...
Content-Type: application/json

```


* Middleware sẽ tự động kiểm tra xem Key đó có **tồn tại trong DB**, **đang Active** hay **chưa hết hạn** hay không trước khi cho phép truy cập.