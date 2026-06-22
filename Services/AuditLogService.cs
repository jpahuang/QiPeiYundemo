using Microsoft.AspNetCore.Identity;
using PartsMgmt.Data;
using PartsMgmt.Models;

namespace PartsMgmt.Services;

/// <summary>
/// 审计日志服务
/// </summary>
public class AuditLogService
{
    private readonly PartsContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AuditLogService(PartsContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task LogAsync(string method, string path, string? controller, string? action, string? ip, string? userAgent, int statusCode, int durationMs, string? userId, string? userName)
    {
        var log = new AuditLog
        {
            Method = method,
            Path = path,
            Controller = controller,
            Action = action,
            IpAddress = ip,
            UserAgent = userAgent,
            StatusCode = statusCode,
            DurationMs = durationMs,
            UserId = userId,
            UserName = userName,
            Timestamp = DateTime.Now
        };
        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task<List<AuditLog>> GetRecentAsync(int count = 100)
    {
        return await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(_context.AuditLogs.OrderByDescending(l => l.Timestamp).Take(count));
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .CountAsync(_context.AuditLogs);
    }
}