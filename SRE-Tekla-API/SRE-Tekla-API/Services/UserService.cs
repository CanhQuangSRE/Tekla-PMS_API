using SRE_Tekla_API.Data;
using SRE_Tekla_API.DTOs;
using Microsoft.EntityFrameworkCore;
using SRE_Tekla_API.Interface;

namespace SRE_Tekla_API.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;

        public UserService(ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task<List<UserDtos>> GetAllUsersAsync()
        {
            return await _context.SYS_Users
                .Select(u => new UserDtos
                {
                    Id = u.Id,
                    Name = u.Username,
                    Email = u.Email,
                    Role = u.Role,
                    CreatedAt = u.CreatedAt,
                    CreatedBy = u.CreatedBy
                })
                .ToListAsync();
        }

        public async Task<UserDtos?> GetUserByIdAsync(int id)
        {
            var u = await _context.SYS_Users.FindAsync(id);
            if (u == null) return null;

            return new UserDtos
            {
                Id = u.Id,
                Name = u.Username,
                Email = u.Email,
                Role = u.Role,
                CreatedAt = u.CreatedAt,
                CreatedBy = u.CreatedBy
            };
        }

        public async Task<bool> UpdateUserRoleAsync(UpdateRoleDto dto)
        {
            var user = await _context.SYS_Users.FindAsync(dto.UserId);
            if (user == null) return false;

            user.Role = dto.NewRole;
            await _context.SaveChangesAsync(); // Tự động cập nhật Audit (UpdatedAt, UpdatedBy)
            return true;
        }
    }
}
