using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WEB_453502_OGIENKO.UI.Areas.Admin.Pages.GummiCandyPages
{
    public class DeleteModel : PageModel
    {
        private readonly IGummiCandyService _candyService;

        public DeleteModel(IGummiCandyService candyService)
        {
            _candyService = candyService;
        }

        [BindProperty]
        public GummiCandy GummiCandy { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(int id)
        {

            var response = await _candyService.GetProductByIdAsync(id);
            if (!response.Successfull || response.Data == null) return NotFound();

            GummiCandy = response.Data;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {

            await _candyService.DeleteProductAsync(id);
            return RedirectToPage("./Index");
        }
    }
}