using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WEB_453502_OGIENKO.UI.Models;

namespace WEB_453502_OGIENKO.UI.Controllers;

[Authorize]
public class OrderController(ICartService cartService) : Controller
{
    public async Task<IActionResult> Index() => View(await cartService.GetOrdersAsync());

    public IActionResult Checkout() => View(new CheckoutViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var orderId = await cartService.CheckoutAsync(model.DeliveryAddress, model.ContactPhone);
        if (orderId is null)
        {
            ModelState.AddModelError(string.Empty, "Не удалось оформить заказ. Проверьте корзину и попробуйте ещё раз.");
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id = orderId.Value });
    }

    public async Task<IActionResult> Details(long id)
    {
        var order = await cartService.GetOrderAsync(id);
        return order is null ? NotFound() : View(order);
    }
}
