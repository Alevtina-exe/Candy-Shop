using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WEB_453502_OGIENKO.UI.Areas.Admin.Pages.GummiCandyPages
{
    public class DetailsModel : PageModel
    {
        private readonly IGummiCandyService _candyService;

        public DetailsModel(IGummiCandyService candyService)
        {
            _candyService = candyService;
        }

        public GummiCandy GummiCandy { get; set; } = default!;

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
            return Page();
        }
    }
}