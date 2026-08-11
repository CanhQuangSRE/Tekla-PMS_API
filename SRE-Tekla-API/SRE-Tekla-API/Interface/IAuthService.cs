using SRE_Tekla_API.DTOs;

namespace SRE_Tekla_API.Interface
{
    public interface IAuthService
    {
        #region User Authentication Methods
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto> LoginAsync(LoginDto dto);
        #endregion

        #region API Key Management Methods
        Task<ApiKeyResponseDto> CreateApiKeyAsync(CreateApiKeyDto dto, string createdBy);
        Task<List<ApiKeyResponseDto>> GetAllApiKeysAsync();
        Task<bool> RevokeApiKeyAsync(long id, string updatedBy);
        #endregion
    }
}
