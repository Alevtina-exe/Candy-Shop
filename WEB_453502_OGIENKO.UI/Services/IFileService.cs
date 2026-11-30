namespace WEB_453502_OGIENKO.UI.Services
{
    public interface IFileService
    {
        Task<string> SaveFileAsync(IFormFile file);
    }
}
