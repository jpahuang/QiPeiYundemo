using PartsMgmt.DTOs;

namespace PartsMgmt.Services;

/// <summary>
/// 配件业务服务接口(业务逻辑层)
/// Controller → Service → Repository
/// </summary>
public interface IPartService
{
    Task<List<PartDto>> GetAllAsync();
    Task<PartDto?> GetByIdAsync(int id);
    Task<PagedResult<PartDto>> SearchAsync(string? keyword, string? category, int page = 1, int pageSize = 10);
    Task<List<string>> GetCategoriesAsync();
    Task<List<PartDto>> GetLowStockAsync(int threshold = 50);
    Task<PartDto> CreateAsync(PartDto dto);
    Task UpdateAsync(int id, PartDto dto);
    Task DeleteAsync(int id);
    Task EnsureSeedDataAsync();
}