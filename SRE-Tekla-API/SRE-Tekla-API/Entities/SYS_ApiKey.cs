using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SRE_Tekla_API.Entities
{
    [Table("SYS_ApiKey")]
    public class SYS_ApiKey : BaseEntity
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
