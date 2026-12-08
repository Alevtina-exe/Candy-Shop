using System.Text.Json;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.UI.Services.GummiCandyService
{
    public class ApiGummiCandyService : IGummiCandyService
    {
        private readonly HttpClient _httpClient;
        private readonly int _pageSize;
        private readonly JsonSerializerOptions _serializerOptions;
        private readonly ILogger<ApiGummiCandyService> _logger;
        private readonly ITokenAccessor _tokenAccessor;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ApiGummiCandyService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<ApiGummiCandyService> logger,
            ITokenAccessor tokenAccessor,
            IHttpContextAccessor httpContextAccessor)
        {
            _httpClient = httpClient;
            _pageSize = int.Parse(configuration.GetSection("ItemsPerPage").Value ?? "12");

            _serializerOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            };

            _logger = logger;
            _tokenAccessor = tokenAccessor;
            _httpContextAccessor = httpContextAccessor;
        }

        private async Task<bool> TrySetAuthorizationHeaderAsync()
        {
            var isAuthenticated =
                _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

            if (!isAuthenticated)
            {
                return false;
            }

            try
            {
                await _tokenAccessor.SetAuthorizationHeaderAsync(_httpClient);
                return true;
            }
            catch (Exception e)
            {
                _logger.LogWarning("Не удалось установить Bearer-токен: {Message}", e.Message);
                return false;
            }
        }

        public async Task<ResponseData<ListModel<GummiCandy>>> GetProductListAsync(
            string? categoryNormalizedName,
            int pageNo = 1,
            int? pageSize = null)
        {
            // Токен опционален: API разрешает анонимный доступ к каталогу.
            await TrySetAuthorizationHeaderAsync();

            if (pageNo < 1) pageNo = 1;
            var effectivePageSize = pageSize.GetValueOrDefault(_pageSize);
            if (effectivePageSize < 1) effectivePageSize = _pageSize;

            if (_httpClient.BaseAddress is null)
            {
                return ResponseData<ListModel<GummiCandy>>.Error(
                    "Не задан BaseAddress у HttpClient.");
            }

            var relativePath = string.IsNullOrEmpty(categoryNormalizedName)
                ? string.Empty
                : categoryNormalizedName.Trim('/');

            var queryParams = new Dictionary<string, string?>
            {
                ["pageNo"] = pageNo.ToString(),
                ["pageSize"] = effectivePageSize.ToString()
            };

            var uriBuilder = new UriBuilder(_httpClient.BaseAddress)
            {
                Path = $"{_httpClient.BaseAddress.AbsolutePath.TrimEnd('/')}/{relativePath}".TrimEnd('/')
            };
            uriBuilder.Query = QueryString.Create(queryParams).Value?.TrimStart('?') ?? string.Empty;

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.GetAsync(uriBuilder.Uri);
            }
            catch (Exception e)
            {
                _logger.LogError("-----> Ошибка запроса: {Message}", e.Message);
                return ResponseData<ListModel<GummiCandy>>.Error(
                    $"Ошибка запроса: {e.Message}");
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "-----> Данные не получены от сервера. Error: {StatusCode}",
                    response.StatusCode);
                return ResponseData<ListModel<GummiCandy>>.Error(
                    $"Данные не получены от сервера. Error: {response.StatusCode}");
            }

            try
            {
                var data = await response.Content
                    .ReadFromJsonAsync<ResponseData<ListModel<GummiCandy>>>(_serializerOptions);

                if (data is null)
                {
                    return ResponseData<ListModel<GummiCandy>>.Error("Ошибка десериализации.");
                }

                if (data.Data is not null)
                {
                    if (data.Data.CurrentPage < 1) data.Data.CurrentPage = pageNo;
                    if (data.Data.TotalPages < 1) data.Data.TotalPages = 1;
                }

                return data;
            }
            catch (JsonException ex)
            {
                _logger.LogError("-----> Ошибка: {Message}", ex.Message);
                return ResponseData<ListModel<GummiCandy>>.Error($"Ошибка: {ex.Message}");
            }
        }

        public async Task<ResponseData<GummiCandy>> GetProductByIdAsync(int id)
        {
            await TrySetAuthorizationHeaderAsync();

            var baseUri = _httpClient.BaseAddress?.AbsoluteUri.TrimEnd('/') ?? "";
            var requestUrl = $"{baseUri}/{id}";

            var response = await _httpClient.GetAsync(requestUrl);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content
                    .ReadFromJsonAsync<ResponseData<GummiCandy>>(_serializerOptions);
                return result ?? ResponseData<GummiCandy>.Error("Не удалось распарсить данные.");
            }

            _logger.LogError("-----> Ошибка GetProductByIdAsync: {StatusCode}", response.StatusCode);
            return ResponseData<GummiCandy>.Error($"Объект не найден. Error: {response.StatusCode}");
        }

        public async Task<ResponseData<GummiCandy>> CreateProductAsync(
            GummiCandy product,
            IFormFile? formFile)
        {
            if (!await TrySetAuthorizationHeaderAsync())
            {
                return ResponseData<GummiCandy>.Error(
                    "Объект не добавлен. Error: требуется авторизация (POWER-USER)");
            }

            var baseUri = _httpClient.BaseAddress?.AbsoluteUri.TrimEnd('/') ?? "";
            var content = new MultipartFormDataContent();

            if (formFile != null)
            {
                var streamContent = new StreamContent(formFile.OpenReadStream());
                content.Add(streamContent, "file", formFile.FileName);
            }

            content.Add(new StringContent(product.Name ?? ""), "Name");
            content.Add(new StringContent(product.Description ?? ""), "Description");
            content.Add(new StringContent(
                product.Price.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                "Price");
            content.Add(new StringContent(
                product.WeightGrams.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                "WeightGrams");
            content.Add(new StringContent(product.CategoryId.ToString()), "CategoryId");

            var response = await _httpClient.PostAsync(baseUri, content);

            if (response.IsSuccessStatusCode)
            {
                var responseData = await response.Content
                    .ReadFromJsonAsync<ResponseData<GummiCandy>>(_serializerOptions);
                return responseData ?? ResponseData<GummiCandy>.Success(product);
            }

            _logger.LogError("-----> Объект не создан. Error: {StatusCode}", response.StatusCode);
            return ResponseData<GummiCandy>.Error(
                $"Объект не добавлен. Error: {response.StatusCode}");
        }

        public async Task UpdateProductAsync(int id, GummiCandy product, IFormFile? formFile)
        {
            if (!await TrySetAuthorizationHeaderAsync())
            {
                _logger.LogError("-----> Объект {Id} не обновлён: нет токена", id);
                return;
            }

            var baseUri = _httpClient.BaseAddress?.AbsoluteUri.TrimEnd('/') ?? "";
            var requestUrl = $"{baseUri}/{id}";

            var content = new MultipartFormDataContent();

            if (formFile != null)
            {
                var streamContent = new StreamContent(formFile.OpenReadStream());
                content.Add(streamContent, "file", formFile.FileName);
            }

            content.Add(new StringContent(product.Name ?? ""), "Name");
            content.Add(new StringContent(product.Description ?? ""), "Description");
            content.Add(new StringContent(
                product.Price.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                "Price");
            content.Add(new StringContent(
                product.WeightGrams.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                "WeightGrams");
            content.Add(new StringContent(product.CategoryId.ToString()), "CategoryId");

            var response = await _httpClient.PutAsync(requestUrl, content);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "-----> Ошибка обновления объекта {Id}: {StatusCode}",
                    id, response.StatusCode);
            }
        }

        public async Task DeleteProductAsync(int id)
        {
            if (!await TrySetAuthorizationHeaderAsync())
            {
                _logger.LogError("-----> Объект {Id} не удалён: нет токена", id);
                return;
            }

            var baseUri = _httpClient.BaseAddress?.AbsoluteUri.TrimEnd('/') ?? "";
            var requestUrl = $"{baseUri}/{id}";

            var response = await _httpClient.DeleteAsync(requestUrl);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "-----> Ошибка удаления объекта {Id}: {StatusCode}",
                    id, response.StatusCode);
            }
        }
    }
}
