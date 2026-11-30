using FluentAssertions;
using WEB_453502_OGIENKO.UI.Services.FileService;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Services;

public class LocalFileServiceTests
{
    [Fact]
    public async Task SaveFileAsync_CreatesImagesFolderAndWritesFile()
    {
        using var env = new TestWebHostEnvironment();
        var svc = new LocalFileService(env);
        var file = TestFormFile.Create("photo.png", "abc");

        var relativePath = await svc.SaveFileAsync(file);

        relativePath.Should().StartWith("Images/").And.EndWith(".png");
        var full = Path.Combine(env.WebRootPath, relativePath);
        File.Exists(full).Should().BeTrue();
        File.ReadAllText(full).Should().Be("abc");
    }

    [Fact]
    public async Task SaveFileAsync_GeneratesUniqueNames()
    {
        using var env = new TestWebHostEnvironment();
        var svc = new LocalFileService(env);

        var p1 = await svc.SaveFileAsync(TestFormFile.Create("a.jpg", "1"));
        var p2 = await svc.SaveFileAsync(TestFormFile.Create("a.jpg", "2"));

        p1.Should().NotBe(p2);
    }

    [Fact]
    public async Task SaveFileAsync_UsesForwardSlashesInResult()
    {
        using var env = new TestWebHostEnvironment();
        var svc = new LocalFileService(env);

        var result = await svc.SaveFileAsync(TestFormFile.Create("x.jpg", "1"));

        result.Should().NotContain("\\");
    }

    [Fact]
    public async Task SaveFileAsync_PreservesOriginalExtension()
    {
        using var env = new TestWebHostEnvironment();
        var svc = new LocalFileService(env);

        var result = await svc.SaveFileAsync(TestFormFile.Create("image.WEBP", "1"));

        result.Should().EndWith(".WEBP");
    }
}