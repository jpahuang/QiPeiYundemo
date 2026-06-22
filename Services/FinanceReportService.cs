using Microsoft.EntityFrameworkCore;
using PartsMgmt.Data;
using PartsMgmt.DTOs;
using PartsMgmt.Models;

namespace PartsMgmt.Services;

/// <summary>
/// 财务 / 业务 Dashboard 数据服务(SaaS 必备 — 老板视角)
/// </summary>
public class FinanceReportService
{
    private readonly PartsContext _context;

    public FinanceReportService(PartsContext context) { _context = context; }

    /// <summary>
    /// Dashboard 核心 KPI
    /// </summary>
    public async Task<DashboardKpi> GetKpiAsync()
    {
        var parts = await _context.Parts.ToListAsync();
        var purchaseOrders = await _context.PurchaseOrders.Include(o => o.Items).ToListAsync();
        var salesOrders = await _context.SalesOrders.Include(o => o.Items).ToListAsync();
        var customers = await _context.Customers.CountAsync();
        var suppliers = await _context.Suppliers.CountAsync();
        var vinRules = await _context.VinAdapters.CountAsync();

        // 累计采购成本(已入库)
        decimal purchaseTotal = purchaseOrders
            .Where(o => o.Status == PurchaseOrderStatus.Received)
            .Sum(o => o.TotalAmount);

        // 累计销售额(已出库,不含已退货)
        decimal salesTotal = salesOrders
            .Where(o => o.Status == SalesOrderStatus.Shipped)
            .Sum(o => o.TotalAmount);

        // 销售成本(按出库订单的配件 × CostPrice)
        // 简化为:出库数量 × 配件成本价(从 Parts 表查)
        decimal costOfSales = 0;
        foreach (var so in salesOrders.Where(o => o.Status == SalesOrderStatus.Shipped))
        {
            foreach (var item in so.Items)
            {
                var part = parts.FirstOrDefault(p => p.Id == item.PartId);
                if (part != null)
                {
                    // 用 UnitPrice 的 60% 作为成本估算(没有 CostPrice 字段)
                    costOfSales += item.Quantity * part.UnitPrice * 0.6m;
                }
            }
        }

        var lowStockCount = parts.Count(p => p.StockQty < 50);

        return new DashboardKpi
        {
            InventoryValue = parts.Sum(p => p.StockQty * p.UnitPrice),
            PartCount = parts.Count,
            LowStockCount = lowStockCount,
            TotalStockQty = parts.Sum(p => p.StockQty),
            PurchaseTotal = purchaseTotal,
            SalesTotal = salesTotal,
            CostOfSales = costOfSales,
            GrossProfit = salesTotal - costOfSales,
            PurchaseOrderCount = purchaseOrders.Count,
            SalesOrderCount = salesOrders.Count,
            CustomerCount = customers,
            SupplierCount = suppliers,
            VinRuleCount = vinRules
        };
    }

    /// <summary>
    /// 库存分类分布(饼图数据)
    /// </summary>
    public async Task<List<CategoryStock>> GetInventoryByCategoryAsync()
    {
        var parts = await _context.Parts.ToListAsync();
        return parts
            .Where(p => !string.IsNullOrEmpty(p.Category))
            .GroupBy(p => p.Category!)
            .Select(g => new CategoryStock
            {
                Category = g.Key,
                PartCount = g.Count(),
                TotalValue = g.Sum(p => p.StockQty * p.UnitPrice)
            })
            .OrderByDescending(c => c.TotalValue)
            .ToList();
    }

    /// <summary>
    /// 销售趋势(过去 7 天,按日聚合)
    /// </summary>
    public async Task<List<DailySales>> GetSalesTrendAsync(int days = 7)
    {
        var orders = await _context.SalesOrders
            .Where(o => o.Status == SalesOrderStatus.Shipped)
            .ToListAsync();

        var startDate = DateTime.Today.AddDays(-days + 1);
        var trend = new List<DailySales>();

        for (int i = 0; i < days; i++)
        {
            var date = startDate.AddDays(i);
            var amount = orders
                .Where(o => o.ShippedAt.HasValue && o.ShippedAt.Value.Date == date)
                .Sum(o => o.TotalAmount);
            trend.Add(new DailySales
            {
                Date = date,
                Label = date.ToString("MM-dd"),
                Amount = amount
            });
        }

        return trend;
    }

    /// <summary>
    /// 最近活动流(混合采购/销售,按时间倒序)
    /// </summary>
    public async Task<List<Activity>> GetRecentActivitiesAsync(int count = 10)
    {
        var activities = new List<Activity>();

        var purchases = await _context.PurchaseOrders
            .Include(o => o.Supplier)
            .OrderByDescending(o => o.CreatedAt)
            .Take(count)
            .ToListAsync();
        foreach (var p in purchases)
        {
            activities.Add(new Activity
            {
                Type = "采购",
                Icon = "ti-arrow-down",
                Color = "success",
                Title = $"采购单 {p.OrderNo}",
                Subtitle = $"{p.Supplier?.Name} · ¥{p.TotalAmount:N2}",
                Timestamp = p.Status == PurchaseOrderStatus.Received ? p.ReceivedAt ?? p.CreatedAt : p.CreatedAt
            });
        }

        var sales = await _context.SalesOrders
            .Include(o => o.Customer)
            .OrderByDescending(o => o.CreatedAt)
            .Take(count)
            .ToListAsync();
        foreach (var s in sales)
        {
            activities.Add(new Activity
            {
                Type = s.Status.ToString(),
                Icon = s.Status == SalesOrderStatus.Returned ? "ti-arrow-back-up" : "ti-shopping-cart",
                Color = s.Status == SalesOrderStatus.Returned ? "warning" : "info",
                Title = $"销售单 {s.OrderNo}",
                Subtitle = $"{s.Customer?.Name} · ¥{s.TotalAmount:N2}",
                Timestamp = s.ShippedAt ?? s.ReturnedAt ?? s.CreatedAt
            });
        }

        return activities.OrderByDescending(a => a.Timestamp).Take(count).ToList();
    }
}

/// <summary>
/// Dashboard KPI DTO
/// </summary>
public class DashboardKpi
{
    public decimal InventoryValue { get; set; }      // 库存总值
    public int PartCount { get; set; }              // 配件总数
    public int LowStockCount { get; set; }          // 低库存数
    public int TotalStockQty { get; set; }          // 库存总数量
    public decimal PurchaseTotal { get; set; }      // 累计采购额
    public decimal SalesTotal { get; set; }         // 累计销售额
    public decimal CostOfSales { get; set; }        // 销售成本(估算)
    public decimal GrossProfit { get; set; }        // 毛利
    public int PurchaseOrderCount { get; set; }
    public int SalesOrderCount { get; set; }
    public int CustomerCount { get; set; }
    public int SupplierCount { get; set; }
    public int VinRuleCount { get; set; }
    public decimal GrossMargin => SalesTotal > 0 ? Math.Round(GrossProfit / SalesTotal * 100, 1) : 0;
}

public class CategoryStock
{
    public string Category { get; set; } = string.Empty;
    public int PartCount { get; set; }
    public decimal TotalValue { get; set; }
}

public class DailySales
{
    public DateTime Date { get; set; }
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class Activity
{
    public string Type { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}