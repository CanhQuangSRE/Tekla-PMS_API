Hệ thống là **Phân quyền (Authorization / Role-Based Access Control - RBAC)**.

Phân tách rõ vai trò:

* **Admin**: Có toàn quyền — Quản lý danh sách người dùng, xem toàn bộ Lịch sử Xuất file (Export Logs) của hệ thống, và có quyền gọi API Export.
* **User**: Quyền hạn hạn chế — Chỉ có thể xem thông tin cá nhân và thực hiện xuất file IFC.

Dưới đây là thiết kế chi tiết từng bước cho dự án **Web API (.NET 8)**.

---

## BƯỚC 1: Đánh danh mục Role (Role Enum / Constants)

Tạo file `Constants/Roles.cs` để tránh viết cứng string (magic strings) trong code:

```csharp
namespace SRE_Tekla_API.Constants
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string User = "User";
    }
}

```

---

## 📝 BƯỚC 2: Cập nhật DTOs cho Quản lý User & Phân quyền

Tạo file `DTOs/UserDtos.cs` chứa các thông tin truy vấn và cập nhật Role:

```csharp
using System.ComponentModel.DataAnnotations;

namespace SRE_Tekla_API.DTOs
{
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class UpdateRoleDto
    {
        [Required]
        public int UserId { get; set; }

        [Required]
        public string NewRole { get; set; } = string.Empty; // Admin, User, BIMManager
    }
}

```

---

## BƯỚC 3: Bổ sung UserService quản lý người dùng

### 1. Tạo Interface `Services/IUserService.cs`

```csharp
using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Services
{
    public interface IUserService
    {
        Task<List<UserDto>> GetAllUsersAsync();
        Task<UserDto?> GetUserByIdAsync(int id);
        Task<bool> UpdateUserRoleAsync(UpdateRoleDto dto);
    }
}

```

### 2. Implement Class `Services/UserService.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using SRE_Tekla_API.Data;
using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;

        public UserService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<UserDto>> GetAllUsersAsync()
        {
            return await _context.Users
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    Username = u.Username,
                    Email = u.Email,
                    Role = u.Role,
                    CreatedAt = u.CreatedAt,
                    CreatedBy = u.CreatedBy
                })
                .ToListAsync();
        }

        public async Task<UserDto?> GetUserByIdAsync(int id)
        {
            var u = await _context.Users.FindAsync(id);
            if (u == null) return null;

            return new UserDto
            {
                Id = u.Id,
                Username = u.Username,
                Email = u.Email,
                Role = u.Role,
                CreatedAt = u.CreatedAt,
                CreatedBy = u.CreatedBy
            };
        }

        public async Task<bool> UpdateUserRoleAsync(UpdateRoleDto dto)
        {
            var user = await _context.Users.FindAsync(dto.UserId);
            if (user == null) return false;

            user.Role = dto.NewRole;
            await _context.SaveChangesAsync(); // Tự động cập nhật Audit (UpdatedAt, UpdatedBy)
            return true;
        }
    }
}

```

---

## BƯỚC 4: Tạo UserController (Chỉ Admin mới có quyền truy cập)

Sử dụng Cú pháp `[Authorize(Roles = Roles.Admin)]` để khóa toàn bộ Controller này.

Tạo file `Controllers/UserController.cs`:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.Constants;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Services;

namespace SRE_Tekla_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = Roles.Admin)] // CHỈ ADMIN MỚI ĐƯỢC PHÉP TRUY CẬP CONTROLLER NÀY
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Lấy danh sách tất cả Người dùng (Admin Only)
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<UserDto>>> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        /// <summary>
        /// Lấy thông tin 1 Người dùng theo ID (Admin Only)
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<UserDto>> GetUserById(int id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user == null) return NotFound(new { Message = "Không tìm thấy người dùng." });
            return Ok(user);
        }

        /// <summary>
        /// Thay đổi Role của Người dùng (Admin Only)
        /// </summary>
        [HttpPut("change-role")]
        public async Task<IActionResult> UpdateRole([FromBody] UpdateRoleDto dto)
        {
            if (dto.NewRole != Roles.Admin && dto.NewRole != Roles.User && dto.NewRole != Roles.BIMManager)
            {
                return BadRequest(new { Message = "Role không hợp lệ. Phải là Admin, User hoặc BIMManager." });
            }

            var success = await _userService.UpdateUserRoleAsync(dto);
            if (!success) return NotFound(new { Message = "Không tìm thấy User cần cập nhật." });

            return Ok(new { Message = $"Đã nâng/hạ quyền cho User ID {dto.UserId} thành {dto.NewRole}" });
        }
    }
}

```

---

## BƯỚC 5: Áp dụng Phân quyền chi tiết trên `IfcExportController`

Nếu  muốn quy định: **User thường chỉ được đọc cấu hình màu (`GET`), nhưng chỉ Admin hoặc BIMManager mới được bấm bấm Xuất IFC (`POST`)**:

Cập nhật `Controllers/IfcExportController.cs`:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SRE_Tekla_API.Constants;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Services;

namespace SRE_Tekla_API.Controllers
{
    [Authorize] // Bắt buộc đăng nhập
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
        /// Thực hiện xuất file IFC (Chỉ Admin và BIMManager có quyền)
        /// </summary>
        [HttpPost("export")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.BIMManager}")] // Admin hoặc BIMManager
        public async Task<ActionResult<ExportResultDto>> ExportIfc([FromBody] IfcExportRequestDto request)
        {
            var result = await _teklaService.ExportIfcAsync(request);
            if (!result.Success) return BadRequest(result);
            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách Color Settings (User, Admin, BIMManager đều xem được)
        /// </summary>
        [HttpGet("colors")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.User},{Roles.BIMManager}")]
        public async Task<ActionResult<List<string>>> GetColorSettings()
        {
            var colors = await _teklaService.GetColorSettingsAsync();
            return Ok(colors);
        }
    }
}

```

---

## BƯỚC 6: Đăng ký Service vào `Program.cs`

Mở `Program.cs` của dự án Web API .NET 8 và đăng ký `UserService`:

```csharp
builder.Services.AddScoped<IUserService, UserService>();

```

---

## BƯỚC 7: Test Phân quyền qua Swagger

1. **Test quyền Admin**:
* Vào SQL Server, mở bảng `Users` và sửa trực tiếp giá trị cột `Role` của tài khoản  vừa tạo từ `"User"` thành `"Admin"`.
* Thực hiện **Đăng nhập lại** (`POST /api/Auth/login`) để Token mới cập nhật chứa Claim `Role = "Admin"`.
* Copy Token mới paste vào nút **Authorize ** trên Swagger.
* Thử gọi API `GET /api/User` ➔ Trả về `200 OK` danh sách toàn bộ User!


2. **Test bị từ chối (Forbidden 403)**:
* Đăng ký 1 tài khoản mới (tài khoản này mặc định Role = `"User"`).
* Đăng nhập lấy Token của tài khoản User này paste vào nút Authorize.
* Thử gọi API `GET /api/User` hoặc `POST /api/IfcExport/export` ➔ API lập tức trả về lỗi **`403 Forbidden`** (Từ chối truy cập vì không đủ quyền)!



---
