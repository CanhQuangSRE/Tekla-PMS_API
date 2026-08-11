using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SRE_Tekla_API.Data;
using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Entities;
using SRE_Tekla_API.Interface;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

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
        #region 
        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            // Kiểm tra trùng lặp
            if (await _context.SYS_Users.AnyAsync(u => u.Username == dto.Username))
            {
                return new AuthResponseDto { Success = false, Message = "Tên đăng nhập đã tồn tại." };
            }

            if (await _context.SYS_Users.AnyAsync(u => u.Email == dto.Email))
            {
                return new AuthResponseDto { Success = false, Message = "Email đã được sử dụng." };
            }

            // Hash password
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = new SYS_User
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = passwordHash,
                Role = dto.Role ?? "User" // Mặc định role là "User" nếu không được cung cấp
            };

            _context.SYS_Users.Add(user);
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
            var user = await _context.SYS_Users.FirstOrDefaultAsync(u => u.Username == dto.Username);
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

        private string CreateJwtToken(SYS_User user)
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
        #endregion

        #region
        public async Task<ApiKeyResponseDto> CreateApiKeyAsync(CreateApiKeyDto dto, string createdBy)
        {
            // Gen chuỗi Key ngẫu nhiên an toàn (64 ký tự Hex)
            string generatedKey = $"SRE_{Convert.ToHexString(RandomNumberGenerator.GetBytes(32))}";

            var apiKey = new SYS_ApiKey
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
        #endregion
    }
}
