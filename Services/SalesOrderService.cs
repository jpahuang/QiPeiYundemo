using Microsoft.EntityFrameworkCore;
using PartsMgmt.DTOs;
using PartsMgmt.Models;

namespace PartsMgmt.Services;

public class SalesOrderDto
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public SalesOrderStatus Status { get; set; }
    public string StatusText => Status switch
    {
        SalesOrderStatus.Draft => "草稿",
        SalesOrderStatus.Shipped => "已出库",
        SalesOrderStatus.Returned => "已退货",
        SalesOrderStatus.Cancelled => "已取消",
        _ => Status.ToString()
    };
    public decimal TotalAmount { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public List<SalesOrderItemDto> Items { get; set; } = new();
}

public class SalesOrderItemDto
{
    public int Id { get; set; }
    public int PartId { get; set; }
    public string PartName { get; set; } = string.Empty;
    public string PartNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => Quantity * UnitPrice;
}

public class CreateSalesOrderDto
{
    public int CustomerId { get; set; }
    public string? Remark { get; set; }
    public List<CreateSalesOrderItemDto> Items { get; set; } = new();
}

public class CreateSalesOrderItemDto
{
    public int PartId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public interface ISalesOrderService
{
    Task<List<SalesOrderDto>> GetAllAsync();
    Task<SalesOrderDto?> GetByIdAsync(int id);
    Task<SalesOrderDto> CreateAsync(CreateSalesOrderDto dto);
    Task ShipAsync(int id);  // 出库(库存 -N,库存不足报错)
    Task ReturnAsync(int id); // 退货(库存 +N 事务回滚)
    Task<SalesOrderDto?> UpdateDraftAsync(int id, CreateSalesOrderDto dto);  // 仅 Draft 可改
    Task DeleteDraftAsync(int id);  // 仅 Draft 可删
    Task EnsureSeedDataAsync();
}

public class SalesOrderService : ISalesOrderService
{
    private readonly Data.PartsContext _context;

    public SalesOrderService(Data.PartsContext context) { _context = context; }

    public async Task<List<SalesOrderDto>> GetAllAsync()
    {
        var list = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(_context.SalesOrders
                .Include(o => o.Customer)
                .Include(o => o.Items).ThenInclude(i => i.Part)
                .OrderByDescending(o => o.CreatedAt));
        return list.Select(ToDto).ToList();
    }

    public async Task<SalesOrderDto?> GetByIdAsync(int id)
    {
        var o = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.SalesOrders
                .Include(o => o.Customer)
                .Include(o => o.Items).ThenInclude(i => i.Part), o => o.Id == id);
        if (o == null) return null;
        return ToDto(o);
    }

    public async Task<SalesOrderDto> CreateAsync(CreateSalesOrderDto dto)
    {
        if (dto.Items == null || dto.Items.Count == 0)
            throw new InvalidOperationException("销售单必须至少包含 1 个配件");

        var order = new SalesOrder
        {
            OrderNo = $"SO-{DateTime.Now:yyyyMMddHHmmssfff}",
            CustomerId = dto.CustomerId,
            Remark = dto.Remark,
            Status = SalesOrderStatus.Draft,
            CreatedAt = DateTime.Now
        };

        decimal total = 0;
        foreach (var it in dto.Items)
        {
            order.Items.Add(new SalesOrderItem
            {
                PartId = it.PartId,
                Quantity = it.Quantity,
                UnitPrice = it.UnitPrice
            });
            total += it.Quantity * it.UnitPrice;
        }
        order.TotalAmount = total;

        _context.SalesOrders.Add(order);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(order.Id))!;
    }

    /// <summary>
    /// 出库:核心业务流 — 销售单 → 库存 -N(库存不足抛异常,事务回滚)
    /// </summary>
    public async Task ShipAsync(int id)
    {
        using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var order = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(_context.SalesOrders
                    .Include(o => o.Items), o => o.Id == id);
            if (order == null)
                throw new InvalidOperationException($"销售单 #{id} 不存在");
            if (order.Status != SalesOrderStatus.Draft)
                throw new InvalidOperationException($"销售单 #{id} 状态为 {order.Status},不能重复出库");

            // ⭐ 库存校验 + 扣减
            foreach (var item in order.Items)
            {
                var part = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                    .FirstOrDefaultAsync(_context.Parts, p => p.Id == item.PartId);
                if (part == null)
                    throw new InvalidOperationException($"配件 #{item.PartId} 不存在");
                if (part.StockQty < item.Quantity)
                    throw new InvalidOperationException(
                        $"配件 {part.Name} 库存不足!当前 {part.StockQty} 件,需 {item.Quantity} 件");
                part.StockQty -= item.Quantity;  // ⭐ 库存 -N
            }

            order.Status = SalesOrderStatus.Shipped;
            order.ShippedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task EnsureSeedDataAsync()
    {
        if (await _context.SalesOrders.AnyAsync()) return;

        var customers = await _context.Customers.OrderBy(c => c.Id).ToListAsync();
        var parts = await _context.Parts.OrderBy(p => p.Id).ToListAsync();
        if (customers.Count == 0 || parts.Count == 0) return;

        Part? Pn(string pn) => parts.FirstOrDefault(p => p.PartNumber == pn);

        // ⭐ 25 张真实销售单(过去 90 天),已出库状态,模拟真实出货
        var templates = new (int CustIdx, (string Pn, int Qty)[] Items, int DaysAgo, string Remark)[]
        {
            // VIP 客户(0-5)
            (0, new[] { ("BP-BSH-0986492043", 30), ("BF-BSH-1987479101", 40), ("OIL-MOB-SN5W30", 50) }, 87, "中鑫之宝 月度集采"),
            (1, new[] { ("OF-MAH-OC195/4", 150), ("AF-MAH-LX1780/1", 100), ("ACF-BSH-1987432420", 120) }, 82, "途虎养车 滤清器包"),
            (2, new[] { ("NGK-LZKAR7A", 100), ("OF-MAH-OC195/4", 80), ("WB-BSH-A187S", 200) }, 78, "驰加 米其林项目"),
            (3, new[] { ("BP-BSH-0986492043", 20), ("BD-BREMBO-09A91411", 12), ("OIL-MOB-SN5W30", 40) }, 72, "厦门建发 4S 售后"),
            (4, new[] { ("BP-ATE-13046039722", 15), ("SHK-KYB-339869", 12), ("DSH-GKN-30498", 6) }, 67, "福州中升 宝马配件"),
            (5, new[] { ("CAM-LEM-37859", 25), ("BJ-MOOG-K201129", 20), ("SBL-FEI-38966", 40) }, 60, "泉州远通 美系底盘"),
            (0, new[] { ("OIL-MOB-SN5W30", 80), ("OIL-SHE-XTREME", 60), ("AFC-BSH-1987479001", 30) }, 54, "中鑫之宝 保养大单"),
            (1, new[] { ("BLB-OSR-64210", 150), ("HL-HEL-1ZL010055", 4), ("BAT-VAT-D26", 12) }, 48, "途虎 灯光升级"),
            (2, new[] { ("DEN-SK20HR11", 80), ("HV-NGK-SC403", 15), ("STR-VAL-438215", 8) }, 42, "驰加 启动/点火"),
            (3, new[] { ("TB-GAT-5493XS", 25), ("MB-GAT-6PK1990", 50), ("TEN-INA-534020820", 18) }, 38, "厦门建发 传动件"),
            (4, new[] { ("AF-MAH-LX1780/1", 60), ("ACF-BSH-1987432420", 50), ("FF-DENSO-FFH4009", 30) }, 33, "福州中升 滤清器"),
            (5, new[] { ("SHK-KYB-343418", 18), ("SHK-KYB-339869", 22), ("SBL-FEI-38966", 35) }, 28, "泉州远通 减震专项"),
            // Gold 客户(6-10)
            (6, new[] { ("OF-MAH-OC195/4", 80), ("OIL-MOB-SN5W30", 30), ("ACF-BSH-1987432420", 50) }, 24, "鑫旺达连锁 厦门仓"),
            (7, new[] { ("NGK-LZKAR7A", 60), ("WB-BSH-A187S", 120), ("BF-BSH-1987479101", 40) }, 22, "福州快修哥 散单"),
            (8, new[] { ("BP-BSH-0986492043", 25), ("OIL-SHE-XTREME", 35) }, 20, "温州宏达 月度"),
            (9, new[] { ("OF-MAH-OC195/4", 50), ("AF-MAH-LX1780/1", 40), ("DEN-SK20HR11", 25) }, 18, "泉州老吴 保养套餐"),
            (10, new[] { ("ACF-BSH-1987432420", 60), ("WB-VAL-HF22", 80), ("AFC-BSH-1987479001", 25) }, 15, "广州陈氏 杂件"),
            // Regular 客户(11-14)
            (11, new[] { ("OIL-MOB-SN5W30", 8), ("OF-MAH-OC195/4", 15) }, 12, "漳州小林 单件散买"),
            (12, new[] { ("WB-BSH-A187S", 20), ("BLB-OSR-64210", 30) }, 10, "三明老张 雨刮灯泡"),
            (13, new[] { ("AF-MAH-LX1780/1", 10), ("ACF-BSH-1987432420", 12) }, 8, "莆田涵江 滤芯"),
            (14, new[] { ("BF-BSH-1987479101", 8), ("NGK-LZKAR7A", 12) }, 6, "宁德霞浦 常规"),
            // 补回 VIP 老客户(重复下单,模拟活跃)
            (0, new[] { ("BP-BSH-0986492043", 40), ("OIL-MOB-SN5W30", 60) }, 4, "中鑫之宝 紧急补货"),
            (1, new[] { ("AF-MAH-LX1780/1", 80), ("OF-MAH-OC195/4", 100) }, 3, "途虎 双 11 前囤"),
            (2, new[] { ("SHK-KYB-339869", 18), ("SHK-KYB-343418", 15) }, 2, "驰加 减震补货")
        };

        int soCounter = 1;
        var rnd = new Random(42);  // 固定 seed,seed 数据可重现
        foreach (var t in templates)
        {
            if (t.CustIdx >= customers.Count) continue;
            var customer = customers[t.CustIdx];
            var createdAt = DateTime.Today.AddDays(-t.DaysAgo).AddHours(10 + rnd.Next(8));
            var items = new List<SalesOrderItem>();
            decimal total = 0;

            foreach (var (pn, qty) in t.Items)
            {
                var p = Pn(pn);
                if (p == null || p.StockQty < qty) continue;
                // 模拟 VIP/Gold 折扣
                var unitPrice = customer.Level == "VIP" ? Math.Round(p.UnitPrice * (1 - customer.DiscountRate), 2)
                              : customer.Level == "Gold" ? Math.Round(p.UnitPrice * (1 - customer.DiscountRate), 2)
                              : p.UnitPrice;
                items.Add(new SalesOrderItem { PartId = p.Id, Quantity = qty, UnitPrice = unitPrice });
                total += qty * unitPrice;
                p.StockQty -= qty;
            }

            var order = new SalesOrder
            {
                OrderNo = $"SO-{createdAt:yyyyMMdd}-{soCounter:D4}",
                CustomerId = customer.Id,
                Status = SalesOrderStatus.Shipped,
                CreatedAt = createdAt,
                ShippedAt = createdAt.AddHours(2),
                TotalAmount = total,
                Remark = t.Remark,
                Items = items
            };
            _context.SalesOrders.Add(order);
            soCounter++;
        }
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// 退货:已出库订单 → 库存回滚 +N(核心业务流,SaaS 标配)
    /// </summary>
    public async Task ReturnAsync(int id)
    {
        using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var order = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(_context.SalesOrders
                    .Include(o => o.Items), o => o.Id == id);
            if (order == null)
                throw new InvalidOperationException($"销售单 #{id} 不存在");
            if (order.Status != SalesOrderStatus.Shipped)
                throw new InvalidOperationException($"销售单 #{id} 状态为 {order.Status},只有已出库订单才能退货");

            // ⭐ 库存回滚
            foreach (var item in order.Items)
            {
                var part = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                    .FirstOrDefaultAsync(_context.Parts, p => p.Id == item.PartId);
                if (part == null)
                    throw new InvalidOperationException($"配件 #{item.PartId} 不存在,无法回滚库存");
                part.StockQty += item.Quantity;  // ⭐ 库存 +N(退货回滚)
            }

            order.Status = SalesOrderStatus.Returned;
            order.ReturnedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// 编辑草稿销售单(只有 Draft 状态可改)
    /// </summary>
    public async Task<SalesOrderDto?> UpdateDraftAsync(int id, CreateSalesOrderDto dto)
    {
        var order = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.SalesOrders
                .Include(o => o.Items).ThenInclude(i => i.Part), o => o.Id == id);
        if (order == null) return null;
        if (order.Status != SalesOrderStatus.Draft)
            throw new InvalidOperationException($"销售单 #{id} 状态为 {order.Status},只有草稿订单可以编辑");

        if (dto.Items == null || dto.Items.Count == 0)
            throw new InvalidOperationException("销售单必须至少包含 1 个配件");

        _context.SalesOrderItem.RemoveRange(order.Items);
        order.Items.Clear();
        decimal total = 0;
        foreach (var it in dto.Items)
        {
            order.Items.Add(new SalesOrderItem
            {
                PartId = it.PartId,
                Quantity = it.Quantity,
                UnitPrice = it.UnitPrice
            });
            total += it.Quantity * it.UnitPrice;
        }
        order.TotalAmount = total;
        order.CustomerId = dto.CustomerId;
        order.Remark = dto.Remark;

        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    /// <summary>
    /// 删除草稿销售单(只有 Draft 状态可删)
    /// </summary>
    public async Task DeleteDraftAsync(int id)
    {
        var order = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.SalesOrders
                .Include(o => o.Items), o => o.Id == id);
        if (order == null)
            throw new InvalidOperationException($"销售单 #{id} 不存在");
        if (order.Status != SalesOrderStatus.Draft)
            throw new InvalidOperationException($"销售单 #{id} 状态为 {order.Status},只有草稿订单可以删除");
        _context.SalesOrderItem.RemoveRange(order.Items);
        _context.SalesOrders.Remove(order);
        await _context.SaveChangesAsync();
    }

    private static SalesOrderDto ToDto(SalesOrder o) => new()
    {
        Id = o.Id,
        OrderNo = o.OrderNo,
        CustomerId = o.CustomerId,
        CustomerName = o.Customer?.Name ?? "",
        Status = o.Status,
        TotalAmount = o.TotalAmount,
        Remark = o.Remark,
        CreatedAt = o.CreatedAt,
        ShippedAt = o.ShippedAt,
        ReturnedAt = o.ReturnedAt,
        Items = o.Items.Select(i => new SalesOrderItemDto
        {
            Id = i.Id,
            PartId = i.PartId,
            PartName = i.Part?.Name ?? "",
            PartNumber = i.Part?.PartNumber ?? "",
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList()
    };
}
