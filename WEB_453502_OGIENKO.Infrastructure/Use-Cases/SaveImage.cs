using MediatR;

namespace WEB_453502_OGIENKO.Infrastructure.Use_Cases
{
    public sealed record SaveImage(IFormFile File) : IRequest<string>;

    public class SaveImageHandler : IRequestHandler<SaveImage, string>
    {
        private readonly IWebHostEnvironment _env;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public SaveImageHandler(IWebHostEnvironment env, IHttpContextAccessor httpContextAccessor)
        {
            _env = env;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<string> Handle(SaveImage request, CancellationToken cancellationToken)
        {
            if (request.File == null || request.File.Length == 0)
            {
                return "Images/noimage.jpg";
            }

            var webRootPath = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var imagesPath = Path.Combine(webRootPath, "Images");

            if (!Directory.Exists(imagesPath))
            {
                Directory.CreateDirectory(imagesPath);
            }

            var randomFileName = $"{Path.GetRandomFileName()}{Path.GetExtension(request.File.FileName)}";
            var savePath = Path.Combine(imagesPath, randomFileName);

            using (var stream = new FileStream(savePath, FileMode.Create))
            {
                await request.File.CopyToAsync(stream, cancellationToken);
            }

            return $"Images/{randomFileName}";
        }
    }
}