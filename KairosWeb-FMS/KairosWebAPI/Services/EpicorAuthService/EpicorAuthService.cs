using KairosWebAPI.Models.Dto;
using RestSharp;

namespace KairosWebAPI.Services.EpicorAuthService
{
    public class EpicorAuthService : IEpicorAuthService
    {
        private readonly RestClient _restClient;
        private readonly string _apiKey;
        private readonly string _authorizationKey;

        public EpicorAuthService(IConfiguration config)
        {
            var configuration = config;
            _restClient = new RestClient(configuration["kairos:API_Efx_Url"] ?? string.Empty);
            _apiKey = configuration["kairos:API_KEY"] ?? string.Empty;
            _authorizationKey = configuration["kairos:AUTHORIZATION_KEY"] ?? string.Empty;
        }

        public async Task<EpicorAuthResponseDto> AuthenticateUser(string empId, string password)
        {
            try
            {
                if (string.IsNullOrEmpty(_apiKey) || string.IsNullOrEmpty(_authorizationKey))
                {
                    return new EpicorAuthResponseDto
                    {
                        isAuthenticated = false,
                        responseMessage = "API configuration missing"
                    };
                }

                var request = new RestRequest("KFMS/UserAuthentication")
                {
                    Timeout = -1
                };

                request.AddHeader("Authorization", "Basic " + _authorizationKey);
                request.AddHeader("X-API-Key", _apiKey);
                request.AddHeader("Content-Type", "application/json");

                var data = new
                {
                    empID = empId,
                    pin = int.TryParse(password, out int pinValue) ? pinValue : 0
                };

                request.AddBody(data);

                var response = await _restClient.ExecutePostAsync<EpicorAuthResponseDto>(request);

                if (response.IsSuccessful && response.Data != null)
                {
                    return response.Data;
                }
                else
                {
                    return new EpicorAuthResponseDto
                    {
                        isAuthenticated = false,
                        responseMessage = $"Authentication failed: {response.ErrorMessage ?? "Unknown error"}"
                    };
                }
            }
            catch (Exception ex)
            {
                return new EpicorAuthResponseDto
                {
                    isAuthenticated = false,
                    responseMessage = $"Error: {ex.Message}"
                };
            }
        }
    }
}