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

public class CreateModelTests
{
    private static (CreateModel model,
                    Mock<IGummiCandyService> candySvc,
                    Mock<IGummiCategoryService> catSvc) Setup(
        ResponseData<List<GummiCategory>>? categoriesResponse = null)
    {
        var candySvc = new Mock<IGummiCandyService>();
        var catSvc = new Mock<IGummiCategoryService>();

        catSvc.Setup(s => s.GetCategoryListAsync())
              .ReturnsAsync(categoriesResponse
                  ?? ResponseData<List<GummiCategory>>.Success(new List<GummiCategory>
                  {
                      new() { Id = 1, Name = "Sweet", NormalizedName = "sweet" },
                      new() { Id = 2, Name = "Sour",  NormalizedName = "sour" }
                  }));

        var model = new CreateModel(candySvc.Object, catSvc.Object)
        {
            PageContext = RazorPageTestBase.CreatePageContext()
        };

        return (model, candySvc, catSvc);
    }

    // ---------- OnGetAsync ----------

    [Fact]
    public async Task OnGetAsync_ServiceSucceeds_PutsSelectListInViewData()
    {
        // Arrange
        var (model, _, catSvc) = Setup();

        // Act
        var result = await model.OnGetAsync();

        // Assert
        result.Should().BeOfType<PageResult>();
        model.ViewData["CategoryId"].Should().BeOfType<SelectList>();
        var selectList = (SelectList)model.ViewData["CategoryId"]!;
        selectList.Count().Should().Be(2);
        catSvc.Verify(s => s.GetCategoryListAsync(), Times.Once);
    }

    [Fact]
    public async Task OnGetAsync_ServiceFails_DoesNotPopulateViewData()
    {
        // Arrange
        var (model, _, _) = Setup(
            ResponseData<List<GummiCategory>>.Error("boom"));

        // Act
        var result = await model.OnGetAsync();

        // Assert
        result.Should().BeOfType<PageResult>();
        model.ViewData["CategoryId"].Should().BeNull();
    }

    [Fact]
    public async Task OnGetAsync_ServiceReturnsNullData_DoesNotPopulateViewData()
    {
        // Arrange — Successfull = true, но Data = null (граничный случай)
        var response = ResponseData<List<GummiCategory>>.Success(null!);
        var (model, _, _) = Setup(response);

        // Act
        var result = await model.OnGetAsync();

        // Assert
        result.Should().BeOfType<PageResult>();
        model.ViewData["CategoryId"].Should().BeNull();
    }

    // ---------- OnPostAsync ----------

    [Fact]
    public async Task OnPostAsync_InvalidModel_ReturnsPageAndReloadsCategories()
    {
        // Arrange
        var (model, candySvc, catSvc) = Setup();
        model.ModelState.AddModelError("GummiCandy.Name", "required");

        // Act
        var result = await model.OnPostAsync();

        // Assert
        result.Should().BeOfType<PageResult>();
        model.ViewData["CategoryId"].Should().BeOfType<SelectList>();
        catSvc.Verify(s => s.GetCategoryListAsync(), Times.Once);
        candySvc.Verify(s => s.CreateProductAsync(
            It.IsAny<GummiCandy>(), It.IsAny<IFormFile>()), Times.Never);
    }

    [Fact]
    public async Task OnPostAsync_Success_RedirectsToIndex()
    {
        // Arrange
        var (model, candySvc, _) = Setup();
        model.GummiCandy = new GummiCandy { Name = "N", Description = "d", Price = 1, CategoryId = 1 };

        candySvc.Setup(s => s.CreateProductAsync(It.IsAny<GummiCandy>(), It.IsAny<IFormFile>()))
                .ReturnsAsync(ResponseData<GummiCandy>.Success(new GummiCandy { Id = 1 }));

        // Act
        var result = await model.OnPostAsync();

        // Assert
        var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.PageName.Should().Be("./Index");
        candySvc.Verify(s => s.CreateProductAsync(model.GummiCandy, model.Image), Times.Once);
    }

    [Fact]
    public async Task OnPostAsync_ServiceFails_AddsModelErrorAndReturnsPage()
    {
        // Arrange
        var (model, candySvc, _) = Setup();
        model.GummiCandy = new GummiCandy { Name = "N", Description = "d", Price = 1, CategoryId = 1 };

        candySvc.Setup(s => s.CreateProductAsync(It.IsAny<GummiCandy>(), It.IsAny<IFormFile>()))
                .ReturnsAsync(ResponseData<GummiCandy>.Error("db down"));

        // Act
        var result = await model.OnPostAsync();

        // Assert
        result.Should().BeOfType<PageResult>();
        model.ModelState.IsValid.Should().BeFalse();
        model.ModelState[string.Empty]!.Errors
            .Should().ContainSingle().Which.ErrorMessage.Should().Be("db down");
    }

    [Fact]
    public async Task OnPostAsync_ServiceFailsWithoutMessage_UsesFallbackMessage()
    {
        // Arrange
        var (model, candySvc, _) = Setup();
        model.GummiCandy = new GummiCandy { Name = "N", Description = "d", Price = 1, CategoryId = 1 };

        candySvc.Setup(s => s.CreateProductAsync(It.IsAny<GummiCandy>(), It.IsAny<IFormFile>()))
                .ReturnsAsync(new ResponseData<GummiCandy>
                {
                    Successfull = false,
                    ErrorMessage = null
                });

        // Act
        var result = await model.OnPostAsync();

        // Assert
        result.Should().BeOfType<PageResult>();
        model.ModelState[string.Empty]!.Errors
            .Should().ContainSingle().Which.ErrorMessage.Should().Be("Ошибка сохранения");
    }

    [Fact]
    public async Task OnPostAsync_WithImage_PassesImageToService()
    {
        // Arrange
        var (model, candySvc, _) = Setup();
        var file = TestFormFile.Create("photo.png", "bytes");
        model.GummiCandy = new GummiCandy { Name = "N", Description = "d", Price = 1, CategoryId = 1 };
        model.Image = file;

        candySvc.Setup(s => s.CreateProductAsync(It.IsAny<GummiCandy>(), It.IsAny<IFormFile>()))
                .ReturnsAsync(ResponseData<GummiCandy>.Success(new GummiCandy { Id = 1 }));

        // Act
        await model.OnPostAsync();

        // Assert
        candySvc.Verify(s => s.CreateProductAsync(model.GummiCandy, file), Times.Once);
    }
}