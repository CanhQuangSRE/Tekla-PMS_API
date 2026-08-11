namespace SRE_Tekla_API.DTOs
{ 


    #region UDA
    public class UdaAttributeDto
    {
        public string AttributeName { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string DataType { get; set; } = string.Empty;
        public List<string> Options { get; set; } = new List<string>();
        public int DefaultIndex { get; set; }
        public object? CurrentValue { get; set; }
    }

    public class UdaTabResponseDto
    {
        public string RawTabId { get; set; } = string.Empty;
        public string DisplayTabName { get; set; } = string.Empty;
        public List<UdaAttributeDto> Attributes { get; set; } = new List<UdaAttributeDto>();
    }

    public class GetUdaRequestDto
    {
        public string TabName { get; set; } = string.Empty;
        public string? InpFilePath { get; set; }
        public int? PartId { get; set; }
    }
    #endregion

    #region BeamDetail
    //public class BeamDetailDto
    //{
    //    public int PartId { get; set; }
    //    public string Guid { get; set; } = string.Empty;
    //    public string Name { get; set; } = string.Empty;
    //    public string Profile { get; set; } = string.Empty;
    //    public string Material { get; set; } = string.Empty;
    //    public string Class { get; set; } = string.Empty;
    //    public string Finish { get; set; } = string.Empty;
    //    public string PartMark { get; set; } = string.Empty;
    //    public string AssemblyMark { get; set; } = string.Empty;
    //    public double Length { get; set; }
    //    public double Weight { get; set; }
    //    public double Volume { get; set; }
    //    public PipeAttributesDto PipeAttributes { get; set; } = new PipeAttributesDto();
    //}

    //public class PipeAttributesDto
    //{
    //    public string ProjectCode { get; set; } = string.Empty;
    //    public string FacilityCode { get; set; } = string.Empty;
    //    public string Level1Code { get; set; } = string.Empty;
    //    public string Level2Code { get; set; } = string.Empty;
    //    public string Level3Code { get; set; } = string.Empty;
    //    public string Level4Code { get; set; } = string.Empty;
    //    public string PieceMark { get; set; } = string.Empty;
    //}
    #endregion

    #region PartDynamicUda
    public class BeamSimpleDto
    {
        public int PartId { get; set; }
        public string Guid { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Profile { get; set; } = string.Empty;
        public string Material { get; set; } = string.Empty;
        public string Class { get; set; } = string.Empty;
        public string PartMark { get; set; } = string.Empty;
        public string AssemblyMark { get; set; } = string.Empty;
        public string ObjectType { get; set; } = string.Empty;
    }

    public class GetPartUdaRequestDto
    {
        public int PartId { get; set; }
        public string InpFilePath { get; set; } = string.Empty;
    }

    public class PartDynamicUdaResponseDto
    {
        public int PartId { get; set; }
        public string PartName { get; set; } = string.Empty;
        public string Guid { get; set; } = string.Empty;
        public List<UdaTabValueDto> Tabs { get; set; } = new List<UdaTabValueDto>();
    }

    public class UdaTabValueDto
    {
        public string RawTabId { get; set; } = string.Empty;
        public string DisplayTabName { get; set; } = string.Empty;
        public Dictionary<string, object> UdaValues { get; set; } = new Dictionary<string, object>();
    }
    #endregion

    #region SetPartUda
    public class SetPartUdaRequestDto
    {
        public int PartId { get; set; }
        public string Guid { get; set; }
        public Dictionary<string, object> PipeAttributes { get; set; } = new Dictionary<string, object>();
        public Dictionary<string, object> WeldAttributes { get; set; } = new Dictionary<string, object>();
    }

    public class SetPartUdaResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int UpdatedCount { get; set; }
    }
    #endregion


    #region SetGlobalProjectInfoRequestDto
    public class SetGlobalProjectInfoRequestDto
    {
        public string ProjectCode { get; set; } = string.Empty;
        public string FacilityCode { get; set; } = string.Empty;
    }

    public class SetGlobalProjectInfoResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int TotalObjectsUpdated { get; set; }
    }
    #endregion


    #region 1. DTO FOR CUTTING - PIECEMARK

    public class PmsCuttingSyncRequestDto
    {
        public string ProjectCode { get; set; } = string.Empty;
        public string FacilityCode { get; set; } = string.Empty;
        public List<PiecemarkItemDto> Piecemarks { get; set; } = new List<PiecemarkItemDto>();
    }

    public class PiecemarkItemDto
    {
        public string PiecemarkNo { get; set; } = string.Empty; // Key mapping
        public int CuttingCheckedResult { get; set; }                  
        public DateTime? CuttingDate { get; set; }
    }
    #endregion


    #region 2. DTO FOR FITUP / NDT

    public class PmsJointSyncRequestDto
    {
        public string ProjectCode { get; set; } = string.Empty;
        public string FacilityCode { get; set; } = string.Empty;
        public List<JointItemDto> Joints { get; set; } = new List<JointItemDto>();
    }

    public class JointItemDto
    {
        public string JointNo { get; set; } = string.Empty; // Key mapping
        public int? LevelCode { get; set; }               // LV1 = 1, LV2 = 2, ...
        public string? Component1No { get; set; }
        public string? Component2No { get; set; }
        public string? DataType { get; set; }                // FITUP, NDT
        public string? ProductNo { get; set; }

        public int? FitupCheckResult { get; set; }         
        public DateTime? FitupDate { get; set; }

        public int? NDTCheckResult { get; set; }            
        public DateTime? NDTDate { get; set; }
    }
    #endregion
    
    #region Response DTO chung
    public class PmsSyncResponseDto
    {
        public List<int> PartIds { get; set; } = new List<int>();
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }
    #endregion

    #region Delete Empty Code Parts

    public class DeletePartsRequestDto
    {
        public List<int> PartIds { get; set; } = new List<int>();
    }

    public class DeletePartsResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int DeletedCount { get; set; }
    }
    public class DeleteEmptyCodePartsRequestDto
    {
        // true: Cả ProjectCode VÀ FacilityCode đều trống mới xóa
        // false: Chỉ cần 1 trong 2 (ProjectCode HOẶC FacilityCode) bị trống là xóa
        public bool MatchBothEmpty { get; set; } = true;

        // Tùy chọn xóa luôn cấu kiện 3D tương ứng trong Tekla Model
        public bool DeleteFromTeklaModel { get; set; } = false;
    }

    public class DeleteEmptyCodePartsResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int DeletedPieceMarkDbCount { get; set; }
        public int DeletedJointDbCount { get; set; }
        public int DeletedTeklaModelCount { get; set; }
    }
    #endregion

    #region Update Color.
    public class UpdatePartsColorApiRequestDto
    {
        public List<int> PartIds { get; set; } = new List<int>();
        public string ColorClass { get; set; } = "1";
    }

    public class UpdatePartsColorApiResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int UpdatedCount { get; set; }
    }
    #endregion

    #region Bulk Set Part UDA
    public class SetBulkPartUdaRequestDto
    {
        public List<SetPartUdaItemDto> Items { get; set; } = new List<SetPartUdaItemDto>();
    }

    public class SetPartUdaItemDto
    {
        public int PartId { get; set; }
        public string Guid { get; set; } = string.Empty;
        public Dictionary<string, object> PipeAttributes { get; set; } = new Dictionary<string, object>();
        public Dictionary<string, object> WeldAttributes { get; set; } = new Dictionary<string, object>();
    }
    #endregion
}
