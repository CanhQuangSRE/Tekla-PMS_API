namespace SRE_Tekla_API.DTOs
{
    public class ConnectionStatusDto
    {
        public bool IsConnected { get; set; }
        public string Message { get; set; } = string.Empty;
        public string ModelName { get; set; } = string.Empty;
        public string ModelPath { get; set; } = string.Empty;
    }
}
