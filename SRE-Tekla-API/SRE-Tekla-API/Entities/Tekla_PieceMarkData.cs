using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Entities
{
    [Table("Tekla_PieceMarkData")]
    public class Tekla_PieceMarkData : BaseEntity
    {
        [Key]
        public long Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string ProjectCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string FacilityCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string PieceMarkNo { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Level1Code { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Level2Code { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Level3Code { get; set; } = string.Empty;

        [MaxLength(150)]
        public string Level4Code { get; set; } = string.Empty;

        public int TeklaPartID { get; set; }

        [Required]
        [MaxLength(100)]
        public string TeklaObjectID { get; set; } = string.Empty; // Mapping chính bằng GUID
        // Status for Cutting
        public int? CuttingCheckedResult { get; set; } 
        public DateTime? CuttingDate { get; set; }
        public string ObjectType { get; set; } = string.Empty;

        // Trạng thái đồng bộ (Pending = 0, Synced = 1, Error = 2, Updated = 3)
        public SyncStatus SyncStatus { get; set; } = SyncStatus.Synced;
        public string? SyncErrorMessage { get; set; }

        
    }
}
