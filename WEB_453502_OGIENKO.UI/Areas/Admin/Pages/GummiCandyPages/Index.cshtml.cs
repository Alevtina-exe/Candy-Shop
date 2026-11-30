using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WEB_453502_OGIENKO.UI.Areas.Admin.Pages.GummiCandyPages
{
    public class IndexModel : PageModel
    {
        private const int PageSize = 10;

        private readonly IGummiCandyService _candyService;

        public IndexModel(IGummiCandyService candyService)
        {
            _candyService = candyService;
        }

        public IList<GummiCandy> GummiCandy { get; set; } = new List<GummiCandy>();

        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public string? CurrentCategory { get; set; }

        public async Task OnGetAsync(int pageNo = 1, string? category = null)
        {
            if (pageNo < 1) pageNo = 1;

            CurrentCategory = category;

            var response = await _candyService.GetProductListAsync(category, pageNo, PageSize);

            if (response.Successfull && response.Data != null)
            {
                GummiCandy = response.Data.Items;
                CurrentPage = response.Data.CurrentPage;
                TotalPages = response.Data.TotalPages;
            }
            else
            {
                CurrentPage = 1;
                TotalPages = 1;
            }
        }
    }
}