using PartsMgmt.DTOs;
using PartsMgmt.Models;
using PartsMgmt.Repositories;

namespace PartsMgmt.Services;

/// <summary>
/// 配件业务服务实现
/// 这里放业务规则(不是单纯调 Repository):
///  - 创建时自动 set CreatedAt
///  - 删除前检查存在性
///  - 启动时 seed 默认数据
/// </summary>
public class PartService : IPartService
{
    private readonly IPartRepository _repository;
    private static bool _seeded = false;

    public PartService(IPartRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<PartDto>> GetAllAsync()
    {
        var parts = await _repository.GetAllAsync();
        return parts.Select(PartDto.FromEntity).ToList();
    }

    public async Task<PartDto?> GetByIdAsync(int id)
    {
        var part = await _repository.GetByIdAsync(id);
        return part == null ? null : PartDto.FromEntity(part);
    }

    /// <summary>
    /// 搜索 + 分类筛选 + 分页(SaaS 列表标配)
    /// </summary>
    public async Task<PagedResult<PartDto>> SearchAsync(string? keyword, string? category, int page = 1, int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        var (items, total) = await _repository.SearchAsync(keyword, category, page, pageSize);
        return new PagedResult<PartDto>
        {
            Items = items.Select(PartDto.FromEntity).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        return await _repository.GetCategoriesAsync();
    }

    public async Task<List<PartDto>> GetLowStockAsync(int threshold = 50)
    {
        var parts = await _repository.GetLowStockAsync(threshold);
        return parts.Select(PartDto.FromEntity).ToList();
    }

    public async Task<PartDto> CreateAsync(PartDto dto)
    {
        var part = dto.ToEntity();
        part.CreatedAt = DateTime.Now;  // 业务规则:创建时自动设时间
        await _repository.AddAsync(part);
        return PartDto.FromEntity(part);
    }

    public async Task UpdateAsync(int id, PartDto dto)
    {
        if (!await _repository.ExistsAsync(id))
            throw new InvalidOperationException($"Part #{id} 不存在");
        var part = dto.ToEntity();
        await _repository.UpdateAsync(part);
    }

    public async Task DeleteAsync(int id)
    {
        if (!await _repository.ExistsAsync(id))
            throw new InvalidOperationException($"Part #{id} 不存在");
        await _repository.DeleteAsync(id);
    }

    public async Task EnsureSeedDataAsync()
    {
        if (_seeded) return;
        var all = await _repository.GetAllAsync();
        if (all.Count > 0) { _seeded = true; return; }

        var seed = new List<Part>
        {
            // ===== 刹车系统(5 个,博世/ATE/布雷博/ACDelco) =====
            new() { Name = "前刹车片", PartNumber = "BP-BSH-0986492043", VehicleModel = "丰田凯美瑞 2018-2022", Category = "刹车系统", StockQty = 45, UnitPrice = 285.00m, Remark = "BOSCH 陶瓷配方 低尘" },
            new() { Name = "后刹车片", PartNumber = "BP-ATE-13046039722", VehicleModel = "宝马 5 系 F10", Category = "刹车系统", StockQty = 32, UnitPrice = 420.00m, Remark = "ATE 低金属" },
            new() { Name = "前刹车盘", PartNumber = "BD-BREMBO-09A91411", VehicleModel = "奥迪 A6L C7", Category = "刹车系统", StockQty = 18, UnitPrice = 680.00m, Remark = "BREMBO 打孔划线通风盘" },
            new() { Name = "刹车油 DOT4", PartNumber = "BF-BSH-1987479101", VehicleModel = "通用", Category = "刹车系统", StockQty = 80, UnitPrice = 45.00m, Remark = "BOSCH 1L 合成" },
            new() { Name = "刹车卡钳总成", PartNumber = "BC-ACD-18FR2262", VehicleModel = "雪佛兰科鲁兹 1.4T", Category = "刹车系统", StockQty = 6, UnitPrice = 1280.00m, Remark = "ACDelco 原厂" },

            // ===== 滤清器(6 个,曼牌/马勒/博世/电装) =====
            new() { Name = "机油滤清器", PartNumber = "OF-MAH-OC195/4", VehicleModel = "本田雅阁 2.0L", Category = "滤清器", StockQty = 200, UnitPrice = 38.00m, Remark = "MAHLE 马勒正品" },
            new() { Name = "空气滤清器", PartNumber = "AF-MAH-LX1780/1", VehicleModel = "大众朗逸 1.6L", Category = "滤清器", StockQty = 120, UnitPrice = 56.00m, Remark = "MAHLE 折叠式" },
            new() { Name = "空调滤清器(活性炭)", PartNumber = "ACF-BSH-1987432420", VehicleModel = "日产轩逸 1.6L", Category = "滤清器", StockQty = 150, UnitPrice = 48.00m, Remark = "BOSCH 含活性炭" },
            new() { Name = "燃油滤清器", PartNumber = "FF-DENSO-FFH4009", VehicleModel = "丰田卡罗拉 1.6L", Category = "滤清器", StockQty = 90, UnitPrice = 62.00m, Remark = "DENSO 电装汽油滤" },
            new() { Name = "机油滤清器(柴油)", PartNumber = "OF-MAH-OC90", VehicleModel = "五十铃 D-MAX 2.5T", Category = "滤清器", StockQty = 40, UnitPrice = 78.00m, Remark = "MAHLE 柴油专用" },
            new() { Name = "空气滤清器(高流量)", PartNumber = "AF-KN-33-2304", VehicleModel = "本田思域 1.5T", Category = "滤清器", StockQty = 25, UnitPrice = 380.00m, Remark = "K&N 改装高流量" },

            // ===== 点火系统(4 个,NGK/电装/博世) =====
            new() { Name = "火花塞(铱金)", PartNumber = "NGK-LZKAR7A", VehicleModel = "通用别克英朗 1.6L", Category = "点火系统", StockQty = 180, UnitPrice = 45.00m, Remark = "NGK 铱金" },
            new() { Name = "火花塞(铂金)", PartNumber = "DEN-SK20HR11", VehicleModel = "丰田凯美瑞 2.5L", Category = "点火系统", StockQty = 120, UnitPrice = 65.00m, Remark = "DENSO 铂金 长寿命" },
            new() { Name = "点火线圈", PartNumber = "IC-DENSO-GCL208", VehicleModel = "本田 CRV 2.4L", Category = "点火系统", StockQty = 32, UnitPrice = 320.00m, Remark = "DENSO 原厂" },
            new() { Name = "高压线", PartNumber = "HV-NGK-SC403", VehicleModel = "大众帕萨特 1.8T", Category = "点火系统", StockQty = 15, UnitPrice = 280.00m, Remark = "NGK 硅胶线" },

            // ===== 悬挂/底盘(5 个,KYB/盖茨/采埃孚/蒙诺) =====
            new() { Name = "减震器(前)", PartNumber = "SHK-KYB-339869", VehicleModel = "丰田卡罗拉 1.6L", Category = "悬挂底盘", StockQty = 28, UnitPrice = 480.00m, Remark = "KYB 蓝桶 Excel-G" },
            new() { Name = "减震器(后)", PartNumber = "SHK-KYB-343418", VehicleModel = "日产轩逸 1.6L", Category = "悬挂底盘", StockQty = 30, UnitPrice = 380.00m, Remark = "KYB 蓝桶" },
            new() { Name = "三角臂", PartNumber = "CAM-LEM-37859", VehicleModel = "大众朗逸 1.6L", Category = "悬挂底盘", StockQty = 22, UnitPrice = 220.00m, Remark = "LEMFORDER 原厂配套" },
            new() { Name = "球头总成", PartNumber = "BJ-MOOG-K201129", VehicleModel = "福特福克斯 1.6L", Category = "悬挂底盘", StockQty = 18, UnitPrice = 180.00m, Remark = "MOOG 美系首选" },
            new() { Name = "稳定杆胶套", PartNumber = "SBL-FEI-38966", VehicleModel = "本田 CRV 2.0L", Category = "悬挂底盘", StockQty = 50, UnitPrice = 35.00m, Remark = "FEBI 德国" },

            // ===== 传动系统(4 个,盖茨/INA/采埃孚) =====
            new() { Name = "正时皮带", PartNumber = "TB-GAT-5493XS", VehicleModel = "大众宝来 1.6L", Category = "传动系统", StockQty = 35, UnitPrice = 280.00m, Remark = "GATES 盖茨 高强度" },
            new() { Name = "多楔带(发电机皮带)", PartNumber = "MB-GAT-6PK1990", VehicleModel = "别克英朗 1.6L", Category = "传动系统", StockQty = 60, UnitPrice = 85.00m, Remark = "GATES 6PK1990" },
            new() { Name = "张紧轮", PartNumber = "TEN-INA-534020820", VehicleModel = "奥迪 A4L B9", Category = "传动系统", StockQty = 28, UnitPrice = 320.00m, Remark = "INA 德国原厂" },
            new() { Name = "半轴总成", PartNumber = "DSH-GKN-30498", VehicleModel = "本田雅阁 2.0L", Category = "传动系统", StockQty = 12, UnitPrice = 880.00m, Remark = "GKN 原厂配套" },

            // ===== 灯光/电器(4 个,海拉/法雷奥/欧司朗) =====
            new() { Name = "H7 卤素灯泡", PartNumber = "BLB-OSR-64210", VehicleModel = "通用", Category = "灯光电器", StockQty = 200, UnitPrice = 28.00m, Remark = "OSRAM 欧司朗 12V 55W" },
            new() { Name = "LED 大灯总成", PartNumber = "HL-HEL-1ZL010055", VehicleModel = "丰田凯美瑞 2018+", Category = "灯光电器", StockQty = 8, UnitPrice = 3200.00m, Remark = "HELLA 海拉 LED 改装款" },
            new() { Name = "蓄电池 60Ah", PartNumber = "BAT-VAT-D26", VehicleModel = "通用", Category = "灯光电器", StockQty = 22, UnitPrice = 480.00m, Remark = "VARTA 瓦尔塔 AGM" },
            new() { Name = "起动机", PartNumber = "STR-VAL-438215", VehicleModel = "日产轩逸 1.6L", Category = "灯光电器", StockQty = 10, UnitPrice = 880.00m, Remark = "VALEO 法雷奥" },

            // ===== 油液/养护(3 个,美孚/壳牌/嘉实多) =====
            new() { Name = "全合成机油 5W-30 4L", PartNumber = "OIL-MOB-SN5W30", VehicleModel = "通用", Category = "养护用品", StockQty = 80, UnitPrice = 268.00m, Remark = "Mobil 美孚 1 号 SN" },
            new() { Name = "半合成机油 10W-40 4L", PartNumber = "OIL-SHE-XTREME", VehicleModel = "通用", Category = "养护用品", StockQty = 65, UnitPrice = 158.00m, Remark = "Shell 壳牌喜力" },
            new() { Name = "防冻液 -35℃ 4L", PartNumber = "AFC-BSH-1987479001", VehicleModel = "通用", Category = "养护用品", StockQty = 45, UnitPrice = 88.00m, Remark = "BOSCH 博世长效" },

            // ===== 雨刮/玻璃(2 个,博世/法雷奥) =====
            new() { Name = "雨刮片 24 寸无骨", PartNumber = "WB-BSH-A187S", VehicleModel = "通用", Category = "雨刮玻璃", StockQty = 280, UnitPrice = 65.00m, Remark = "BOSCH 优选系列" },
            new() { Name = "雨刮片 22 寸", PartNumber = "WB-VAL-HF22", VehicleModel = "通用", Category = "雨刮玻璃", StockQty = 200, UnitPrice = 48.00m, Remark = "VALEO 法国" },

            // ===== 排气/进排气(2 个) =====
            new() { Name = "三元催化器", PartNumber = "CAT-MAG-09980", VehicleModel = "本田雅阁 2.4L", Category = "排气系统", StockQty = 6, UnitPrice = 2800.00m, Remark = "MagnaFlow 美规" },
            new() { Name = "消音器", PartNumber = "MUF-WALK-21351", VehicleModel = "丰田凯美瑞 2.5L", Category = "排气系统", StockQty = 9, UnitPrice = 680.00m, Remark = "WALKER 美国" }
        };
        foreach (var p in seed) await _repository.AddAsync(p);
        _seeded = true;
    }
}