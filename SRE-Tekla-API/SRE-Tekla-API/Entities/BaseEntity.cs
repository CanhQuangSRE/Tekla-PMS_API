using System.ComponentModel.DataAnnotations;

namespace SRE_Tekla_API.Entities
{
    public class BaseEntity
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
