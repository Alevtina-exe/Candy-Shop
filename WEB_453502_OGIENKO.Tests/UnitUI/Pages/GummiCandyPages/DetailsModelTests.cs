using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Moq;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Tests.Helpers;
using WEB_453502_OGIENKO.UI.Areas.Admin.Pages.GummiCandyPages;
using WEB_453502_OGIENKO.UI.Services.GummiCandyService;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Pages.GummiCandyPages;

public class DetailsModelTests
{
    private static (DetailsModel model, Mock<IGummiCandyService> candySvc) Setup()
    {
        var candySvc = new Mock<IGummiCandyService>();
        var model = new DetailsModel(candySvc.Object)
        {
            PageContext = RazorPageTestBase.CreatePageContext()
        };
        return (model, candySvc);
    }

    [Fact]
    public async Task OnGetAsync_NullId_ReturnsNotFound()
    {
        var (model, candySvc) = Setup();

        var result = await model.OnGetAsync(null);

        result.Should().BeOfType<NotFoundResult>();
        candySvc.Verify(s => s.GetProductByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task OnGetAsync_ExistingId_LoadsCandyAndReturnsPage()
    {
        var (model, candySvc) = Setup();
        var candy = new GummiCandy { Id = 3, Name = "X" };
        candySvc.Setup(s => s.GetProductByIdAsync(3))
                .ReturnsAsync(ResponseData<GummiCandy>.Success(candy));

        var result = await model.OnGetAsync(3);

        result.Should().BeOfType<PageResult>();
        model.GummiCandy.Should().BeSameAs(candy);
    }

    [Fact]
    public async Task OnGetAsync_ServiceFails_ReturnsNotFound()
    {
        var (model, candySvc) = Setup();
        candySvc.Setup(s => s.GetProductByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(ResponseData<GummiCandy>.Error("nope"));

        var result = await model.OnGetAsync(42);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task OnGetAsync_ServiceReturnsNullData_ReturnsNotFound()
    {
        var (model, candySvc) = Setup();
        candySvc.Setup(s => s.GetProductByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(ResponseData<GummiCandy>.Success(null!));

        var result = await model.OnGetAsync(42);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public async Task OnGetAsync_BoundaryIds_ReturnNotFound(int id)
    {
        var (model, candySvc) = Setup();
        candySvc.Setup(s => s.GetProductByIdAsync(id))
                .ReturnsAsync(ResponseData<GummiCandy>.Error("missing"));

        var result = await model.OnGetAsync(id);

        result.Should().BeOfType<NotFoundResult>();
    }
}