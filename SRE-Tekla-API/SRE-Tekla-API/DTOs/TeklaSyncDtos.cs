namespace SRE_Tekla_API.DTOs
{
    public class SyncModelRequestDto
    {
        public string InpFilePath { get; set; } = string.Empty;
        //public string? CurrentUser { get; set; } = "SystemSync";
    }

    public class SyncResultDto
    {
        public int TotalPartsProcessed { get; set; }
        public int PieceMarkAdded { get; set; }
        public int PieceMarkUpdated { get; set; }
        public int JointAdded { get; set; }
        public int JointUpdated { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }

    // DTO Cập nhật dữ liệu từ PMS (IRS / SAP) đẩy về Tekla
    public class UpdateUdaFromPmsDto
    {
        public string TeklaObjectID { get; set; } = string.Empty; // GUID
        public int? TeklaPartID { get; set; }

        // PieceMark UDA
        public string? ProjectCode { get; set; }
        public string? FacilityCode { get; set; }
        public string? Level1Code { get; set; }
        public string? Level2Code { get; set; }
        public string? Level3Code { get; set; }
        public string? Level4Code { get; set; }
        public string? PieceMark { get; set; }

        // Weld UDA
        public string? JointNo { get; set; }
        public string? Component1No { get; set; }
        public string? Component2No { get; set; }
        public int? LevelCode { get; set; }
        public int? VisualCheckResult { get; set; }
        public int? WeldingActualFinish { get; set; }
    }

   
}
