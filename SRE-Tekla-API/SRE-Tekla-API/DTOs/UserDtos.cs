using System.ComponentModel.DataAnnotations;

namespace SRE_Tekla_API.DTOs
{
    public class UserDtos
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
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
        public string NewRole { get; set; } = string.Empty; // Admin, User,...
    }
}
