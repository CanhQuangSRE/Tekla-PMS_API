using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeklaAgent.DTOs
{
    public class IfcExportRequestDto
    {
        public string TargetFilePath { get; set; } = string.Empty;
        public string Format { get; set; } = "IFC2x3"; // "IFC2X3" hoặc "IFC4"
        public int ScopeIndex { get; set; } = 0; // 0: All, 1: Selected objects.
        public string ObjectColor { get; set; } = "standard";
    }

    public class ExportResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string OutputFilePath { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
    }
}
