using System.ComponentModel.DataAnnotations;

namespace SRE_Tekla_API.DTOs
{
    #region Authentication DTOs
    public class RegisterDto
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
        public string Password { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty; // Default role is "User"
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
    #endregion


    #region API Key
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
    #endregion
}
