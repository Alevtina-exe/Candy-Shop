using Microsoft.AspNetCore.Mvc;
using WEB_453502_OGIENKO.UI.Extensions;

namespace WEB_453502_OGIENKO.UI.ViewComponents
{
    public class CartViewComponent(ICartService cartService) : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {
            return View(await cartService.GetMineAsync());
        }
    }
}
