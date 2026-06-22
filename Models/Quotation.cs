namespace PartsMgmt.Models;

public enum QuotationStatus
{
    Draft = 0,        // 草稿
    Sent = 1,         // 已发送客户
    Accepted = 2,     // 已接受(转销售单)
    Rejected = 3,     // 已拒绝
    Expired = 4       // 已过期
}

public class Quotation
{
    public int Id { get; set; }
    public string QuotationNo { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string? Vin { get; set; }
    public decimal TotalAmount { get; set; }      // 配件总价(折扣前)
    public decimal DiscountRate { get; set; }     // 总折扣率 0.05 = 5%
    public decimal DiscountAmount { get; set; }   // 折扣金额
    public decimal FinalAmount { get; set; }      // 最终金额
    public string? Notes { get; set; }
    public QuotationStatus Status { get; set; } = QuotationStatus.Draft;
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public List<QuotationItem> Items { get; set; } = new();
}

public class QuotationItem
{
    public int Id { get; set; }
    public int QuotationId { get; set; }
    public Quotation? Quotation { get; set; }
    public int PartId { get; set; }
    public Part? Part { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal Subtotal => Quantity * UnitPrice;

    /// <summary>
    /// 是否适配传入的 VIN(智能报价检测)
    /// </summary>
    public bool VinMatched { get; set; }
}