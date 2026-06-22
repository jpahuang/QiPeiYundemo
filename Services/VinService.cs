using Microsoft.EntityFrameworkCore;
using PartsMgmt.Data;
using PartsMgmt.DTOs;
using PartsMgmt.Models;

namespace PartsMgmt.Services;

/// <summary>
/// VIN 查询服务实现
/// 简化算法:用 VIN 前 9 位(WMI + VDS 段)在 VinAdapter 表里做前缀匹配
/// 真实汽配云会用:车型数据库 + 配件适配表 + 多种规则引擎
/// </summary>
public class VinService : IVinService
{
    private readonly PartsContext _context;
    private readonly IPartService _partService;
    private static bool _seeded = false;

    public VinService(PartsContext context, IPartService partService)
    {
        _context = context;
        _partService = partService;
    }

    public async Task<VinQueryResultDto> QueryByVinAsync(string vin)
    {
        if (string.IsNullOrWhiteSpace(vin))
            return VinQueryResultDto.NotFound("");

        vin = vin.Trim().ToUpperInvariant();

        // VIN 简化算法:取前 9 位(WMI + VDS 段)做前缀匹配
        // 真实场景可能取前 3/6/9/17 位做不同粒度匹配
        if (vin.Length < 9)
        {
            return new VinQueryResultDto
            {
                InputVin = vin,
                Found = false,
                MatchedPrefix = "",
                VehicleDescription = $"VIN 长度不足 9 位(实际 {vin.Length}),无法识别车系"
            };
        }

        var prefix9 = vin.Substring(0, 9);

        // EF Core LINQ:VinPrefix 包含 prefix9 OR prefix9 包含 VinPrefix
        // (后一种支持数据库里存的是更短的段)
        var adapters = await _context.VinAdapters
            .Include(va => va.Part)
            .Where(va => prefix9.StartsWith(va.VinPrefix) || va.VinPrefix.StartsWith(prefix9.Substring(0, 3)))
            .ToListAsync();

        if (adapters.Count == 0)
            return VinQueryResultDto.NotFound(vin);

        // 去重(同一配件可能有多条 adapter)
        var distinctParts = adapters
            .Where(a => a.Part != null)
            .Select(a => a.Part!)
            .DistinctBy(p => p.Id)
            .Select(PartDto.FromEntity)
            .ToList();

        return new VinQueryResultDto
        {
            InputVin = vin,
            MatchedPrefix = prefix9,
            VehicleDescription = adapters.First().VehicleDescription,
            Found = true,
            MatchedAdapterCount = adapters.Count,
            MatchedParts = distinctParts
        };
    }

    public async Task EnsureSeedDataAsync()
    {
        if (_seeded) return;
        if (await _context.VinAdapters.AnyAsync()) { _seeded = true; return; }

        // 12 个车系 × 3-5 个配件 ≈ 50+ 条适配关系
        var allParts = await _partService.GetAllAsync();
        if (allParts.Count == 0) return;

        // 找配件 by name(简化:按配件名匹配)
        PartDto? Find(string kw) => allParts.FirstOrDefault(p => p.Name.Contains(kw));
        var brakePadF = Find("前刹车片");      // 前刹车片
        var brakePadR = Find("后刹车片");      // 后刹车片
        var oilFilter = Find("机油滤清器");
        var airFilter = Find("空气滤清器");
        var acFilter = Find("空调滤清器");
        var sparkPlug = Find("火花塞");
        var wiper24 = Find("24 寸");
        var wiper22 = Find("22 寸");
        var brakeFluid = Find("刹车油");
        var oil5w30 = Find("5W-30");
        var antifreeze = Find("防冻液");

        var seed = new List<VinAdapter>();
        void Add(string vin, string desc, params PartDto?[] parts)
        {
            foreach (var p in parts)
            {
                if (p != null && p.Id > 0)
                    seed.Add(new VinAdapter { VinPrefix = vin, VehicleDescription = desc, PartId = p.Id });
            }
        }

        // 1. 上汽通用 别克 凯越 2014-2017
        Add("LSGBH52H45", "上汽通用 别克 凯越 2014-2017 1.5L", brakePadF, oilFilter, airFilter, sparkPlug);

        // 2. 上汽通用 别克 英朗 2015-2020
        Add("LSGPC52U8H", "上汽通用 别克 英朗 2015-2020 1.6L", brakePadF, oilFilter, acFilter, sparkPlug, antifreeze);

        // 3. 华晨宝马 3 系 F30 2013-2018
        Add("WBA3A5C50D", "华晨宝马 3 系 F30 2013-2018 2.0T", brakePadF, brakePadR, oilFilter, airFilter, acFilter, brakeFluid);

        // 4. 华晨宝马 5 系 F10 2011-2017
        Add("WBA5A3100G", "华晨宝马 5 系 F10 2011-2017 2.0T", brakePadR, oilFilter, airFilter, acFilter, brakeFluid);

        // 5. 一汽大众 迈腾 B7L 2012-2016
        Add("LFV2A21K2D", "一汽大众 迈腾 B7L 2012-2016 1.8T", oilFilter, airFilter, acFilter, sparkPlug, wiper24);

        // 6. 一汽大众 宝来 2016-2022
        Add("LFV2A2151G", "一汽大众 宝来 2016-2022 1.5L", oilFilter, airFilter, acFilter, sparkPlug, wiper22);

        // 7. 广汽本田 雅阁 2.0L 2018-2022
        Add("LHGCM1820H", "广汽本田 雅阁 2.0L 2018-2022", brakePadF, oilFilter, airFilter, acFilter, antifreeze);

        // 8. 东风本田 CRV 2.4L 2017-2022
        Add("LVHFR1820K", "东风本田 CRV 2.4L 2017-2022", brakePadF, oilFilter, airFilter, acFilter, sparkPlug);

        // 9. 一汽丰田 卡罗拉 1.6L 2014-2017
        Add("JTDBR32E83", "一汽丰田 卡罗拉 1.6L 2014-2017", brakePadF, oilFilter, airFilter, sparkPlug, wiper24);

        // 10. 广汽丰田 凯美瑞 2.5L 2018-2023
        Add("LVGBH51K2H", "广汽丰田 凯美瑞 2.5L 2018-2023", brakePadF, oilFilter, airFilter, acFilter, sparkPlug, oil5w30);

        // 11. 东风日产 轩逸 1.6L 2016-2022
        Add("LGBH52E08Y", "东风日产 轩逸 1.6L 2016-2022", brakePadF, oilFilter, airFilter, acFilter, antifreeze, wiper24);

        // 12. 上汽通用 别克 君威 2017-2022
        Add("LSGPC52U9J", "上汽通用 别克 君威 2017-2022 2.0T", brakePadF, brakePadR, oilFilter, airFilter, acFilter, sparkPlug, oil5w30);

        _context.VinAdapters.AddRange(seed);
        await _context.SaveChangesAsync();
        _seeded = true;
    }
}
