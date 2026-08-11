using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Entities
{
    [Table("Tekla_JointData")]
    public class Tekla_JointData : BaseEntity
    {
        [Key]
        public long Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string ProjectCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string FacilityCode { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Level1Code { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Level2Code { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Level3Code { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Level4Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string JointNo { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Component1 { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Component2 { get; set; } = string.Empty;

        [MaxLength(50)]
        public string LevelDataType { get; set; } = string.Empty; // LV1, LV2, LV3, LV4

        [MaxLength(100)]
        public string ProductNo { get; set; } = string.Empty;

        public int TeklaPartID { get; set; }

        [Required]
        [MaxLength(100)]
        public string TeklaObjectID { get; set; } = string.Empty; // GUID

        // Trạng thái kiểm định / Tiến độ (Lấy từ UDA)
        public int VisualCheckResult { get; set; }
        public int WeldingActualFinish { get; set; }
        // Status for Fitup / NDT
        public int? FitupCheckResult { get; set; } 
        public DateTime? FitupDate { get; set; }

        public int? NDTCheckResult { get; set; }   
        public DateTime? NDTDate { get; set; }

        public int? FinalCheckResult { get; set; } 
        public DateTime? FinalDate { get; set; }
        public string ObjectType { get; set; } = string.Empty;

        // Trạng thái đồng bộ (Pending = 0, Synced = 1, Error = 2, Updated = 3)
        public SyncStatus SyncStatus { get; set; } = SyncStatus.Synced;
        public string? SyncErrorMessage { get; set; }
    }
    
}
