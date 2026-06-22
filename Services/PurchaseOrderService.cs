using Microsoft.EntityFrameworkCore;
using PartsMgmt.DTOs;
using PartsMgmt.Models;

namespace PartsMgmt.Services;

public class PurchaseOrderDto
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public PurchaseOrderStatus Status { get; set; }
    public string StatusText => Status switch
    {
        PurchaseOrderStatus.Draft => "草稿",
        PurchaseOrderStatus.Received => "已入库",
        PurchaseOrderStatus.Returned => "已退货",
        PurchaseOrderStatus.Cancelled => "已取消",
        _ => Status.ToString()
    };
    public decimal TotalAmount { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReceivedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public List<PurchaseOrderItemDto> Items { get; set; } = new();
}

public class PurchaseOrderItemDto
{
    public int Id { get; set; }
    public int PartId { get; set; }
    public string PartName { get; set; } = string.Empty;
    public string PartNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => Quantity * UnitPrice;
}

public class CreatePurchaseOrderDto
{
    public int SupplierId { get; set; }
    public string? Remark { get; set; }
    public List<CreatePurchaseOrderItemDto> Items { get; set; } = new();
}

public class CreatePurchaseOrderItemDto
{
    public int PartId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public interface IPurchaseOrderService
{
    Task<List<PurchaseOrderDto>> GetAllAsync();
    Task<PurchaseOrderDto?> GetByIdAsync(int id);
    Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderDto dto);
    Task ReceiveAsync(int id);  // 审核入库(草稿 → 已入库,触发库存+N)
    Task ReturnAsync(int id);  // 退货(已入库 → 已退货,库存 -N)
    Task<PurchaseOrderDto?> UpdateDraftAsync(int id, CreatePurchaseOrderDto dto);  // 仅 Draft 可改
    Task DeleteDraftAsync(int id);  // 仅 Draft 可删
    Task EnsureSeedDataAsync();
}

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly Data.PartsContext _context;

    public PurchaseOrderService(Data.PartsContext context) { _context = context; }

    public async Task<List<PurchaseOrderDto>> GetAllAsync()
    {
        var list = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(_context.PurchaseOrders
                .Include(o => o.Supplier)
                .Include(o => o.Items).ThenInclude(i => i.Part)
                .OrderByDescending(o => o.CreatedAt));
        return list.Select(ToDto).ToList();
    }

    public async Task<PurchaseOrderDto?> GetByIdAsync(int id)
    {
        var o = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.PurchaseOrders
                .Include(o => o.Supplier)
                .Include(o => o.Items).ThenInclude(i => i.Part), o => o.Id == id);
        if (o == null) return null;
        return ToDto(o);
    }

    public async Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderDto dto)
    {
        if (dto.Items == null || dto.Items.Count == 0)
            throw new InvalidOperationException("采购单必须至少包含 1 个配件");

        var order = new PurchaseOrder
        {
            OrderNo = $"PO-{DateTime.Now:yyyyMMddHHmmssfff}",
            SupplierId = dto.SupplierId,
            Remark = dto.Remark,
            Status = PurchaseOrderStatus.Draft,
            CreatedAt = DateTime.Now
        };

        decimal total = 0;
        foreach (var it in dto.Items)
        {
            var item = new PurchaseOrderItem
            {
                PartId = it.PartId,
                Quantity = it.Quantity,
                UnitPrice = it.UnitPrice
            };
            order.Items.Add(item);
            total += it.Quantity * it.UnitPrice;
        }
        order.TotalAmount = total;

        _context.PurchaseOrders.Add(order);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(order.Id))!;
    }

    /// <summary>
    /// 审核入库:核心业务流 — 采购单 → 库存 +N
    /// 用事务保证原子性
    /// </summary>
    public async Task ReceiveAsync(int id)
    {
        using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var order = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(_context.PurchaseOrders
                    .Include(o => o.Items), o => o.Id == id);
            if (order == null)
                throw new InvalidOperationException($"采购单 #{id} 不存在");
            if (order.Status != PurchaseOrderStatus.Draft)
                throw new InvalidOperationException($"采购单 #{id} 状态为 {order.Status},不能重复入库");

            foreach (var item in order.Items)
            {
                var part = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                    .FirstOrDefaultAsync(_context.Parts, p => p.Id == item.PartId);
                if (part == null)
                    throw new InvalidOperationException($"配件 #{item.PartId} 不存在");
                part.StockQty += item.Quantity;  // ⭐ 库存 +N
            }

            order.Status = PurchaseOrderStatus.Received;
            order.ReceivedAt = DateTime.Now;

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
        if (await _context.PurchaseOrders.AnyAsync()) return;

        var suppliers = await _context.Suppliers.OrderBy(s => s.Id).ToListAsync();
        var parts = await _context.Parts.OrderBy(p => p.Id).ToListAsync();
        if (suppliers.Count == 0 || parts.Count == 0) return;

        // 找配件按 PartNumber
        Part? Pn(string pn) => parts.FirstOrDefault(p => p.PartNumber == pn);

        // ⭐ 15 张真实采购单(过去 90 天),已入库状态 + 库存手动补
        // 格式:供应商索引, [件号,数量,进价], 日期偏移天数,备注
        var templates = new (int SupIdx, (string Pn, int Qty, decimal Cost)[] Items, int DaysAgo, string Remark)[]
        {
            (0, new[] { ("BP-BSH-0986492043", 50, 195m), ("BF-BSH-1987479101", 100, 28m), ("OIL-MOB-SN5W30", 80, 175m) }, 88, "月度常备采购"),
            (1, new[] { ("NGK-LZKAR7A", 200, 30m), ("DEN-SK20HR11", 150, 42m), ("IC-DENSO-GCL208", 30, 215m) }, 80, "华南 NGK/DENSO 直采"),
            (2, new[] { ("BD-BREMBO-09A91411", 25, 480m), ("BC-ACD-18FR2262", 8, 880m), ("BP-ATE-13046039722", 40, 290m) }, 75, "高端车型专配"),
            (3, new[] { ("BLB-OSR-64210", 300, 18m), ("HL-HEL-1ZL010055", 10, 2200m), ("BAT-VAT-D26", 30, 320m) }, 68, "海拉季度补货"),
            (4, new[] { ("TB-GAT-5493XS", 50, 195m), ("MB-GAT-6PK1990", 80, 58m), ("TEN-INA-534020820", 30, 220m) }, 62, "盖茨皮带大促"),
            (5, new[] { ("OF-MAH-OC195/4", 250, 25m), ("AF-MAH-LX1780/1", 150, 38m), ("ACF-BSH-1987432420", 200, 32m) }, 58, "辉门保养件"),
            (0, new[] { ("OF-MAH-OC90", 60, 52m), ("AF-KN-33-2304", 30, 260m), ("AFC-BSH-1987479001", 80, 58m) }, 52, "柴油车型补货"),
            (6, new[] { ("ACF-BSH-1987432420", 250, 33m), ("OIL-SHE-XTREME", 100, 105m), ("WB-BSH-A187S", 350, 42m) }, 46, "ACDelco 季度订单"),
            (7, new[] { ("SHK-KYB-339869", 40, 320m), ("SHK-KYB-343418", 45, 250m), ("SBL-FEI-38966", 80, 22m) }, 42, "KYB 减震器补货"),
            (8, new[] { ("CAM-LEM-37859", 35, 145m), ("DSH-GKN-30498", 15, 600m) }, 36, "采埃孚底盘件"),
            (1, new[] { ("FF-DENSO-FFH4009", 120, 42m), ("HV-NGK-SC403", 25, 195m), ("STR-VAL-438215", 12, 600m) }, 30, "DENSO 电装专单"),
            (2, new[] { ("CAT-MAG-09980", 8, 1900m), ("MUF-WALK-21351", 12, 460m) }, 24, "排气系统专项"),
            (9, new[] { ("NGK-LZKAR7A", 300, 30m), ("DEN-SK20HR11", 200, 43m) }, 18, "NGK 年底冲量"),
            (3, new[] { ("WB-BSH-A187S", 400, 43m), ("WB-VAL-HF22", 300, 32m) }, 12, "雨刮季前囤货"),
            (4, new[] { ("OIL-MOB-SN5W30", 150, 178m), ("OIL-SHE-XTREME", 120, 108m) }, 5, "年终保养件大单")
        };

        int poCounter = 1;
        foreach (var t in templates)
        {
            if (t.SupIdx >= suppliers.Count) continue;
            var supplier = suppliers[t.SupIdx];
            var createdAt = DateTime.Today.AddDays(-t.DaysAgo).AddHours(9);
            var items = new List<PurchaseOrderItem>();
            decimal total = 0;

            foreach (var (pn, qty, cost) in t.Items)
            {
                var p = Pn(pn);
                if (p == null) continue;
                items.Add(new PurchaseOrderItem { PartId = p.Id, Quantity = qty, UnitPrice = cost });
                total += qty * cost;
                // 模拟已入库:库存 +N
                p.StockQty += qty;
            }

            var order = new PurchaseOrder
            {
                OrderNo = $"PO-{createdAt:yyyyMMdd}-{poCounter:D4}",
                SupplierId = supplier.Id,
                Status = PurchaseOrderStatus.Received,
                CreatedAt = createdAt,
                ReceivedAt = createdAt.AddHours(4),
                TotalAmount = total,
                Remark = t.Remark,
                Items = items
            };
            _context.PurchaseOrders.Add(order);
            poCounter++;
        }
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// 采购退货:已入库订单 → 库存 -N(退货给供应商)
    /// </summary>
    public async Task ReturnAsync(int id)
    {
        using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var order = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(_context.PurchaseOrders
                    .Include(o => o.Items), o => o.Id == id);
            if (order == null)
                throw new InvalidOperationException($"采购单 #{id} 不存在");
            if (order.Status != PurchaseOrderStatus.Received)
                throw new InvalidOperationException($"采购单 #{id} 状态为 {order.Status},只有已入库订单才能退货");

            // 库存回退
            foreach (var item in order.Items)
            {
                var part = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                    .FirstOrDefaultAsync(_context.Parts, p => p.Id == item.PartId);
                if (part == null)
                    throw new InvalidOperationException($"配件 #{item.PartId} 不存在,无法退货");
                if (part.StockQty < item.Quantity)
                    throw new InvalidOperationException($"配件 {part.Name} 库存 {part.StockQty} < 需退 {item.Quantity},无法退货");
                part.StockQty -= item.Quantity;  // ⭐ 库存 -N(退货)
            }

            order.Status = PurchaseOrderStatus.Returned;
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
    /// 编辑草稿订单(只有 Draft 状态可改)
    /// </summary>
    public async Task<PurchaseOrderDto?> UpdateDraftAsync(int id, CreatePurchaseOrderDto dto)
    {
        var order = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.PurchaseOrders
                .Include(o => o.Items).ThenInclude(i => i.Part), o => o.Id == id);
        if (order == null) return null;
        if (order.Status != PurchaseOrderStatus.Draft)
            throw new InvalidOperationException($"采购单 #{id} 状态为 {order.Status},只有草稿订单可以编辑");

        if (dto.Items == null || dto.Items.Count == 0)
            throw new InvalidOperationException("采购单必须至少包含 1 个配件");

        // 替换 Items
        _context.PurchaseOrderItems.RemoveRange(order.Items);
        decimal total = 0;
        order.Items.Clear();
        foreach (var it in dto.Items)
        {
            order.Items.Add(new PurchaseOrderItem
            {
                PartId = it.PartId,
                Quantity = it.Quantity,
                UnitPrice = it.UnitPrice
            });
            total += it.Quantity * it.UnitPrice;
        }
        order.TotalAmount = total;
        order.SupplierId = dto.SupplierId;
        order.Remark = dto.Remark;

        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    /// <summary>
    /// 删除草稿订单(只有 Draft 状态可删)
    /// </summary>
    public async Task DeleteDraftAsync(int id)
    {
        var order = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.PurchaseOrders
                .Include(o => o.Items), o => o.Id == id);
        if (order == null)
            throw new InvalidOperationException($"采购单 #{id} 不存在");
        if (order.Status != PurchaseOrderStatus.Draft)
            throw new InvalidOperationException($"采购单 #{id} 状态为 {order.Status},只有草稿订单可以删除(其他状态保留审计追溯)");
        _context.PurchaseOrderItems.RemoveRange(order.Items);
        _context.PurchaseOrders.Remove(order);
        await _context.SaveChangesAsync();
    }

    private static PurchaseOrderDto ToDto(PurchaseOrder o) => new()
    {
        Id = o.Id,
        OrderNo = o.OrderNo,
        SupplierId = o.SupplierId,
        SupplierName = o.Supplier?.Name ?? "",
        Status = o.Status,
        TotalAmount = o.TotalAmount,
        Remark = o.Remark,
        CreatedAt = o.CreatedAt,
        ReceivedAt = o.ReceivedAt,
        ReturnedAt = o.ReturnedAt,
        Items = o.Items.Select(i => new PurchaseOrderItemDto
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
