using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PartsMgmt.Data;
using PartsMgmt.Models;

namespace PartsMgmt.Controllers;

/// <summary>
/// CSV 批量导入 — 通用数据迁移入口
/// 支持:配件 / 客户 / 供应商 3 类主数据
/// 流程:下载模板 → 填数据 → 上传 → 预览 → 确认导入
/// </summary>
public class ImportController : Controller
{
    private readonly PartsContext _context;

    public ImportController(PartsContext context) { _context = context; }

    // ============================================================
    //  主页 — 3 个 tab(配件 / 客户 / 供应商)
    // ============================================================
    public IActionResult Index(string tab = "parts")
    {
        ViewBag.ActiveTab = tab;
        return View();
    }

    // ============================================================
    //  CSV 模板下载(UTF-8 BOM,Excel 直接打开不乱码)
    // ============================================================
    [HttpGet]
    public IActionResult TemplateParts()
    {
        var csv = "件号,配件名,适配车型,分类,库存数量,单价,备注\n" +
                  "BP-DEMO-001,示例前刹车片,丰田凯美瑞 2018-2022,刹车系统,50,285.00,BOSCH 陶瓷\n" +
                  "OF-DEMO-001,示例机油滤清器,本田雅阁 2.0L,滤清器,200,38.00,MAHLE\n";
        return CsvFile(csv, "parts_template.csv");
    }

    [HttpGet]
    public IActionResult TemplateCustomers()
    {
        var csv = "客户名,联系人,电话,地址,等级,折扣率\n" +
                  "示例汽配店,张老板,0592-12345678,厦门市思明区,VIP,0.10\n" +
                  "示例修理厂,陈师傅,0592-87654321,厦门市湖里区,Gold,0.05\n" +
                  "示例散户,小林,0596-12345678,漳州市,Regular,0\n";
        return CsvFile(csv, "customers_template.csv");
    }

    [HttpGet]
    public IActionResult TemplateSuppliers()
    {
        var csv = "供应商名,联系人,电话,地址\n" +
                  "示例代理商上海,张经理,021-12345678,上海市浦东新区\n" +
                  "示例代理商广州,李总,020-87654321,广州市天河区\n";
        return CsvFile(csv, "suppliers_template.csv");
    }

    // ============================================================
    //  配件 CSV 导入
    // ============================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(20 * 1024 * 1024)]  // 20MB
    public async Task<IActionResult> ImportParts(IFormFile? file, bool dryRun = true)
    {
        if (file == null || file.Length == 0)
            return Json(new ImportResult { Success = false, ErrorMessage = "请选择 CSV 文件" });

        var result = new ImportResult { EntityName = "配件", DryRun = dryRun };

        try
        {
            var cfg = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null, MissingFieldFound = null,
                BadDataFound = null,  // 容错:不抛异常,继续读
                TrimOptions = TrimOptions.Trim
            };

            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
            using var csv = new CsvReader(reader, cfg);

            await csv.ReadAsync();
            csv.ReadHeader();

            int lineNo = 1;  // header = line 1
            while (await csv.ReadAsync())
            {
                lineNo++;
                var row = new PartRow();
                try
                {
                    row.PartNumber = csv.GetField("件号")?.Trim();
                    row.Name = csv.GetField("配件名")?.Trim();
                    row.VehicleModel = csv.GetField("适配车型")?.Trim() ?? "";
                    row.Category = csv.GetField("分类")?.Trim();
                    row.StockQty = int.TryParse(csv.GetField("库存数量"), out var q) ? q : 0;
                    row.UnitPrice = decimal.TryParse(csv.GetField("单价"), NumberStyles.Any, CultureInfo.InvariantCulture, out var p) ? p : 0;
                    row.Remark = csv.GetField("备注")?.Trim();

                    // 校验
                    var errors = new List<string>();
                    if (string.IsNullOrWhiteSpace(row.PartNumber)) errors.Add("件号为空");
                    if (string.IsNullOrWhiteSpace(row.Name)) errors.Add("配件名为空");
                    if (row.StockQty < 0) errors.Add("库存数量不能为负");
                    if (row.UnitPrice < 0) errors.Add("单价不能为负");
                    if (errors.Count > 0)
                    {
                        result.AddError(lineNo, string.Join("; ", errors), row.PartNumber ?? "(无件号)");
                        continue;
                    }

                    // 检查件号重复
                    var exists = await _context.Parts.AnyAsync(p => p.PartNumber == row.PartNumber);
                    if (exists)
                    {
                        result.AddError(lineNo, $"件号 {row.PartNumber} 已存在,跳过", row.PartNumber);
                        continue;
                    }

                    if (!dryRun)
                    {
                        _context.Parts.Add(new Part
                        {
                            PartNumber = row.PartNumber!,
                            Name = row.Name!,
                            VehicleModel = row.VehicleModel,
                            Category = row.Category,
                            StockQty = row.StockQty,
                            UnitPrice = row.UnitPrice,
                            Remark = row.Remark,
                            CreatedAt = DateTime.Now
                        });
                    }
                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.AddError(lineNo, "解析失败: " + ex.Message, "");
                }
            }

            if (!dryRun)
                await _context.SaveChangesAsync();

            result.TotalRows = lineNo - 1;
            return Json(result);
        }
        catch (Exception ex)
        {
            return Json(new ImportResult { Success = false, ErrorMessage = "CSV 解析失败: " + ex.Message });
        }
    }

    // ============================================================
    //  客户 CSV 导入
    // ============================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> ImportCustomers(IFormFile? file, bool dryRun = true)
    {
        if (file == null || file.Length == 0)
            return Json(new ImportResult { Success = false, ErrorMessage = "请选择 CSV 文件" });

        var result = new ImportResult { EntityName = "客户", DryRun = dryRun };

        try
        {
            var cfg = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null, MissingFieldFound = null,
                BadDataFound = null,
                TrimOptions = TrimOptions.Trim
            };
            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
            using var csv = new CsvReader(reader, cfg);

            await csv.ReadAsync();
            csv.ReadHeader();

            int lineNo = 1;
            while (await csv.ReadAsync())
            {
                lineNo++;
                try
                {
                    var name = csv.GetField("客户名")?.Trim();
                    var contact = csv.GetField("联系人")?.Trim() ?? "";
                    var phone = csv.GetField("电话")?.Trim() ?? "";
                    var address = csv.GetField("地址")?.Trim() ?? "";
                    var level = (csv.GetField("等级")?.Trim() ?? "Regular");
                    var discountStr = csv.GetField("折扣率")?.Trim() ?? "0";

                    var errors = new List<string>();
                    if (string.IsNullOrWhiteSpace(name)) errors.Add("客户名为空");
                    if (level != "VIP" && level != "Gold" && level != "Regular") errors.Add($"等级必须为 VIP/Gold/Regular(当前:{level})");
                    if (!decimal.TryParse(discountStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var discount)) errors.Add($"折扣率格式错误:{discountStr}");
                    else if (discount < 0 || discount > 1) errors.Add($"折扣率必须在 0-1 之间(当前:{discount})");
                    if (errors.Count > 0)
                    {
                        result.AddError(lineNo, string.Join("; ", errors), name ?? "(无客户名)");
                        continue;
                    }

                    var exists = await _context.Customers.AnyAsync(c => c.Name == name);
                    if (exists)
                    {
                        result.AddError(lineNo, $"客户名 {name} 已存在,跳过", name);
                        continue;
                    }

                    if (!dryRun)
                    {
                        _context.Customers.Add(new Customer
                        {
                            Name = name!,
                            ContactPerson = contact,
                            Phone = phone,
                            Address = address,
                            Level = level,
                            DiscountRate = discount,
                            CreatedAt = DateTime.Now
                        });
                    }
                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.AddError(lineNo, "解析失败: " + ex.Message, "");
                }
            }

            if (!dryRun)
                await _context.SaveChangesAsync();

            result.TotalRows = lineNo - 1;
            return Json(result);
        }
        catch (Exception ex)
        {
            return Json(new ImportResult { Success = false, ErrorMessage = "CSV 解析失败: " + ex.Message });
        }
    }

    // ============================================================
    //  供应商 CSV 导入
    // ============================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> ImportSuppliers(IFormFile? file, bool dryRun = true)
    {
        if (file == null || file.Length == 0)
            return Json(new ImportResult { Success = false, ErrorMessage = "请选择 CSV 文件" });

        var result = new ImportResult { EntityName = "供应商", DryRun = dryRun };

        try
        {
            var cfg = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null, MissingFieldFound = null,
                BadDataFound = null,
                TrimOptions = TrimOptions.Trim
            };
            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
            using var csv = new CsvReader(reader, cfg);

            await csv.ReadAsync();
            csv.ReadHeader();

            int lineNo = 1;
            while (await csv.ReadAsync())
            {
                lineNo++;
                try
                {
                    var name = csv.GetField("供应商名")?.Trim();
                    var contact = csv.GetField("联系人")?.Trim() ?? "";
                    var phone = csv.GetField("电话")?.Trim() ?? "";
                    var address = csv.GetField("地址")?.Trim() ?? "";

                    if (string.IsNullOrWhiteSpace(name))
                    {
                        result.AddError(lineNo, "供应商名为空", "(无供应商名)");
                        continue;
                    }

                    var exists = await _context.Suppliers.AnyAsync(s => s.Name == name);
                    if (exists)
                    {
                        result.AddError(lineNo, $"供应商名 {name} 已存在,跳过", name);
                        continue;
                    }

                    if (!dryRun)
                    {
                        _context.Suppliers.Add(new Supplier
                        {
                            Name = name!,
                            ContactPerson = contact,
                            Phone = phone,
                            Address = address,
                            CreatedAt = DateTime.Now
                        });
                    }
                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.AddError(lineNo, "解析失败: " + ex.Message, "");
                }
            }

            if (!dryRun)
                await _context.SaveChangesAsync();

            result.TotalRows = lineNo - 1;
            return Json(result);
        }
        catch (Exception ex)
        {
            return Json(new ImportResult { Success = false, ErrorMessage = "CSV 解析失败: " + ex.Message });
        }
    }

    // ============================================================
    //  Helper
    // ============================================================
    private FileContentResult CsvFile(string content, string fileName)
    {
        // 加 UTF-8 BOM,Excel 打开中文不乱码
        var bom = new byte[] { 0xEF, 0xBB, 0xBF };
        var body = System.Text.Encoding.UTF8.GetBytes(content);
        var combined = new byte[bom.Length + body.Length];
        Buffer.BlockCopy(bom, 0, combined, 0, bom.Length);
        Buffer.BlockCopy(body, 0, combined, bom.Length, body.Length);
        return File(combined, "text/csv; charset=utf-8", fileName);
    }

    // 内部 row DTO
    private class PartRow
    {
        public string? PartNumber, Name, VehicleModel, Category, Remark;
        public int StockQty; public decimal UnitPrice;
    }
}

/// <summary>
/// 导入结果 DTO
/// </summary>
public class ImportResult
{
    public bool Success { get; set; } = true;
    public string EntityName { get; set; } = "";
    public bool DryRun { get; set; } = true;
    public int TotalRows { get; set; }
    public int SuccessCount { get; set; }
    public int ErrorCount => Errors.Count;
    public string? ErrorMessage { get; set; }
    public List<ImportError> Errors { get; set; } = new();

    public void AddError(int line, string msg, string key)
    {
        Errors.Add(new ImportError { Line = line, Message = msg, Key = key });
    }
}

public class ImportError
{
    public int Line { get; set; }
    public string Message { get; set; } = "";
    public string Key { get; set; } = "";
}