using Microsoft.AspNetCore.Http;
using System.Text;

namespace WEB_453502_OGIENKO.Tests.Helpers;

public static class TestFormFile
{
    public static IFormFile Create(string fileName = "test.jpg",
                                   string content = "fake-image-bytes",
                                   string contentType = "image/jpeg")
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }
}