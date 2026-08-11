using SRE_Tekla_API.DTOs;
using SRE_Tekla_API.Interface;

namespace SRE_Tekla_API.Services
{
    public class TeklaService : ITeklaService
    {
        private readonly HttpClient _httpClient;
        private const string AgentBaseUrl = "http://localhost:8080/"; 


        public TeklaService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }


        public async Task<ConnectionStatusDto> TestConnectionAsync()
        {
            try
            {
                // Gọi sang TeklaAgent (.NET 4.8)
                var response = await _httpClient.GetFromJsonAsync<ConnectionStatusDto>($"{AgentBaseUrl}test");

                return response ?? new ConnectionStatusDto
                {
                    IsConnected = false,
                    Message = "Không nhận được phản hồi từ Tekla Agent."
                };
            }
            catch (HttpRequestException)
            {
                return new ConnectionStatusDto
                {
                    IsConnected = false,
                    Message = "Lỗi: Không thể kết nối tới Tekla Agent! Hãy đảm bảo ứng dụng TeklaAgent (.NET 4.8) đang chạy."
                };
            }
            catch (Exception ex)
            {
                return new ConnectionStatusDto
                {
                    IsConnected = false,
                    Message = $"Lỗi Web API: {ex.Message}"
                };
            }
        }

        public async Task<ExportResultDto> ExportIfcAsync(IfcExportRequestDto request)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("http://localhost:8080/api/ifc/export", request);
                return await response.Content.ReadFromJsonAsync<ExportResultDto>()
                       ?? new ExportResultDto { Success = false, Message = "Không thể parse dữ liệu từ Agent." };
            }
            catch (Exception ex)
            {
                return new ExportResultDto { Success = false, Message = $"Lỗi kết nối Agent: {ex.Message}" };
            }
        }

        public async Task<List<string>> GetColorSettingsAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<string>>("http://localhost:8080/api/ifc/colors")
                       ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        public async Task<UdaTabResponseDto?> GetUdaByTabAsync(GetUdaRequestDto request)
        {
            // Gọi tới HttpListener tại URL: http://localhost:8080/api/uda/get-by-tab
            var response = await _httpClient.PostAsJsonAsync("http://localhost:8080/api/uda/get-by-tab", request);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content.ReadFromJsonAsync<UdaTabResponseDto>();
        }

        //public async Task<List<BeamDetailDto>> GetAllBeamDetailsAsync()
        //{
        //    var response = await _httpClient.GetAsync("http://localhost:8080/api/uda/get-all-beams");

        //    if (!response.IsSuccessStatusCode)
        //    {
        //        return new List<BeamDetailDto>();
        //    }

        //    return await response.Content.ReadFromJsonAsync<List<BeamDetailDto>>() ?? new List<BeamDetailDto>();
        //}

        public async Task<List<BeamSimpleDto>> GetSimpleBeamsAsync()
        {
            var response = await _httpClient.GetAsync("http://localhost:8080/api/uda/get-beams");
            if (!response.IsSuccessStatusCode) return new List<BeamSimpleDto>();
            return await response.Content.ReadFromJsonAsync<List<BeamSimpleDto>>() ?? new List<BeamSimpleDto>();
        }

        public async Task<PartDynamicUdaResponseDto?> GetPartUdasAsync(GetPartUdaRequestDto request)
        {
            var response = await _httpClient.PostAsJsonAsync("http://localhost:8080/api/uda/get-part-udas", request);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<PartDynamicUdaResponseDto>();
        }

        public async Task<SetPartUdaResponseDto> SetPartUdasAsync(SetPartUdaRequestDto request)
        {
            // Giả định _httpClient đã được cấu hình BaseAddress chỉ tới TeklaAgent (ví dụ http://localhost:8080)
            var response = await _httpClient.PostAsJsonAsync("http://localhost:8080/api/uda/set-part-udas", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<SetPartUdaResponseDto>();
                return result ?? new SetPartUdaResponseDto { Success = false, Message = "Phản hồi rỗng từ Agent." };
            }

            return new SetPartUdaResponseDto
            {
                Success = false,
                Message = $"Lỗi kết nối TeklaAgent: {response.StatusCode}"
            };
        }

        public async Task<SetGlobalProjectInfoResponseDto> SetGlobalProjectInfoAsync(SetGlobalProjectInfoRequestDto request)
        {
            var response = await _httpClient.PostAsJsonAsync("http://localhost:8080/api/uda/set-global-project-info", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<SetGlobalProjectInfoResponseDto>();
                return result ?? new SetGlobalProjectInfoResponseDto { Success = false, Message = "Phản hồi rỗng từ TeklaAgent." };
            }

            return new SetGlobalProjectInfoResponseDto
            {
                Success = false,
                Message = $"Lỗi kết nối TeklaAgent: {response.StatusCode}"
            };
        }

        public async Task<DeletePartsResponseDto> DeletePartsFromAgentAsync(List<int> partIds)
        {
            var request = new { PartIds = partIds };
            var response = await _httpClient.PostAsJsonAsync("http://localhost:8080/api/uda/delete-parts", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DeletePartsResponseDto>();
                return result ?? new DeletePartsResponseDto { Success = false, Message = "Phản hồi rỗng từ Agent." };
            }

            return new DeletePartsResponseDto
            {
                Success = false,
                Message = $"Lỗi kết nối TeklaAgent: {response.StatusCode}"
            };
        }

        #region Update Parts Color
        public async Task<UpdatePartsColorApiResponseDto> UpdatePartsColorAsync(List<int> partIds, string colorClass)
        {
            var request = new { PartIds = partIds, ColorClass = colorClass };
            var response = await _httpClient.PostAsJsonAsync("http://localhost:8080/api/uda/update-color", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<UpdatePartsColorApiResponseDto>();
                return result ?? new UpdatePartsColorApiResponseDto { Success = false, Message = "Phản hồi rỗng từ Agent." };
            }

            return new UpdatePartsColorApiResponseDto
            {
                Success = false,
                Message = $"Lỗi kết nối TeklaAgent: {response.StatusCode}"
            };
        }
        #endregion

        public async Task<SetPartUdaResponseDto> SetBulkPartUdasAsync(SetBulkPartUdaRequestDto request)
        {
            var response = await _httpClient.PostAsJsonAsync("http://localhost:8080/api/uda/set-bulk-part-udas", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<SetPartUdaResponseDto>();
                return result ?? new SetPartUdaResponseDto { Success = false, Message = "Phản hồi rỗng từ Agent." };
            }

            return new SetPartUdaResponseDto
            {
                Success = false,
                Message = $"Lỗi kết nối TeklaAgent: {response.StatusCode}"
            };
        }
    }

}
