using Microsoft.AspNetCore.Mvc;
using PartsMgmt.Services;

namespace PartsMgmt.Controllers;

/// <summary>
/// 智能报价 Controller
/// </summary>
public class QuotationController : Controller
{
    private readonly IQuotationService _quotationService;
    private readonly ICustomerService _customerService;
    private readonly IPartService _partService;
    private readonly IVinService _vinService;

    public QuotationController(IQuotationService quotationService, ICustomerService customerService, IPartService partService, IVinService vinService)
    {
        _quotationService = quotationService;
        _customerService = customerService;
        _partService = partService;
        _vinService = vinService;
    }

    public async Task<IActionResult> Index()
    {
        var list = await _quotationService.GetAllAsync();
        return View(list);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var dto = await _quotationService.GetByIdAsync(id.Value);
        if (dto == null) return NotFound();
        return View(dto);
    }

    /// <summary>
    /// 创建报价单 — 支持 ?customerId=&vin= 预填
    /// </summary>
    public async Task<IActionResult> Create(int? customerId, string? vin)
    {
        ViewBag.Customers = await _customerService.GetAllAsync();
        ViewBag.Parts = await _partService.GetAllAsync();
        ViewBag.PrefillCustomerId = customerId;
        ViewBag.PrefillVin = vin;
        return View(new CreateQuotationDto
        {
            Vin = vin,
            CustomerId = customerId,
            Items = new List<CreateQuotationItemDto> { new() }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateQuotationDto dto, int[] PartIds, int[] Quantities)
    {
        // 收集动态行
        dto.Items = new List<CreateQuotationItemDto>();
        if (PartIds != null)
        {
            for (int i = 0; i < PartIds.Length; i++)
            {
                if (PartIds[i] > 0 && Quantities[i] > 0)
                {
                    dto.Items.Add(new CreateQuotationItemDto
                    {
                        PartId = PartIds[i],
                        Quantity = Quantities[i]
                    });
                }
            }
        }

        if (!ModelState.IsValid || dto.Items.Count == 0)
        {
            ViewBag.Customers = await _customerService.GetAllAsync();
            ViewBag.Parts = await _partService.GetAllAsync();
            ModelState.AddModelError("", "至少添加 1 个有效的配件行");
            return View(dto);
        }

        try
        {
            var result = await _quotationService.CreateWithAutoDiscountAsync(dto);
            TempData["Success"] = $"智能报价 #{result.QuotationNo} 已生成,总折扣 ¥{result.DiscountAmount:N2}";
            return RedirectToAction(nameof(Details), new { id = result.Id });
        }
        catch (InvalidOperationException ex)
        {
            ViewBag.Customers = await _customerService.GetAllAsync();
            ViewBag.Parts = await _partService.GetAllAsync();
            ModelState.AddModelError("", ex.Message);
            return View(dto);
        }
    }

    /// <summary>
    /// AJAX: 根据 VIN 自动匹配适配配件(用于智能报价表单)
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> MatchVin(string vin)
    {
        if (string.IsNullOrWhiteSpace(vin)) return Json(new { matched = 0, parts = new List<object>() });
        var resultDto = await _vinService.QueryByVinAsync(vin);
        if (!resultDto.Found) return Json(new { matched = 0, parts = new List<object>(), description = resultDto.VehicleDescription });
        var result = resultDto.MatchedParts.Select(p => new {
            p.Id,
            p.PartNumber,
            p.Name,
            p.VehicleModel,
            p.UnitPrice
        }).ToList();
        return Json(new { matched = result.Count, parts = result, description = resultDto.VehicleDescription });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, Models.QuotationStatus status)
    {
        try
        {
            await _quotationService.UpdateStatusAsync(id, status);
            TempData["Success"] = $"报价单 #{id} 状态已更新为 {status}";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _quotationService.DeleteAsync(id);
            TempData["Success"] = $"报价单 #{id} 已删除";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}