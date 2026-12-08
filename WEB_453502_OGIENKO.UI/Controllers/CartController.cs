using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_453502_OGIENKO.UI.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class CartController : Controller
    {
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }
        public async Task<IActionResult> Index()
        {
            return View(await _cartService.GetMineAsync());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("[controller]/add/{id:int}")]
        public async Task<ActionResult> Add(int id, string? returnUrl)
        {
            returnUrl ??= Url.Action("Index", "GummiCandy") ?? "/";
            await _cartService.AddAsync(id);

            return Redirect(returnUrl);
        }
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("[controller]/remove/{id:int}")]
        public async Task<ActionResult> Remove(int id)
        {
            await _cartService.RemoveAsync(id);
            return RedirectToAction("Index");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetQuantity(int productId, int quantity)
        {
            await _cartService.SetQuantityAsync(productId, quantity);
            return RedirectToAction("Index");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("[controller]/clear-all")]
        public async Task<IActionResult> Clear()
        {
            await _cartService.ClearAsync();
            return RedirectToAction("Index");
        }
    }
}
