using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PartsMgmt.Data;
using PartsMgmt.Repositories;
using PartsMgmt.Services;

// ⭐ 显式设 ContentRoot 和 WebRoot(避免 cwd 错误 — PowerShell/bash 工具的 cwd 不可信)
// dll 在 bin/Debug/net10.0/PartsMgmt.dll → 父目录 3 层就是项目根
var dllDir = AppContext.BaseDirectory;
var projectRoot = Path.GetFullPath(Path.Combine(dllDir, "..", "..", ".."));
var webRoot = Path.Combine(projectRoot, "wwwroot");
Console.WriteLine($"[BOOT] DLL dir: {dllDir}");
Console.WriteLine($"[BOOT] ProjectRoot: {projectRoot}");
Console.WriteLine($"[BOOT] WebRoot: {webRoot}");
Console.WriteLine($"[BOOT] CWD: {Environment.CurrentDirectory}");

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = projectRoot,
    WebRootPath = webRoot
});

builder.Services.AddControllersWithViews();

// ⭐ SQLite 持久化 — 数据落到 D 盘 .db 文件,重启服务不丢
// 生产换 SQL Server:options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
var dbPath = Path.Combine(projectRoot, "data", "parts.db");
Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
var connStr = $"Data Source={dbPath}";
builder.Services.AddDbContext<PartsContext>(options =>
    options.UseSqlite(connStr));

// ⭐ Identity 用户/角色认证(SaaS 标配)
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;       // 简化密码规则(演示项目)
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<PartsContext>()
.AddDefaultTokenProviders();

// 分层架构 — DI 注册
builder.Services.AddScoped<IPartRepository, PartRepository>();
builder.Services.AddScoped<IPartService, PartService>();
builder.Services.AddScoped<IVinService, VinService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
builder.Services.AddScoped<ISalesOrderService, SalesOrderService>();
builder.Services.AddScoped<IQuotationService, QuotationService>();
builder.Services.AddScoped<ExcelExportService>();
builder.Services.AddScoped<PdfExportService>();
builder.Services.AddScoped<FinanceReportService>();
builder.Services.AddScoped<AuditLogService>();
builder.Services.AddScoped<AIService>();

var app = builder.Build();

// ⭐ Identity 中间件(必须在 UseRouting 之后,UseAuthorization 之前)
app.UseAuthentication();
app.UseAuthorization();

// ⭐ 审计日志 middleware(在 UseRouting 之后,所有 Controller 之前)
app.UseMiddleware<PartsMgmt.Middleware.AuditLogMiddleware>();

// 启动时:自动建表 + seed(顺序:Part → Supplier/Customer → Vin → Purchase/Sales → Identity)
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var db = sp.GetRequiredService<PartsContext>();
    // ⭐ SQLite 自动建表(空 db 时建全表结构,已有表则跳过)
    await db.Database.EnsureCreatedAsync();
    await sp.GetRequiredService<IPartService>().EnsureSeedDataAsync();
    await sp.GetRequiredService<ISupplierService>().EnsureSeedDataAsync();
    await sp.GetRequiredService<ICustomerService>().EnsureSeedDataAsync();
    await sp.GetRequiredService<IVinService>().EnsureSeedDataAsync();
    await sp.GetRequiredService<IPurchaseOrderService>().EnsureSeedDataAsync();
    await sp.GetRequiredService<ISalesOrderService>().EnsureSeedDataAsync();

    // ⭐ Identity seed: 默认角色 + admin 账户
    var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = sp.GetRequiredService<UserManager<IdentityUser>>();

    string[] roles = { "Admin", "Manager", "Staff" };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    var adminEmail = "admin@partsmgmt.local";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        adminUser = new IdentityUser { UserName = "admin", Email = adminEmail, EmailConfirmed = true };
        var result = await userManager.CreateAsync(adminUser, "admin123");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
    }

    var managerEmail = "manager@partsmgmt.local";
    var managerUser = await userManager.FindByEmailAsync(managerEmail);
    if (managerUser == null)
    {
        managerUser = new IdentityUser { UserName = "manager", Email = managerEmail, EmailConfirmed = true };
        var result = await userManager.CreateAsync(managerUser, "manager123");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(managerUser, "Manager");
        }
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();