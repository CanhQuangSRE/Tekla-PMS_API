namespace SRE_Tekla_API.DTOs
{
    public class IfcExportRequestDto
    {
        public string TargetFilePath { get; set; } = string.Empty; // D:\\TeklaExport\\ExportResult.ifc"
        public string Format { get; set; } = "IFC2X3"; // "IFC2X3" hoặc "IFC4"
        public int ScopeIndex { get; set; } = 0;       // 0: All, 1: Selected
        public string ObjectColor { get; set; } = "standard"; // "standard", "by_material", "by_object_color", "SRE_STATUS"
    }

    public class ExportResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string OutputFilePath { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
    }
}
