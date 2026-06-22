using Microsoft.AspNetCore.Mvc;
using PartsMgmt.Services;

namespace PartsMgmt.Controllers;

public class SalesController : Controller
{
    private readonly ISalesOrderService _salesService;
    private readonly ICustomerService _customerService;
    private readonly IPartService _partService;
    private readonly ExcelExportService _excelExport;
    private readonly PdfExportService _pdfExport;

    public SalesController(ISalesOrderService salesService, ICustomerService customerService, IPartService partService, ExcelExportService excelExport, PdfExportService pdfExport)
    {
        _salesService = salesService;
        _customerService = customerService;
        _partService = partService;
        _excelExport = excelExport;
        _pdfExport = pdfExport;
    }

    public async Task<IActionResult> Index()
    {
        var orders = await _salesService.GetAllAsync();
        return View(orders);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var order = await _salesService.GetByIdAsync(id.Value);
        if (order == null) return NotFound();
        return View(order);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Customers = await _customerService.GetAllAsync();
        ViewBag.Parts = await _partService.GetAllAsync();
        return View(new CreateSalesOrderDto
        {
            Items = new List<CreateSalesOrderItemDto> { new() }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateSalesOrderDto dto, int[] PartIds, int[] Quantities, decimal[] UnitPrices)
    {
        dto.Items = new List<CreateSalesOrderItemDto>();
        if (PartIds != null)
        {
            for (int i = 0; i < PartIds.Length; i++)
            {
                if (PartIds[i] > 0 && Quantities[i] > 0)
                {
                    dto.Items.Add(new CreateSalesOrderItemDto
                    {
                        PartId = PartIds[i],
                        Quantity = Quantities[i],
                        UnitPrice = UnitPrices[i]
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
            var order = await _salesService.CreateAsync(dto);
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }
        catch (InvalidOperationException ex)
        {
            ViewBag.Customers = await _customerService.GetAllAsync();
            ViewBag.Parts = await _partService.GetAllAsync();
            ModelState.AddModelError("", ex.Message);
            return View(dto);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ship(int id)
    {
        try
        {
            await _salesService.ShipAsync(id);
            TempData["Success"] = $"销售单 #{id} 已出库,配件库存已扣减";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        try
        {
            await _salesService.ReturnAsync(id);
            TempData["Success"] = $"销售单 #{id} 已退货,配件库存已回滚";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>
    /// 编辑草稿销售单(只允许 Draft)
    /// </summary>
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var order = await _salesService.GetByIdAsync(id.Value);
        if (order == null) return NotFound();
        if (order.Status != PartsMgmt.Models.SalesOrderStatus.Draft)
        {
            TempData["Error"] = $"只有草稿订单可以编辑(当前:{order.StatusText})";
            return RedirectToAction(nameof(Details), new { id });
        }
        ViewBag.Customers = await _customerService.GetAllAsync();
        ViewBag.Parts = await _partService.GetAllAsync();
        ViewBag.OrderItems = order.Items;
        return View(new CreateSalesOrderDto
        {
            CustomerId = order.CustomerId,
            Remark = order.Remark,
            Items = new List<CreateSalesOrderItemDto>()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CreateSalesOrderDto dto, int[] PartIds, int[] Quantities, decimal[] UnitPrices)
    {
        dto.Items = new List<CreateSalesOrderItemDto>();
        if (PartIds != null)
        {
            for (int i = 0; i < PartIds.Length; i++)
            {
                if (PartIds[i] > 0 && Quantities[i] > 0)
                {
                    dto.Items.Add(new CreateSalesOrderItemDto
                    {
                        PartId = PartIds[i],
                        Quantity = Quantities[i],
                        UnitPrice = UnitPrices[i]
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
            await _salesService.UpdateDraftAsync(id, dto);
            TempData["Success"] = $"销售单 #{id} 已更新";
            return RedirectToAction(nameof(Details), new { id });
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
    /// 删除草稿销售单(只允许 Draft)
    /// </summary>
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var order = await _salesService.GetByIdAsync(id.Value);
        if (order == null) return NotFound();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _salesService.DeleteDraftAsync(id);
            TempData["Success"] = $"销售单 #{id} 已删除";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// 导出销售订单为 Excel(支持 ?start=YYYY-MM-DD&end=YYYY-MM-DD 时间筛选)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Export(DateTime? start, DateTime? end)
    {
        var orders = await _salesService.GetAllAsync();
        var bytes = _excelExport.ExportSalesOrders(orders, start, end);
        var fileName = $"销售订单_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    /// <summary>
    /// 导出销售订单为 PDF
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ExportPdf(DateTime? start, DateTime? end)
    {
        var orders = await _salesService.GetAllAsync();
        var bytes = _pdfExport.ExportSalesOrders(orders, start, end);
        var fileName = $"销售订单_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
        return File(bytes, "application/pdf", fileName);
    }
}
