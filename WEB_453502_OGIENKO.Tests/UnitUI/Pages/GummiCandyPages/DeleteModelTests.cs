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

public class DeleteModelTests
{
    private static (DeleteModel model, Mock<IGummiCandyService> candySvc) Setup()
    {
        var candySvc = new Mock<IGummiCandyService>();
        var model = new DeleteModel(candySvc.Object)
        {
            PageContext = RazorPageTestBase.CreatePageContext()
        };
        return (model, candySvc);
    }

    // ---------- OnGetAsync ----------

    [Fact]
    public async Task OnGetAsync_ExistingId_LoadsCandyAndReturnsPage()
    {
        // Arrange
        var (model, candySvc) = Setup();
        var candy = new GummiCandy { Id = 5, Name = "Bears" };
        candySvc.Setup(s => s.GetProductByIdAsync(5))
                .ReturnsAsync(ResponseData<GummiCandy>.Success(candy));

        // Act
        var result = await model.OnGetAsync(5);

        // Assert
        result.Should().BeOfType<PageResult>();
        model.GummiCandy.Should().BeSameAs(candy);
    }

    [Fact]
    public async Task OnGetAsync_ServiceFails_ReturnsNotFound()
    {
        var (model, candySvc) = Setup();
        candySvc.Setup(s => s.GetProductByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(ResponseData<GummiCandy>.Error("not found"));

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

    // ---------- OnPostAsync ----------

    [Fact]
    public async Task OnPostAsync_CallsServiceAndRedirectsToIndex()
    {
        // Arrange
        var (model, candySvc) = Setup();
        candySvc.Setup(s => s.DeleteProductAsync(7)).Returns(Task.CompletedTask);

        // Act
        var result = await model.OnPostAsync(7);

        // Assert
        var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.PageName.Should().Be("./Index");
        candySvc.Verify(s => s.DeleteProductAsync(7), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public async Task OnPostAsync_BoundaryIds_StillCallServiceAndRedirect(int id)
    {
        var (model, candySvc) = Setup();
        candySvc.Setup(s => s.DeleteProductAsync(id)).Returns(Task.CompletedTask);

        var result = await model.OnPostAsync(id);

        result.Should().BeOfType<RedirectToPageResult>();
        candySvc.Verify(s => s.DeleteProductAsync(id), Times.Once);
    }
}