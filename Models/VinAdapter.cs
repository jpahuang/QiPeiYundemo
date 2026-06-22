namespace PartsMgmt.Models;

/// <summary>
/// VIN 适配表 — VIN 段 → 配件 ID 映射
/// 真实汽配云会按车系/车型/年度建几十万条适配关系
/// </summary>
public class VinAdapter
{
    public int Id { get; set; }

    /// <summary>VIN 段(前 9 位,WMI + VDS 段),如 "LSGBH52H45" 表示别克某车型</summary>
    public string VinPrefix { get; set; } = string.Empty;

    /// <summary>车系/车型描述,用于展示</summary>
    public string VehicleDescription { get; set; } = string.Empty;

    /// <summary>关联的配件 ID(外键,多对一关系)</summary>
    public int PartId { get; set; }

    /// <summary>导航属性(EF Core 关联查询用)</summary>
    public Part? Part { get; set; }
}
