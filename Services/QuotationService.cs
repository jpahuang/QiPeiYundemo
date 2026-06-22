using Microsoft.EntityFrameworkCore;
using PartsMgmt.Data;
using PartsMgmt.Models;

namespace PartsMgmt.Services;

/// <summary>
/// 智能报价 — SaaS 核心业务(基于客户等级 + 数量 + VIN 适配的自动报价引擎)
/// </summary>
public class QuotationDto
{
    public int Id { get; set; }
    public string QuotationNo { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerLevel { get; set; } = "Regular";
    public string? Vin { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountRate { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string? Notes { get; set; }
    public string StatusText => Status switch
    {
        QuotationStatus.Draft => "草稿",
        QuotationStatus.Sent => "已发送",
        QuotationStatus.Accepted => "已接受",
        QuotationStatus.Rejected => "已拒绝",
        QuotationStatus.Expired => "已过期",
        _ => Status.ToString()
    };
    public QuotationStatus Status { get; set; }
    public string StatusBadgeColor => Status switch
    {
        QuotationStatus.Draft => "bg-secondary",
        QuotationStatus.Sent => "bg-info",
        QuotationStatus.Accepted => "bg-success",
        QuotationStatus.Rejected => "bg-danger",
        QuotationStatus.Expired => "bg-warning",
        _ => "bg-secondary"
    };
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public List<QuotationItemDto> Items { get; set; } = new();
}

public class QuotationItemDto
{
    public int Id { get; set; }
    public int PartId { get; set; }
    public string PartNumber { get; set; } = "";
    public string PartName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => Quantity * UnitPrice;
    public bool VinMatched { get; set; }  // 是否适配 VIN
    public decimal QuantityDiscount { get; set; }  // 数量折扣金额
}

public class CreateQuotationDto
{
    public int? CustomerId { get; set; }
    public string? Vin { get; set; }
    public string? Notes { get; set; }
    public List<CreateQuotationItemDto> Items { get; set; } = new();
}

public class CreateQuotationItemDto
{
    public int PartId { get; set; }
    public int Quantity { get; set; }
}

public interface IQuotationService
{
    Task<List<QuotationDto>> GetAllAsync();
    Task<QuotationDto?> GetByIdAsync(int id);
    Task<QuotationDto> CreateWithAutoDiscountAsync(CreateQuotationDto dto);
    Task UpdateStatusAsync(int id, QuotationStatus status);
    Task DeleteAsync(int id);
}

public class QuotationService : IQuotationService
{
    private readonly PartsContext _context;

    public QuotationService(PartsContext context) { _context = context; }

    public async Task<List<QuotationDto>> GetAllAsync()
    {
        var list = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(_context.Quotations
                .Include(q => q.Customer)
                .Include(q => q.Items).ThenInclude(i => i.Part)
                .OrderByDescending(q => q.CreatedAt));
        return list.Select(ToDto).ToList();
    }

    public async Task<QuotationDto?> GetByIdAsync(int id)
    {
        var q = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.Quotations
                .Include(q => q.Customer)
                .Include(q => q.Items).ThenInclude(i => i.Part), q => q.Id == id);
        return q == null ? null : ToDto(q);
    }

    /// <summary>
    /// 智能报价 — 核心业务:
    /// 1. 客户等级折扣(VIP 10% / Gold 5% / Regular 0)
    /// 2. 数量折扣(同配件 ≥10 件 5%, ≥50 件 10%)
    /// 3. VIN 适配检测(查 VinAdapter 表,标 VinMatched)
    /// </summary>
    public async Task<QuotationDto> CreateWithAutoDiscountAsync(CreateQuotationDto dto)
    {
        if (dto.Items == null || dto.Items.Count == 0)
            throw new InvalidOperationException("报价单必须至少包含 1 个配件");

        // 加载配件
        var partIds = dto.Items.Select(i => i.PartId).Distinct().ToList();
        var parts = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(_context.Parts.Where(p => partIds.Contains(p.Id)));
        var partDict = parts.ToDictionary(p => p.Id, p => p);

        // 加载客户(如有)
        Customer? customer = null;
        if (dto.CustomerId.HasValue)
        {
            customer = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(_context.Customers, c => c.Id == dto.CustomerId.Value);
        }

        // 加载 VIN 适配规则(如有 VIN)
        List<VinAdapter> vinAdapters = new();
        if (!string.IsNullOrWhiteSpace(dto.Vin))
        {
            // 简化匹配:VIN 前 9 位(WMI+VDS)查适配规则
            var vinKey = dto.Vin.Length >= 9 ? dto.Vin.Substring(0, 9) : dto.Vin;
            vinAdapters = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .ToListAsync(_context.VinAdapters.Where(v =>
                    v.VinPrefix == vinKey ||
                    (v.VinPrefix != null && dto.Vin.StartsWith(v.VinPrefix))));
        }

        // 构建 Quotation
        var quotation = new Quotation
        {
            QuotationNo = $"QT-{DateTime.Now:yyyyMMddHHmmssfff}",
            CustomerId = dto.CustomerId,
            Vin = dto.Vin,
            Notes = dto.Notes,
            Status = QuotationStatus.Draft,
            CreatedAt = DateTime.Now,
            ExpiresAt = DateTime.Now.AddDays(30)
        };

        decimal totalAmount = 0;
        decimal totalDiscount = 0;

        foreach (var itemDto in dto.Items)
        {
            if (!partDict.TryGetValue(itemDto.PartId, out var part))
                throw new InvalidOperationException($"配件 #{itemDto.PartId} 不存在");

            // 数量折扣规则:≥10 件 5% off, ≥50 件 10% off(对单条 item)
            decimal qtyDiscountRate = 0;
            if (itemDto.Quantity >= 50) qtyDiscountRate = 0.10m;
            else if (itemDto.Quantity >= 10) qtyDiscountRate = 0.05m;

            decimal unitPrice = part.UnitPrice;
            decimal subtotal = unitPrice * itemDto.Quantity;
            decimal qtyDiscount = subtotal * qtyDiscountRate;

            // VIN 适配检测
            bool vinMatched = string.IsNullOrWhiteSpace(dto.Vin) || vinAdapters.Any(a => a.PartId == itemDto.PartId);

            quotation.Items.Add(new QuotationItem
            {
                PartId = itemDto.PartId,
                Quantity = itemDto.Quantity,
                UnitPrice = unitPrice,
                VinMatched = vinMatched
            });

            totalAmount += subtotal;
            totalDiscount += qtyDiscount;
        }

        // 客户等级折扣(应用在总数上)
        decimal customerDiscountRate = customer?.DiscountRate ?? 0;
        decimal customerDiscount = (totalAmount - totalDiscount) * customerDiscountRate;
        totalDiscount += customerDiscount;

        quotation.TotalAmount = totalAmount;
        quotation.DiscountRate = customerDiscountRate;
        quotation.DiscountAmount = Math.Round(totalDiscount, 2);
        quotation.FinalAmount = totalAmount - quotation.DiscountAmount;

        _context.Quotations.Add(quotation);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(quotation.Id))!;
    }

    public async Task UpdateStatusAsync(int id, QuotationStatus status)
    {
        var q = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.Quotations, q => q.Id == id);
        if (q == null) throw new InvalidOperationException($"报价单 #{id} 不存在");
        q.Status = status;
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var q = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .FirstOrDefaultAsync(_context.Quotations, q => q.Id == id);
        if (q == null) throw new InvalidOperationException($"报价单 #{id} 不存在");
        _context.Quotations.Remove(q);
        await _context.SaveChangesAsync();
    }

    private static QuotationDto ToDto(Quotation q) => new()
    {
        Id = q.Id,
        QuotationNo = q.QuotationNo,
        CustomerId = q.CustomerId,
        CustomerName = q.Customer?.Name ?? "未指定",
        CustomerLevel = q.Customer?.Level ?? "Regular",
        Vin = q.Vin,
        TotalAmount = q.TotalAmount,
        DiscountRate = q.DiscountRate,
        DiscountAmount = q.DiscountAmount,
        FinalAmount = q.FinalAmount,
        Notes = q.Notes,
        Status = q.Status,
        CreatedAt = q.CreatedAt,
        ExpiresAt = q.ExpiresAt,
        Items = q.Items.Select(i => new QuotationItemDto
        {
            Id = i.Id,
            PartId = i.PartId,
            PartNumber = i.Part?.PartNumber ?? "",
            PartName = i.Part?.Name ?? "",
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            VinMatched = i.VinMatched
        }).ToList()
    };
}