using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SRE_Tekla_API.Data;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace SRE_Tekla_API.Services
{
    public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions { }

    public class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
    {
        private const string API_KEY_HEADER_NAME = "X-API-KEY";
        private readonly ApplicationDbContext _dbContext;

        public ApiKeyAuthenticationHandler(
            IOptionsMonitor<ApiKeyAuthenticationOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ISystemClock clock,
            ApplicationDbContext dbContext) : base(options, logger, encoder, clock)
        {
            _dbContext = dbContext;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(API_KEY_HEADER_NAME, out var apiKeyHeaderValues))
            {
                return AuthenticateResult.NoResult(); // Không có header X-API-KEY -> Nhường cho Scheme khác (JWT)
            }

            var providedApiKey = apiKeyHeaderValues.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(providedApiKey))
            {
                return AuthenticateResult.NoResult();
            }

            // Kiểm tra Key trong Database
            var keyEntity = await _dbContext.ApiKeys
                .FirstOrDefaultAsync(k => k.Key == providedApiKey);

            if (keyEntity == null)
            {
                return AuthenticateResult.Fail("API Key không hợp lệ.");
            }

            if (!keyEntity.IsActive)
            {
                return AuthenticateResult.Fail("API Key đã bị thu hồi.");
            }

            if (DateTime.Now > keyEntity.ExpirationDate)
            {
                return AuthenticateResult.Fail("API Key đã hết hạn sử dụng.");
            }

            // Tạo Identity Claim đại diện cho Client PMS
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, keyEntity.Id.ToString()),
                new Claim(ClaimTypes.Name, keyEntity.ClientName),
                new Claim(ClaimTypes.Role, "PMSClient")
            };

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }
    }
}