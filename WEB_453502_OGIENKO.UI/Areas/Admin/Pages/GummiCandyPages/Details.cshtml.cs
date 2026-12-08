using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WEB_453502_OGIENKO.UI.Areas.Admin.Pages.GummiCandyPages
{
    public class DetailsModel : PageModel
    {
        private readonly IGummiCandyService _candyService;
        private readonly IGummiCategoryService _categoryService;

        public DetailsModel(IGummiCandyService candyService, IGummiCategoryService categoryService)
        {
            _candyService = candyService;
            _categoryService = categoryService;
        }

        public GummiCandy GummiCandy { get; set; } = default!;
        public string CategoryName { get; set; } = "Не указана";

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id is null)
            {
                return NotFound();
            }

            var response = await _candyService.GetProductByIdAsync(id.Value);

            if (!response.Successfull || response.Data is null)
            {
                return NotFound();
            }

            GummiCandy = response.Data;

            var categories = await _categoryService.GetCategoryListAsync();
            if (categories.Successfull && categories.Data is not null)
            {
                CategoryName = categories.Data
                    .FirstOrDefault(c => c.Id == GummiCandy.CategoryId)?.Name ?? "Не указана";
            }

            return Page();
        }
    }
}