using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WEB_453502_OGIENKO.UI.Areas.Admin.Pages.OrderPages;

public class IndexModel(ICartService cartService) : PageModel
{
    public IList<OrderSummary> Orders { get; private set; } = new List<OrderSummary>();

    [TempData]
    public string? Message { get; set; }

    public async Task OnGetAsync() => Orders = await cartService.GetAllOrdersAsync();

    public async Task<IActionResult> OnPostStatusAsync(long id, string status, string? comment)
    {
        var changed = await cartService.ChangeOrderStatusAsync(id, status, comment);
        Message = changed ? $"Статус заказа #{id} обновлён." : "Не удалось изменить статус. Проверьте допустимость перехода.";
        return RedirectToPage();
    }
}
