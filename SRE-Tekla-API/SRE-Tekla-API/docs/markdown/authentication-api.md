Bổ sung toàn bộ hệ thống **Xác thực & Phân quyền (Authentication & Authorization)** bằng **JWT (JSON Web Token)** và **SQL Server** vào dự án **Web API (.NET 8)** hiện tại.

Mô hình này giúp ứng dụng bảo mật tuyệt đối: User đăng nhập từ UI/Swagger ➔ API cấp Token ➔ User dùng Token này để gọi endpoint **Export IFC** hoặc các tính năng khác.

---

## Kiến trúc Tổng quan Database & Luồng Xử lý

```text
[Web Client / Swagger]
        │
        ├─ 1. POST /api/auth/register (Tạo tài khoản + Hash Password) ──► [ SQL Server ]
        ├─ 2. POST /api/auth/login    (Đăng nhập ➔ Nhận JWT Token) ────► [ SQL Server ]
        │
        └─ 3. POST /api/ifc/export    (Gửi kèm 'Bearer <Token>')
                    │
                    ▼ (Web API .NET 8 kiểm tra Token hợp lệ)
                    └─ Forward Request ──► [ Tekla Agent (.NET 4.8) ]

```

---

## BƯỚC 1: Cài đặt Packages trong Web API (.NET 8)

Mở **Package Manager Console** trong Visual Studio (chọn Project `SRE_Tekla_API`) và chạy các lệnh sau:

```powershell
Install-Package Microsoft.EntityFrameworkCore.SqlServer
Install-Package Microsoft.EntityFrameworkCore.Tools
Install-Package Microsoft.AspNetCore.Authentication.JwtBearer
Install-Package BCrypt.Net-Next

```

> **BCrypt.Net-Next**: Thư viện mã hóa (hash) mật khẩu an toàn hàng đầu, tuyệt đối không lưu mật khẩu dạng plain-text vào database.

---

## BƯỚC 2: Cấu trúc Entity & DbContext (Entity Framework Core)

### 1. Tạo Entity `User` (`Entities/User.cs`)

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SRE_Tekla_API.Entities
{
    [Table("Users")]
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Role { get; set; } = "User"; // "Admin", "User", "BIMManager"

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

```

### 2. Tạo `ApplicationDbContext` (`Data/ApplicationDbContext.cs`)

```csharp
using Microsoft.EntityFrameworkCore;
using SRE_Tekla_API.Entities;

namespace SRE_Tekla_API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Đảm bảo Username và Email là duy nhất
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();
        }
    }
}

```

---

## BƯỚC 3: DTOs & Auth Service Interface

### 1. DTOs Auth (`DTOs/AuthDtos.cs`)

```csharp
using System.ComponentModel.DataAnnotations;

namespace SRE_Tekla_API.DTOs
{
    public class RegisterDto
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
        public string Password { get; set; } = string.Empty;
    }

    public class LoginDto
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class AuthResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }
}

```

### 2. Interface Auth (`Services/IAuthService.cs`)

```csharp
using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto> LoginAsync(LoginDto dto);
    }
}

```

### 3. Service Implementation (`Services/AuthService.cs`)

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SRE_Tekla_API.Data;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Entities;

namespace SRE_Tekla_API.Services
{
    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;

        public AuthService(ApplicationDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            // Kiểm tra trùng lặp
            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
            {
                return new AuthResponseDto { Success = false, Message = "Tên đăng nhập đã tồn tại." };
            }

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
            {
                return new AuthResponseDto { Success = false, Message = "Email đã được sử dụng." };
            }

            // Hash password
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = passwordHash,
                Role = "User"
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return new AuthResponseDto
            {
                Success = true,
                Message = "Tạo tài khoản thành công!",
                Username = user.Username,
                Role = user.Role
            };
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == dto.Username);
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                return new AuthResponseDto { Success = false, Message = "Tên đăng nhập hoặc mật khẩu không chính xác." };
            }

            // Tạo Token JWT
            string token = CreateJwtToken(user);

            return new AuthResponseDto
            {
                Success = true,
                Message = "Đăng nhập thành công!",
                Token = token,
                Username = user.Username,
                Role = user.Role
            };
        }

        private string CreateJwtToken(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(8), // Token có thời hạn 8 tiếng
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}

```

---

## BƯỚC 4: Tạo AuthController (`Controllers/AuthController.cs`)

```csharp
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Services;

namespace SRE_Tekla_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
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
    }
}

```

---

## BƯỚC 5: Khóa API Export IFC bằng Attribute `[Authorize]`

Bây giờ mở file `Controllers/IfcExportController.cs` và thêm attribute `[Authorize]` lên Controller để bảo vệ API:

```csharp
using Microsoft.AspNetCore.Authorization; // <-- Thêm Namespace
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Services;

namespace SRE_Tekla_API.Controllers
{
    [Authorize] // <-- Yêu cầu phải có JWT Token hợp lệ mới được gọi Controller này
    [ApiController]
    [Route("api/[controller]")]
    public class IfcExportController : ControllerBase
    {
        private readonly ITeklaService _teklaService;

        public IfcExportController(ITeklaService teklaService)
        {
            _teklaService = teklaService;
        }

        [HttpPost("export")]
        public async Task<ActionResult<ExportResultDto>> ExportIfc([FromBody] IfcExportRequestDto request)
        {
            var result = await _teklaService.ExportIfcAsync(request);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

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

## BƯỚC 6: Cấu hình `appsettings.json` và `Program.cs`

### 1. Cấu hình `appsettings.json` (Kết nối SQL Server & Key JWT)

Thay đổi chuỗi `DefaultConnection` phù hợp với thông tin SQL Server của:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=TeklaApiDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Jwt": {
    "Key": "Tekla_Super_Secret_Key_For_JWT_Authentication_2026_Secure!",
    "Issuer": "TeklaApiServer",
    "Audience": "TeklaApiClient"
  }
}

```

### 2. Cấu hình `Program.cs` (Đăng ký Middleware & Nút Authorize trong Swagger)

Cập nhật lại toàn bộ file `Program.cs` của Web API .NET 8:

```csharp
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SRE_Tekla_API.Data;
using SRE_Tekla_API.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Cấu hình EF Core với SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Cấu hình JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"];
builder.Services.AddAuthentication(options =>
{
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
});

// 3. Đăng ký Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddHttpClient<ITeklaService, TeklaService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// 4. Cấu hình Swagger để nhập được Bearer Token
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Tekla Web API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Nhập Token theo định dạng: Bearer {your_token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Đặt Authentication trước Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

```

---

## BƯỚC 7: Tạo Database bằng Entity Framework Migration

Mở **Package Manager Console** (Chọn Default Project là Web API `SRE_Tekla_API`) và chạy 2 lệnh:

```powershell
Add-Migration InitialAuthDb
Update-Database

```

Lệnh này sẽ tự động khởi tạo Database `TeklaApiDb` và bảng `Users` trên SQL Server .

---

## BƯỚC 8: Thử nghiệm trên Swagger UI

1. Press **F5** để khởi chạy Web API.
2. Trên giao diện Swagger:
* **Bước 1**: Thử gọi `POST /api/Auth/register` để tạo tài khoản mới (ví dụ: `admin`, `pass123`).
* **Bước 2**: Gọi `POST /api/Auth/login` ➔ Copy chuỗi `token` trả về.
* **Bước 3**: Nhấn nút **Authorize** (góc trên bên phải Swagger), gõ: `Bearer <chuỗi_token_vừa_copy>` ➔ Nhấn **Authorize**.
* **Bước 4**: Thử gọi `POST /api/IfcExport/export` ➔ Request sẽ được xác thực thành công và gửi lệnh sang Tekla Agent! (Nếu không nhập Token, API sẽ trả về lỗi `401 Unauthorized`).