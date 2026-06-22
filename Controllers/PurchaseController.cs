using Microsoft.AspNetCore.Mvc;
using PartsMgmt.DTOs;
using PartsMgmt.Services;

namespace PartsMgmt.Controllers;

public class PurchaseController : Controller
{
    private readonly IPurchaseOrderService _purchaseService;
    private readonly ISupplierService _supplierService;
    private readonly IPartService _partService;
    private readonly ExcelExportService _excelExport;
    private readonly PdfExportService _pdfExport;

    public PurchaseController(IPurchaseOrderService purchaseService, ISupplierService supplierService, IPartService partService, ExcelExportService excelExport, PdfExportService pdfExport)
    {
        _purchaseService = purchaseService;
        _supplierService = supplierService;
        _partService = partService;
        _excelExport = excelExport;
        _pdfExport = pdfExport;
    }

    // GET: /Purchase
    public async Task<IActionResult> Index()
    {
        var orders = await _purchaseService.GetAllAsync();
        return View(orders);
    }

    // GET: /Purchase/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var order = await _purchaseService.GetByIdAsync(id.Value);
        if (order == null) return NotFound();
        return View(order);
    }

    // GET: /Purchase/Create
    public async Task<IActionResult> Create()
    {
        ViewBag.Suppliers = await _supplierService.GetAllAsync();
        ViewBag.Parts = await _partService.GetAllAsync();
        var dto = new CreatePurchaseOrderDto
        {
            Items = new List<CreatePurchaseOrderItemDto>
            {
                new()  // 默认 1 个空 item 行
            }
        };
        return View(dto);
    }

    // POST: /Purchase/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePurchaseOrderDto dto, int[] PartIds, int[] Quantities, decimal[] UnitPrices)
    {
        // 从 form collection 里拿动态行(配件/数量/单价)
        dto.Items = new List<CreatePurchaseOrderItemDto>();
        if (PartIds != null)
        {
            for (int i = 0; i < PartIds.Length; i++)
            {
                if (PartIds[i] > 0 && Quantities[i] > 0)
                {
                    dto.Items.Add(new CreatePurchaseOrderItemDto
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
            ViewBag.Suppliers = await _supplierService.GetAllAsync();
            ViewBag.Parts = await _partService.GetAllAsync();
            ModelState.AddModelError("", "至少添加 1 个有效的配件行");
            return View(dto);
        }

        try
        {
            var order = await _purchaseService.CreateAsync(dto);
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }
        catch (InvalidOperationException ex)
        {
            ViewBag.Suppliers = await _supplierService.GetAllAsync();
            ViewBag.Parts = await _partService.GetAllAsync();
            ModelState.AddModelError("", ex.Message);
            return View(dto);
        }
    }

    // POST: /Purchase/Receive/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(int id)
    {
        try
        {
            await _purchaseService.ReceiveAsync(id);
            TempData["Success"] = $"采购单 #{id} 已入库,配件库存已增加";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>
    /// 导出采购订单为 Excel(支持 ?start=YYYY-MM-DD&end=YYYY-MM-DD 时间筛选)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Export(DateTime? start, DateTime? end)
    {
        var orders = await _purchaseService.GetAllAsync();
        var bytes = _excelExport.ExportPurchaseOrders(orders, start, end);
        var fileName = $"采购订单_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    /// <summary>
    /// 导出采购订单为 PDF(QuestPDF + 中文字体)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ExportPdf(DateTime? start, DateTime? end)
    {
        var orders = await _purchaseService.GetAllAsync();
        var bytes = _pdfExport.ExportPurchaseOrders(orders, start, end);
        var fileName = $"采购订单_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
        return File(bytes, "application/pdf", fileName);
    }

    /// <summary>
    /// 采购退货(已入库 → 已退货,库存 -N)
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        try
        {
            await _purchaseService.ReturnAsync(id);
            TempData["Success"] = $"采购单 #{id} 已退货,配件库存已扣减";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>
    /// 编辑草稿(只允许 Draft 状态)
    /// </summary>
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var order = await _purchaseService.GetByIdAsync(id.Value);
        if (order == null) return NotFound();
        if (order.Status != PartsMgmt.Models.PurchaseOrderStatus.Draft)
        {
            TempData["Error"] = $"只有草稿订单可以编辑(当前:{order.StatusText})";
            return RedirectToAction(nameof(Details), new { id });
        }
        ViewBag.Suppliers = await _supplierService.GetAllAsync();
        ViewBag.Parts = await _partService.GetAllAsync();
        ViewBag.OrderItems = order.Items;
        return View(new CreatePurchaseOrderDto
        {
            SupplierId = order.SupplierId,
            Remark = order.Remark,
            Items = new List<CreatePurchaseOrderItemDto>()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CreatePurchaseOrderDto dto, int[] PartIds, int[] Quantities, decimal[] UnitPrices)
    {
        dto.Items = new List<CreatePurchaseOrderItemDto>();
        if (PartIds != null)
        {
            for (int i = 0; i < PartIds.Length; i++)
            {
                if (PartIds[i] > 0 && Quantities[i] > 0)
                {
                    dto.Items.Add(new CreatePurchaseOrderItemDto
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
            ViewBag.Suppliers = await _supplierService.GetAllAsync();
            ViewBag.Parts = await _partService.GetAllAsync();
            ModelState.AddModelError("", "至少添加 1 个有效的配件行");
            return View(dto);
        }

        try
        {
            await _purchaseService.UpdateDraftAsync(id, dto);
            TempData["Success"] = $"采购单 #{id} 已更新";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (InvalidOperationException ex)
        {
            ViewBag.Suppliers = await _supplierService.GetAllAsync();
            ViewBag.Parts = await _partService.GetAllAsync();
            ModelState.AddModelError("", ex.Message);
            return View(dto);
        }
    }

    /// <summary>
    /// 删除草稿(只允许 Draft 状态)
    /// </summary>
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var order = await _purchaseService.GetByIdAsync(id.Value);
        if (order == null) return NotFound();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _purchaseService.DeleteDraftAsync(id);
            TempData["Success"] = $"采购单 #{id} 已删除";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        return RedirectToAction(nameof(Index));
    }
}
