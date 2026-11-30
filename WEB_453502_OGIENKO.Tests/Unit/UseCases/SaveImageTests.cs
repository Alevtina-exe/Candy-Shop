using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using WEB_453502_OGIENKO.API.Use_Cases;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.Unit.UseCases;

public class SaveImageTests
{
    private static (SaveImageHandler handler, TestWebHostEnvironment env) Setup()
    {
        var env = new TestWebHostEnvironment();
        var ctxAccessor = new Mock<IHttpContextAccessor>();
        ctxAccessor.SetupGet(a => a.HttpContext).Returns(new DefaultHttpContext());
        return (new SaveImageHandler(env, ctxAccessor.Object), env);
    }

    [Fact]
    public async Task Handle_NullFile_ReturnsDefaultPath()
    {
        var (handler, env) = Setup();
        using var _ = env;

        var result = await handler.Handle(new SaveImage(null!), CancellationToken.None);

        result.Should().Be("Images/noimage.jpg");
    }

    [Fact]
    public async Task Handle_EmptyFile_ReturnsDefaultPath()
    {
        var (handler, env) = Setup();
        using var _ = env;
        var empty = TestFormFile.Create("x.jpg", "");

        var result = await handler.Handle(new SaveImage(empty), CancellationToken.None);

        result.Should().Be("Images/noimage.jpg");
    }

    [Fact]
    public async Task Handle_ValidFile_SavesAndReturnsRelativePath()
    {
        var (handler, env) = Setup();
        using var _ = env;
        var file = TestFormFile.Create("pic.png", "content");

        var result = await handler.Handle(new SaveImage(file), CancellationToken.None);

        result.Should().StartWith("Images/").And.EndWith(".png");
        var savedPath = Path.Combine(env.WebRootPath, result);
        File.Exists(savedPath).Should().BeTrue();
    }

    [Fact]
    public async Task Handle_CreatesImagesFolderIfMissing()
    {
        var (handler, env) = Setup();
        using var _ = env;

        var imagesDir = Path.Combine(env.WebRootPath, "Images");
        if (Directory.Exists(imagesDir))
        {
            Directory.Delete(imagesDir, true);
        }
        Directory.Exists(imagesDir).Should().BeFalse("тест должен стартовать без папки Images");

        var file = TestFormFile.Create("a.jpg", "x");

        var result = await handler.Handle(new SaveImage(file), CancellationToken.None);

        Directory.Exists(imagesDir).Should().BeTrue();
        File.Exists(Path.Combine(env.WebRootPath, result)).Should().BeTrue();
    }
}