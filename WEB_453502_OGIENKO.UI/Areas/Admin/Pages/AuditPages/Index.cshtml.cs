using Microsoft.AspNetCore.Mvc.RazorPages;
using WEB_453502_OGIENKO.UI.Services.AuditLogService;

namespace WEB_453502_OGIENKO.UI.Areas.Admin.Pages.AuditPages;

public class IndexModel(IAuditLogService auditLogService) : PageModel
{
    public IList<AuditLogSummary> Entries { get; private set; } = new List<AuditLogSummary>();

    public async Task OnGetAsync(int pageNo = 1)
    {
        Entries = await auditLogService.GetRecentAsync(Math.Max(1, pageNo));
    }
}
