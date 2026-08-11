using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Interface
{
    public interface ITeklaService
    {
        Task<ConnectionStatusDto> TestConnectionAsync();
        Task<ExportResultDto> ExportIfcAsync(IfcExportRequestDto request);
        Task<List<string>> GetColorSettingsAsync();
        Task<UdaTabResponseDto?> GetUdaByTabAsync(GetUdaRequestDto request);
        //Task<List<BeamDetailDto>> GetAllBeamDetailsAsync();

        Task<List<BeamSimpleDto>> GetSimpleBeamsAsync();
        Task<PartDynamicUdaResponseDto?> GetPartUdasAsync(GetPartUdaRequestDto request);
        Task<SetPartUdaResponseDto> SetPartUdasAsync(SetPartUdaRequestDto request);
        Task<SetGlobalProjectInfoResponseDto> SetGlobalProjectInfoAsync(SetGlobalProjectInfoRequestDto request);
        Task<DeletePartsResponseDto> DeletePartsFromAgentAsync(List<int> partIds);
        Task<UpdatePartsColorApiResponseDto> UpdatePartsColorAsync(List<int> partIds, string colorClass);
        Task<SetPartUdaResponseDto> SetBulkPartUdasAsync(SetBulkPartUdaRequestDto request);

    }
}
