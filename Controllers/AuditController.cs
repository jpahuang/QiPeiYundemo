using Microsoft.AspNetCore.Mvc;
using PartsMgmt.Models;
using PartsMgmt.Services;

namespace PartsMgmt.Controllers;

/// <summary>
/// 审计日志查看 Controller
/// </summary>
public class AuditController : Controller
{
    private readonly AuditLogService _audit;

    public AuditController(AuditLogService audit) { _audit = audit; }

    public async Task<IActionResult> Index(int count = 100)
    {
        var logs = await _audit.GetRecentAsync(count);
        var total = await _audit.GetTotalCountAsync();
        ViewBag.TotalCount = total;
        return View(logs);
    }
}