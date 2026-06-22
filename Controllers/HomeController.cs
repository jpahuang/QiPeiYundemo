using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PartsMgmt.DTOs;
using PartsMgmt.Models;
using PartsMgmt.Services;

namespace PartsMgmt.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IPartService _partService;
    private readonly FinanceReportService _finance;
    private readonly AIService _ai;

    public HomeController(ILogger<HomeController> logger, IPartService partService, FinanceReportService finance, AIService ai)
    {
        _logger = logger;
        _partService = partService;
        _finance = finance;
        _ai = ai;
    }

    public async Task<IActionResult> Index()
    {
        var kpi = await _finance.GetKpiAsync();
        var categories = await _finance.GetInventoryByCategoryAsync();
        var trend = await _finance.GetSalesTrendAsync();
        var activities = await _finance.GetRecentActivitiesAsync();
        var lowStock = await _partService.GetLowStockAsync(50);

        ViewBag.Kpi = kpi;
        ViewBag.Categories = categories;
        ViewBag.Trend = trend;
        ViewBag.Activities = activities;
        ViewBag.LowStock = lowStock.Take(5).ToList();

        // ⭐ AI 异常检测 widget — Dashboard 顶部 alert
        try
        {
            var anomalies = await _ai.DetectAnomaliesAsync();
            ViewBag.Anomalies = anomalies;
        }
        catch { ViewBag.Anomalies = null; }

        return View();
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}