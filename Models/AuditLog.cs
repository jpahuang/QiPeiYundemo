namespace PartsMgmt.Models;

/// <summary>
/// 操作审计日志(SaaS 标配 — 谁在什么时候做了什么)
/// </summary>
public class AuditLog
{
    public int Id { get; set; }
    public string? UserId { get; set; }       // Identity UserId
    public string? UserName { get; set; }     // 登录用户名
    public string Method { get; set; } = "";  // GET / POST / PUT / DELETE
    public string Path { get; set; } = "";    // /Parts/Create
    public string? Controller { get; set; }
    public string? Action { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public int StatusCode { get; set; }
    public int? DurationMs { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}