using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using PartsMgmt.Data;
using PartsMgmt.Models;
using PartsMgmt.Services;

namespace PartsMgmt.Middleware;

/// <summary>
/// 操作审计 middleware — 记录所有 POST/PUT/DELETE 请求到 AuditLog 表
/// </summary>
public class AuditLogMiddleware
{
    private readonly RequestDelegate _next;

    public AuditLogMiddleware(RequestDelegate next) { _next = next; }

    public async Task InvokeAsync(HttpContext context, AuditLogService auditService, UserManager<IdentityUser> userManager)
    {
        // 只记录修改操作(POST/PUT/DELETE/PATCH)+ 不记录静态资源
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? "";
        if (!ShouldLog(method, path))
        {
            await _next(context);
            return;
        }

        var sw = Stopwatch.StartNew();
        await _next(context);
        sw.Stop();

        // 异步记录(不影响响应)
        try
        {
            string? userId = null, userName = null;
            if (context.User?.Identity?.IsAuthenticated == true)
            {
                userName = context.User.Identity.Name;
                var user = await userManager.GetUserAsync(context.User);
                userId = user?.Id;
            }

            var controller = context.GetRouteValue("controller")?.ToString();
            var action = context.GetRouteValue("action")?.ToString();

            // Fire-and-forget(用 Task.Run 避免阻塞)
            _ = Task.Run(async () =>
            {
                try
                {
                    await auditService.LogAsync(
                        method: method,
                        path: path,
                        controller: controller,
                        action: action,
                        ip: context.Connection.RemoteIpAddress?.ToString(),
                        userAgent: context.Request.Headers.UserAgent.ToString(),
                        statusCode: context.Response.StatusCode,
                        durationMs: (int)sw.ElapsedMilliseconds,
                        userId: userId,
                        userName: userName
                    );
                }
                catch
                {
                    // 静默失败(不影响主流程)
                }
            });
        }
        catch
        {
            // 静默失败
        }
    }

    private static bool ShouldLog(string method, string path)
    {
        if (method == "GET" || method == "HEAD" || method == "OPTIONS") return false;
        if (path.StartsWith("/lib/") || path.StartsWith("/css/") || path.StartsWith("/js/")) return false;
        if (path.StartsWith("/uploads/")) return false;
        return true;
    }
}