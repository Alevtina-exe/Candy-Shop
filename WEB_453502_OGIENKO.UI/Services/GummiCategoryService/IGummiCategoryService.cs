namespace WEB_453502_OGIENKO.UI.Services.GummiCategoryService
{
    public interface IGummiCategoryService
    {
        public Task<ResponseData<List<GummiCategory>>> GetCategoryListAsync();
    }
}
