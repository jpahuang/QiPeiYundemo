using PartsMgmt.Models;

namespace PartsMgmt.DTOs;

/// <summary>
/// 配件数据传输对象(View ↔ Service 间传递,避免暴露 Entity)
/// </summary>
public class PartDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PartNumber { get; set; } = string.Empty;
    public string VehicleModel { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int StockQty { get; set; }
    public decimal UnitPrice { get; set; }
    public string? Remark { get; set; }
    public string? ImagePath { get; set; }
    public DateTime CreatedAt { get; set; }

    public decimal TotalValue => StockQty * UnitPrice;
    public bool IsLowStock => StockQty < 50;

    public static PartDto FromEntity(Part p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        PartNumber = p.PartNumber,
        VehicleModel = p.VehicleModel,
        Category = p.Category,
        StockQty = p.StockQty,
        UnitPrice = p.UnitPrice,
        Remark = p.Remark,
        ImagePath = p.ImagePath,
        CreatedAt = p.CreatedAt
    };

    public Part ToEntity() => new()
    {
        Id = Id,
        Name = Name,
        PartNumber = PartNumber,
        VehicleModel = VehicleModel,
        Category = Category,
        StockQty = StockQty,
        UnitPrice = UnitPrice,
        Remark = Remark,
        ImagePath = ImagePath,
        CreatedAt = CreatedAt
    };
}
