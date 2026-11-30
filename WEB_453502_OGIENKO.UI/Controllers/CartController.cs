using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Build.Framework;
using WEB_453502_OGIENKO.UI.Extensions;

namespace WEB_453502_OGIENKO.UI.Controllers
{
    public class CartController : Controller
    {
        private readonly IGummiCandyService _candyService;
        private readonly Cart _cart;

        public CartController(
            IGummiCandyService candyService, Cart cart)
        {
            _candyService = candyService;
            _cart = cart;
        }
        public IActionResult Index()
        {
            return View(_cart);
        }

        [Authorize]
        [HttpPost]
        [Route("[controller]/add/{id:int}")]
        public async Task<ActionResult> Add(int id, string returnUrl)
        {
            returnUrl ??= Url.Action("Index", "GummiCandy") ?? "/";
            var data = await _candyService.GetProductByIdAsync(id);
            if (data.Successfull && data.Data != null)
            {
                _cart.AddToCart(data.Data);
            }

            return Redirect(returnUrl);
        }
        [Authorize]
        [HttpPost]
        [Route("[controller]/remove/{id:int}")]
        public async Task<ActionResult> Remove(int id)
        {
            _cart.RemoveItems(id);
            return RedirectToAction("Index");
        }
        [Authorize]
        [HttpPost]
        [Route("[controller]/clear-all")]
        public IActionResult Clear()
        {
            _cart.ClearAll();
            return RedirectToAction("Index");
        }
    }
}
