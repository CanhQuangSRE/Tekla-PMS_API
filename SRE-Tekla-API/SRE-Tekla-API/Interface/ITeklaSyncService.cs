using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Interface
{
    public interface ITeklaSyncService
    {
        #region Sync Tekla Model to Database , Update UDA from PMS To Tekla Model
        Task<SyncResultDto> SyncTeklaModelToDbAsync(SyncModelRequestDto request, string currentUser);
        //Task<bool> PushPmsDataToDbAndTeklaAsync(UpdateUdaFromPmsDto dto, string updatedBy);
        Task<SetGlobalProjectInfoResponseDto> SetGlobalProjectInfoAndDbAsync(SetGlobalProjectInfoRequestDto dto, string updatedBy);
        #endregion

        #region Sync PMS Data to Tekla Model
        Task<PmsSyncResponseDto> SyncCuttingPiecemarkAsync(PmsCuttingSyncRequestDto dto, string updatedBy);
        Task<PmsSyncResponseDto> SyncFitupNdtJointAsync(PmsJointSyncRequestDto dto, string updatedBy);
        #endregion
        #region
        Task<DeleteEmptyCodePartsResponseDto> DeleteEmptyCodePartsAsync(DeleteEmptyCodePartsRequestDto dto);
        #endregion
        Task<UpdatePartsColorApiResponseDto> UpdatePartsColorAsync(UpdatePartsColorApiRequestDto dto);
    }
}
