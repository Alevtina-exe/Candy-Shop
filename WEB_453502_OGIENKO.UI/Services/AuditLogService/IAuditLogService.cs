namespace WEB_453502_OGIENKO.UI.Services.AuditLogService;

public interface IAuditLogService
{
    Task<List<AuditLogSummary>> GetRecentAsync(int pageNo = 1, int pageSize = 50);
}
