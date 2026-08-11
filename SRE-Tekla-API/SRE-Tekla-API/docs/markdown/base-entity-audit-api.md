Thiết kế Audit Log chuẩn hệ thống (System Audit Fields) giúp  theo dõi chi tiết **ai tạo**, **tạo khi nào**, **ai sửa lần cuối** và **khi nào** cho mọi bảng trong Database.

Dưới đây là giải pháp thiết kế Clean Architecture tự động hóa toàn bộ phần Audit mà **không cần gõ tay** các trường này ở từng Entity hay xử lý thủ công mỗi khi lưu dữ liệu.

---

## BƯỚC 1: Xây dựng Base Entity chứa chuẩn Audit

Tạo file `Entities/BaseEntity.cs` trong dự án **Web API (.NET 8)**. Tất cả các Entity về sau (như `User`, `Project`, `ExportHistory`,...) chỉ cần kế thừa từ Class này:

```csharp
using System.ComponentModel.DataAnnotations;

namespace SRE_Tekla_API.Entities
{
    public abstract class BaseEntity
    {
        [Key]
        public int Id { get; set; }

        // --- HỆ THỐNG AUDIT ---
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(100)]
        public string CreatedBy { get; set; } = "System";

        public DateTime? UpdatedAt { get; set; }

        [MaxLength(100)]
        public string? UpdatedBy { get; set; }

        // --- SOFT DELETE (Xóa mềm - Giúp bảo mật dữ liệu, không xóa vĩnh viễn) ---
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        [MaxLength(100)]
        public string? DeletedBy { get; set; }
    }
}

```

---

## BƯỚC 2: Tạo Interface lấy thông tin User đang đăng nhập

Cần một Service để đọc Username từ **JWT Token** của Request hiện tại.

### 1. Tạo Interface `Services/ICurrentUserService.cs`

```csharp
namespace SRE_Tekla_API.Services
{
    public interface ICurrentUserService
    {
        string? Username { get; }
    }
}

```

### 2. Implement Class `Services/CurrentUserService.cs`

```csharp
using System.Security.Claims;

namespace SRE_Tekla_API.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string? Username => 
            _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Name) 
            ?? _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? "System";
    }
}

```

---

## BƯỚC 3: Cập nhật `User.cs` và các Entity khác

Bây giờ file `Entities/User.cs` trở nên vô cùng gọn gàng vì đã kế thừa từ `BaseEntity`:

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SRE_Tekla_API.Entities
{
    [Table("Users")]
    public class User : BaseEntity // <-- Kế thừa BaseEntity (có sẵn Id, CreatedAt, CreatedBy,...)
    {
        [Required]
        [MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Role { get; set; } = "User";
    }
}

```

*(Sau này  thêm bất kỳ bảng nào mới, ví dụ `ExportLog : BaseEntity`, nó cũng sẽ tự động có đầy đủ các trường Audit).*

---

## BƯỚC 4: Tự động hóa điền Audit thông qua `ApplicationDbContext`

Đây là phần "kỳ diệu" nhất: Bằng cách Ghi đè (Override) phương thức `SaveChangesAsync` của EF Core, toàn bộ giá trị `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` sẽ được **tự động gán chính xác** mỗi khi  thực hiện `_context.SaveChangesAsync()`.

Cập nhật file `Data/ApplicationDbContext.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using SRE_Tekla_API.Entities;
using SRE_Tekla_API.Services;

namespace SRE_Tekla_API.Data
{
    public class ApplicationDbContext : DbContext
    {
        private readonly ICurrentUserService _currentUserService;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ICurrentUserService currentUserService) : base(options)
        {
            _currentUserService = currentUserService;
        }

        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Cấu hình Unique Indexes
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();

            // Tự động lọc bỏ các bản ghi đã bị Xóa Mềm (Soft Delete) khi Query
            modelBuilder.Entity<User>().HasQueryFilter(u => !u.IsDeleted);
        }

        // TỰ ĐỘNG CAN THIỆP VÀO QUÁ TRÌNH LƯU DATABASE
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var currentUser = _currentUserService.Username ?? "System";
            var now = DateTime.UtcNow;

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = now;
                        entry.Entity.CreatedBy = currentUser;
                        entry.Entity.IsDeleted = false;
                        break;

                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = now;
                        entry.Entity.UpdatedBy = currentUser;
                        break;

                    case EntityState.Deleted:
                        // Chuyển hành động Xóa Cứng thành Xóa Mềm (Soft Delete)
                        entry.State = EntityState.Modified;
                        entry.Entity.IsDeleted = true;
                        entry.Entity.DeletedAt = now;
                        entry.Entity.DeletedBy = currentUser;
                        break;
                }
            }

            return base.SaveChangesAsync(cancellationToken);
        }
    }
}

```

---

## BƯỚC 5: Đăng ký Service vào `Program.cs`

Mở file `Program.cs` của dự án Web API .NET 8 và thêm các dòng đăng ký DI sau:

```csharp
// Đăng ký HttpContextAccessor & CurrentUserService để lấy Username từ JWT
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Đăng ký DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

```

---

## BƯỚC 6: Cập nhật cơ sở dữ liệu SQL Server

Mở **Package Manager Console** trong Visual Studio và chạy lệnh Migration để thêm các trường Audit mới vào bảng SQL Server:

- Chạy lệnh tạo file Migration mới:

```powershell
Add-Migration AddObjectTypeColumnForTeklaPieceMarkAndJointData
```

Sau khi lệnh trên tạo xong file migration thành công, chạy tiếp lệnh cập nhật CSDL:

```powershell
Update-Database
```

---

## Kết quả  nhận được:

1. **Khi User tạo mới dữ liệu**: EF Core tự động lấy Username từ JWT Token điền vào `CreatedBy`, đồng thời lấy giờ UTC hiện tại điền vào `CreatedAt`.
2. **Khi User cập nhật dữ liệu**: Hệ thống tự ghi nhận `UpdatedBy` và `UpdatedAt`.
3. **Khi gọi lệnh xóa (`_context.Users.Remove(user)`)**: Dữ liệu không bị xóa mất trong SQL Server mà chỉ chuyển `IsDeleted = true`, lưu vết `DeletedBy` và `DeletedAt`. Các câu lệnh Query thường sẽ tự động bỏ qua record này nhờ `HasQueryFilter`.