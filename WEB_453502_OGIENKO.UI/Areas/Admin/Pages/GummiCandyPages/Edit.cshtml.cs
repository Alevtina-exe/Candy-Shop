using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace WEB_453502_OGIENKO.UI.Areas.Admin.Pages.GummiCandyPages
{
    public class EditModel : PageModel
    {
        private readonly IGummiCandyService _candyService;
        private readonly IGummiCategoryService _categoryService;

        public EditModel(IGummiCandyService candyService, IGummiCategoryService categoryService)
        {
            _candyService = candyService;
            _categoryService = categoryService;
        }

        [BindProperty]
        public GummiCandy GummiCandy { get; set; } = default!;

        [BindProperty]
        public IFormFile? Image { get; set; }

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null) return NotFound();

            var response = await _candyService.GetProductByIdAsync(id.Value);
            if (!response.Successfull || response.Data == null) return NotFound();

            GummiCandy = response.Data;

            var categories = await _categoryService.GetCategoryListAsync();
            ViewData["CategoryId"] = new SelectList(categories.Data, "Id", "Name");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            await _candyService.UpdateProductAsync(GummiCandy.Id, GummiCandy, Image);
            return RedirectToPage("./Index");
        }
    }
}