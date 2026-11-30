using Microsoft.AspNetCore.Mvc;
using WEB_453502_OGIENKO.UI.Extensions;

namespace WEB_453502_OGIENKO.UI.Controllers
{
    [Route("Catalog")]
    public class GummiCandyController : Controller
    {
        private readonly IGummiCandyService _candyService;
        private readonly IGummiCategoryService _categoryService;

        public GummiCandyController(
            IGummiCandyService candyService,
            IGummiCategoryService categoryService)
        {
            _candyService = candyService;
            _categoryService = categoryService;
        }
        [Route("")]
        [Route("{category:regex(^[[a-z\\-]]+$)}")]
        [Route("{category:regex(^[[a-z\\-]]+$)}/page-{pageNo:int}")]
        [Route("page-{pageNo:int}")]
        public async Task<IActionResult> Index(string? category, int pageNo = 1)
        {
            var categoriesResponse = await _categoryService.GetCategoryListAsync();

            if (!categoriesResponse.Successfull)
                return NotFound(categoriesResponse.ErrorMessage);

            ViewData["Categories"] = categoriesResponse.Data;

            var currentCategory = categoriesResponse.Data?.FirstOrDefault(c =>
                c.NormalizedName.Equals(category, StringComparison.OrdinalIgnoreCase));

            ViewData["CurrentCategory"] = currentCategory?.Name ?? "Все";

            var productResponse = await _candyService.GetProductListAsync(category, pageNo);

            if (!productResponse.Successfull)
                return NotFound(productResponse.ErrorMessage);

            if (Request.IsAjaxRequest())
            {
                return PartialView("_CandyListPartial", productResponse.Data);
            }

            return View(productResponse.Data);
        }
    }
}