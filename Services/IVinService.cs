using PartsMgmt.DTOs;
using PartsMgmt.Models;

namespace PartsMgmt.Services;

/// <summary>
/// VIN 查询服务接口
/// </summary>
public interface IVinService
{
    /// <summary>根据完整 VIN 码查询适配配件</summary>
    Task<VinQueryResultDto> QueryByVinAsync(string vin);
    Task EnsureSeedDataAsync();
}

/// <summary>
/// VIN 查询结果 DTO
/// </summary>
public class VinQueryResultDto
{
    public string InputVin { get; set; } = string.Empty;
    public string MatchedPrefix { get; set; } = string.Empty;
    public string VehicleDescription { get; set; } = string.Empty;
    public bool Found { get; set; }
    public int MatchedAdapterCount { get; set; }
    public List<PartDto> MatchedParts { get; set; } = new();

    public static VinQueryResultDto NotFound(string vin) => new()
    {
        InputVin = vin,
        Found = false
    };
}
