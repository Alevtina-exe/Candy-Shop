namespace WEB_453502_OGIENKO.UI.Services.GummiCandyService
{
    public interface IGummiCandyService
    {
        Task<ResponseData<ListModel<GummiCandy>>> GetProductListAsync(
            string? categoryNormalizedName,
            int pageNo = 1,
            int? pageSize = null);
        public Task<ResponseData<GummiCandy>> GetProductByIdAsync(int id);
        public Task UpdateProductAsync(int id, GummiCandy product, IFormFile? formFile);
        public Task DeleteProductAsync(int id);
        public Task<ResponseData<GummiCandy>> CreateProductAsync(GummiCandy product, IFormFile? formFile);
    }
}
