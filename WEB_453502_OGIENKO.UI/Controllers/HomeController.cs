using Microsoft.AspNetCore.Mvc;

namespace WEB_453502_OGIENKO.UI.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() => RedirectToAction("Index", "GummiCandy");
    }
}
