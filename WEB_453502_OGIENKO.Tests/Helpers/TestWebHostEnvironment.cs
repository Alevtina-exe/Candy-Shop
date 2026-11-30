using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace WEB_453502_OGIENKO.Tests.Helpers;

public class TestWebHostEnvironment : IWebHostEnvironment, IDisposable
{
    public TestWebHostEnvironment()
    {
        var root = Path.Combine(Path.GetTempPath(), "ogienko-tests-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        WebRootPath = Path.Combine(root, "wwwroot");
        ContentRootPath = root;
        Directory.CreateDirectory(WebRootPath);
    }

    public string WebRootPath { get; set; }
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public string ApplicationName { get; set; } = "Tests";
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public string ContentRootPath { get; set; }
    public string EnvironmentName { get; set; } = "Test";

    public void Dispose()
    {
        try { if (Directory.Exists(ContentRootPath)) Directory.Delete(ContentRootPath, true); }
        catch { /* ignore */ }
    }
}