using Microsoft.AspNetCore.Mvc;
using WEB_453502_OGIENKO.UI.Extensions;

namespace WEB_453502_OGIENKO.UI.ViewComponents
{
    public class CartViewComponent(Cart cart) : ViewComponent
    {
        private readonly Cart _cart = cart;
        public IViewComponentResult Invoke()
        {
            return View(_cart);
        }
    }
}
