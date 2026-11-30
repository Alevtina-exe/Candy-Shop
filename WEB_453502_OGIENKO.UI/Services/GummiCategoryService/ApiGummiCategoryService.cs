using System.Text.Json;

namespace WEB_453502_OGIENKO.UI.Services.GummiCategoryService
{
    public class ApiGummiCategoryService : IGummiCategoryService
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _serializerOptions;
        private readonly ILogger<ApiGummiCategoryService> _logger;

        public ApiGummiCategoryService(
            HttpClient httpClient,
            ILogger<ApiGummiCategoryService> logger)
        {
            _httpClient = httpClient;
            _serializerOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            _logger = logger;
        }

        public async Task<ResponseData<List<GummiCategory>>> GetCategoryListAsync()
        {
            var response = await _httpClient.GetAsync(_httpClient.BaseAddress);

            if (response.IsSuccessStatusCode)
            {
                try
                {
                    var categories = await response.Content
                        .ReadFromJsonAsync<List<GummiCategory>>(_serializerOptions);

                    return ResponseData<List<GummiCategory>>.Success(categories ?? new List<GummiCategory>());
                }
                catch (JsonException ex)
                {
                    _logger.LogError($"-----> Ошибка: {ex.Message}");
                    return ResponseData<List<GummiCategory>>.Error($"Ошибка: {ex.Message}");
                }
            }

            _logger.LogError($"-----> Данные не получены от сервера. Error: {response.StatusCode}");
            return ResponseData<List<GummiCategory>>.Error($"Данные не получены от сервера. Error: {response.StatusCode}");
        }
    }
}