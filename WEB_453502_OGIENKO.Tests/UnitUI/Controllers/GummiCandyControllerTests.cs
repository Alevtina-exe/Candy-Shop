using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using NSubstitute;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.UI.Controllers;
using WEB_453502_OGIENKO.UI.Services.GummiCandyService;
using WEB_453502_OGIENKO.UI.Services.GummiCategoryService;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Controllers
{
    public class NSubstituteGummiCandyControllerTests
    {
        private static (GummiCandyController ctrl, IGummiCandyService candySvc, IGummiCategoryService catSvc) Setup()
        {
            var candySvc = Substitute.For<IGummiCandyService>();
            var catSvc = Substitute.For<IGummiCategoryService>();
            var ctrl = new GummiCandyController(candySvc, catSvc);
            ctrl.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            ctrl.TempData = new TempDataDictionary(ctrl.HttpContext, Substitute.For<ITempDataProvider>());
            return (ctrl, candySvc, catSvc);
        }

        [Fact]
        public async Task Index_CategoriesFail_ReturnsNotFound()
        {
            var (ctrl, _, catSvc) = Setup();
            catSvc.GetCategoryListAsync().Returns(ResponseData<List<GummiCategory>>.Error("error"));

            var result = await ctrl.Index(null, 1);

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task Index_ProductsFail_ReturnsNotFound()
        {
            var (ctrl, candySvc, catSvc) = Setup();
            catSvc.GetCategoryListAsync().Returns(ResponseData<List<GummiCategory>>.Success(new List<GummiCategory>()));
            candySvc.GetProductListAsync(null, 1, null).Returns(ResponseData<ListModel<GummiCandy>>.Error("error"));

            var result = await ctrl.Index(null, 1);

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task Index_CategoriesServiceFailed_ReturnsNotFound()
        {
            var (ctrl, candySvc, catSvc) = Setup();

            catSvc.GetCategoryListAsync().Returns(ResponseData<List<GummiCategory>>.Error("down"));

            var result = await ctrl.Index(null, 1);

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task Index_NoCategory_PassesAllToCurrentCategory()
        {
            var (ctrl, candySvc, catSvc) = Setup();
            catSvc.GetCategoryListAsync().Returns(ResponseData<List<GummiCategory>>.Success(new List<GummiCategory>()));
            candySvc.GetProductListAsync(null, 1, null).Returns(ResponseData<ListModel<GummiCandy>>.Success(new ListModel<GummiCandy>()));

            await ctrl.Index(null, 1);

            ctrl.ViewData["CurrentCategory"].Should().Be("Все");
        }

        [Fact]
        public async Task Index_WithCategory_PassesCategoryNameToCurrentCategory()
        {
            var (ctrl, candySvc, catSvc) = Setup();
            var categories = new List<GummiCategory> { new() { Name = "Sweet", NormalizedName = "sweet" } };
            catSvc.GetCategoryListAsync().Returns(ResponseData<List<GummiCategory>>.Success(categories));
            candySvc.GetProductListAsync("sweet", 1, null).Returns(ResponseData<ListModel<GummiCandy>>.Success(new ListModel<GummiCandy>()));

            await ctrl.Index("sweet", 1);

            ctrl.ViewData["CurrentCategory"].Should().Be("Sweet");
        }

        [Fact]
        public async Task Index_Success_PassesModelToView()
        {
            var (ctrl, candySvc, catSvc) = Setup();
            var listModel = new ListModel<GummiCandy> { Items = new List<GummiCandy> { new() { Name = "Bears" } } };
            catSvc.GetCategoryListAsync().Returns(ResponseData<List<GummiCategory>>.Success(new List<GummiCategory>()));
            candySvc.GetProductListAsync(null, 1, null).Returns(ResponseData<ListModel<GummiCandy>>.Success(listModel));

            var result = await ctrl.Index(null, 1);

            var viewResult = result.Should().BeOfType<ViewResult>().Subject;
            viewResult.Model.Should().BeEquivalentTo(listModel);
        }
    }
}