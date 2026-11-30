using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WEB_453502_OGIENKO.UI.Models;

namespace WEB_453502_OGIENKO.UI.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            ViewData["LabTitle"] = "Лабораторная работа 5";
            var items = Enumerable.Range(1, 5)
                .Select(i => new ListDemo
                {
                    Id = i,
                    Name = $"Значение {i}"
                })
                .ToList();
            ViewBag.SelectList = new SelectList(items, "Id", "Name");
            return View();
        }
    }
}
