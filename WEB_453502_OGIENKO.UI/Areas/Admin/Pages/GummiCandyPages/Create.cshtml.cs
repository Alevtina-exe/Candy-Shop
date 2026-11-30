using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace WEB_453502_OGIENKO.UI.Areas.Admin.Pages.GummiCandyPages
{
    public class CreateModel : PageModel
    {
        private readonly IGummiCandyService _candyService;
        private readonly IGummiCategoryService _categoryService;

        public CreateModel(IGummiCandyService candyService, IGummiCategoryService categoryService)
        {
            _candyService = candyService;
            _categoryService = categoryService;
        }

        [BindProperty]
        public GummiCandy GummiCandy { get; set; } = default!;

        [BindProperty]
        public IFormFile? Image { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var categories = await _categoryService.GetCategoryListAsync();
            if (categories.Successfull && categories.Data != null)
            {
                ViewData["CategoryId"] = new SelectList(categories.Data, "Id", "Name");
            }
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                var categories = await _categoryService.GetCategoryListAsync();
                ViewData["CategoryId"] = new SelectList(categories.Data, "Id", "Name");
                return Page();
            }

            var response = await _candyService.CreateProductAsync(GummiCandy, Image);
            if (!response.Successfull)
            {
                ModelState.AddModelError(string.Empty, response.ErrorMessage ?? "Ошибка сохранения");
                return Page();
            }

            return RedirectToPage("./Index");
        }
    }
}