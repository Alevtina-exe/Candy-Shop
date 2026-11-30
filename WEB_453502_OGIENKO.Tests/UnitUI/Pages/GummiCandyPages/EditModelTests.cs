using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Moq;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Tests.Helpers;
using WEB_453502_OGIENKO.UI.Areas.Admin.Pages.GummiCandyPages;
using WEB_453502_OGIENKO.UI.Services.GummiCandyService;
using WEB_453502_OGIENKO.UI.Services.GummiCategoryService;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Pages.GummiCandyPages;

public class EditModelTests
{
    private static (EditModel model,
                    Mock<IGummiCandyService> candySvc,
                    Mock<IGummiCategoryService> catSvc) Setup()
    {
        var candySvc = new Mock<IGummiCandyService>();
        var catSvc = new Mock<IGummiCategoryService>();
        catSvc.Setup(s => s.GetCategoryListAsync())
              .ReturnsAsync(ResponseData<List<GummiCategory>>.Success(new List<GummiCategory>
              {
                  new() { Id = 1, Name = "Sweet", NormalizedName = "sweet" }
              }));

        var model = new EditModel(candySvc.Object, catSvc.Object)
        {
            PageContext = RazorPageTestBase.CreatePageContext()
        };
        return (model, candySvc, catSvc);
    }

    // ---------- OnGetAsync ----------

    [Fact]
    public async Task OnGetAsync_NullId_ReturnsNotFound()
    {
        var (model, candySvc, catSvc) = Setup();

        var result = await model.OnGetAsync(null);

        result.Should().BeOfType<NotFoundResult>();
        candySvc.Verify(s => s.GetProductByIdAsync(It.IsAny<int>()), Times.Never);
        catSvc.Verify(s => s.GetCategoryListAsync(), Times.Never);
    }

    [Fact]
    public async Task OnGetAsync_ExistingId_LoadsCandyAndCategories()
    {
        var (model, candySvc, _) = Setup();
        var candy = new GummiCandy { Id = 3, Name = "X", CategoryId = 1 };
        candySvc.Setup(s => s.GetProductByIdAsync(3))
                .ReturnsAsync(ResponseData<GummiCandy>.Success(candy));

        var result = await model.OnGetAsync(3);

        result.Should().BeOfType<PageResult>();
        model.GummiCandy.Should().BeSameAs(candy);
        model.ViewData["CategoryId"].Should().BeOfType<SelectList>();
    }

    [Fact]
    public async Task OnGetAsync_ServiceFails_ReturnsNotFound()
    {
        var (model, candySvc, catSvc) = Setup();
        candySvc.Setup(s => s.GetProductByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(ResponseData<GummiCandy>.Error("nope"));

        var result = await model.OnGetAsync(42);

        result.Should().BeOfType<NotFoundResult>();
        catSvc.Verify(s => s.GetCategoryListAsync(), Times.Never);
    }

    [Fact]
    public async Task OnGetAsync_ServiceReturnsNullData_ReturnsNotFound()
    {
        var (model, candySvc, _) = Setup();
        candySvc.Setup(s => s.GetProductByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(ResponseData<GummiCandy>.Success(null!));

        var result = await model.OnGetAsync(42);

        result.Should().BeOfType<NotFoundResult>();
    }

    // ---------- OnPostAsync ----------

    [Fact]
    public async Task OnPostAsync_InvalidModel_ReturnsPageWithoutCallingService()
    {
        var (model, candySvc, _) = Setup();
        model.ModelState.AddModelError("GummiCandy.Name", "required");

        var result = await model.OnPostAsync();

        result.Should().BeOfType<PageResult>();
        candySvc.Verify(s => s.UpdateProductAsync(
            It.IsAny<int>(), It.IsAny<GummiCandy>(), It.IsAny<IFormFile>()), Times.Never);
    }

    [Fact]
    public async Task OnPostAsync_ValidModel_CallsUpdateAndRedirectsToIndex()
    {
        var (model, candySvc, _) = Setup();
        model.GummiCandy = new GummiCandy { Id = 9, Name = "N", Description = "d", Price = 1, CategoryId = 1 };
        candySvc.Setup(s => s.UpdateProductAsync(
            It.IsAny<int>(), It.IsAny<GummiCandy>(), It.IsAny<IFormFile>()))
            .Returns(Task.CompletedTask);

        var result = await model.OnPostAsync();

        var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.PageName.Should().Be("./Index");
        candySvc.Verify(s => s.UpdateProductAsync(9, model.GummiCandy, model.Image), Times.Once);
    }

    [Fact]
    public async Task OnPostAsync_WithImage_PassesImageToService()
    {
        var (model, candySvc, _) = Setup();
        var file = TestFormFile.Create("photo.png", "bytes");
        model.GummiCandy = new GummiCandy { Id = 9, Name = "N", Description = "d", Price = 1, CategoryId = 1 };
        model.Image = file;

        candySvc.Setup(s => s.UpdateProductAsync(
            It.IsAny<int>(), It.IsAny<GummiCandy>(), It.IsAny<IFormFile>()))
            .Returns(Task.CompletedTask);

        await model.OnPostAsync();

        candySvc.Verify(s => s.UpdateProductAsync(9, model.GummiCandy, file), Times.Once);
    }
}