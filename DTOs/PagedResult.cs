namespace PartsMgmt.DTOs;

/// <summary>
/// 通用分页结果 DTO(配件/采购/销售列表都用)
/// </summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool HasPrev => Page > 1;
    public bool HasNext => Page < TotalPages;

    public static PagedResult<T> Empty(int page = 1, int pageSize = 10) => new()
    {
        Items = new List<T>(),
        TotalCount = 0,
        Page = page,
        PageSize = pageSize
    };
}