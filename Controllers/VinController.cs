using Microsoft.AspNetCore.Mvc;
using PartsMgmt.Services;

namespace PartsMgmt.Controllers;

/// <summary>
/// VIN 找配件 Controller
/// /Vin         GET  - 输入页(17 位 VIN 码)
/// /Vin/Find    POST - 查询适配配件
/// </summary>
public class VinController : Controller
{
    private readonly IVinService _vinService;

    public VinController(IVinService vinService)
    {
        _vinService = vinService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Find(string vin)
    {
        if (string.IsNullOrWhiteSpace(vin))
        {
            ModelState.AddModelError("", "请输入 VIN 码");
            return View("Index");
        }

        var result = await _vinService.QueryByVinAsync(vin);
        return View("Result", result);
    }
}
