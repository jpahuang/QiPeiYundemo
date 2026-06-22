using Microsoft.AspNetCore.Mvc;
using PartsMgmt.Services;

namespace PartsMgmt.Controllers;

/// <summary>
/// AI 智能中心 — 销量预测 / 采购建议 / 描述生成 / 交叉销售
/// </summary>
public class AIController : Controller
{
    private readonly AIService _ai;
    private readonly IPartService _partService;
    private readonly ICustomerService _customerService;

    public AIController(AIService ai, IPartService partService, ICustomerService customerService)
    {
        _ai = ai;
        _partService = partService;
        _customerService = customerService;
    }

    /// <summary>
    /// AI 智能中心首页(展示 4 个功能入口)
    /// </summary>
    public IActionResult Index() => View();

    /// <summary>
    /// AI 销量预测(独立页面)
    /// </summary>
    public async Task<IActionResult> SalesForecast(int days = 7)
    {
        var result = await _ai.ForecastSalesAsync(days);
        return View(result);
    }

    /// <summary>
    /// AI 智能采购建议(独立页面)
    /// </summary>
    public async Task<IActionResult> PurchaseSuggestion(int days = 7)
    {
        var result = await _ai.SuggestPurchaseAsync(days);
        return View(result);
    }

    /// <summary>
    /// AJAX: AI 生成配件描述(配件详情页调用)
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> GenerateDescription(int partId)
    {
        var part = await _partService.GetByIdAsync(partId);
        if (part == null) return Json(new { ok = false, msg = "配件不存在" });
        var result = _ai.GeneratePartDescription(new PartsMgmt.Models.Part
        {
            Name = part.Name,
            PartNumber = part.PartNumber,
            VehicleModel = part.VehicleModel,
            Category = part.Category,
            UnitPrice = part.UnitPrice,
            StockQty = part.StockQty,
            Remark = part.Remark
        });
        return Json(new { ok = true, markdown = result.Markdown, wordCount = result.WordCount });
    }

    /// <summary>
    /// AJAX: AI 客户交叉销售推荐
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> CustomerRecommend(int customerId, int topN = 5)
    {
        var result = await _ai.RecommendPartsForCustomerAsync(customerId, topN);
        return Json(result);
    }

    /// <summary>
    /// AI 智能定价建议(配件 Edit 页调用)
    /// </summary>
    public async Task<IActionResult> Pricing(int partId)
    {
        var result = await _ai.SuggestPricingAsync(partId);
        if (result.PartId == 0) return NotFound();
        return View(result);
    }

    /// <summary>
    /// AJAX: AI 智能定价(配件详情页按钮)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetPricing(int partId)
    {
        var result = await _ai.SuggestPricingAsync(partId);
        return Json(result);
    }

    /// <summary>
    /// AI 异常检测(独立页面)
    /// </summary>
    public async Task<IActionResult> Anomalies()
    {
        var result = await _ai.DetectAnomaliesAsync();
        return View(result);
    }

    /// <summary>
    /// AI 客户流失预警(独立页面)
    /// </summary>
    public async Task<IActionResult> Churn()
    {
        var result = await _ai.PredictCustomerChurnAsync();
        return View(result);
    }

    /// <summary>
    /// AI 销售预测分解(三维)
    /// </summary>
    public async Task<IActionResult> ForecastDecompose(int days = 7)
    {
        var result = await _ai.DecomposeForecastAsync(days);
        return View(result);
    }
}