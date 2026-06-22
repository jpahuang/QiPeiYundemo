using ClosedXML.Excel;
using PartsMgmt.Services;

namespace PartsMgmt.Services;

/// <summary>
/// Excel 导出服务(用 ClosedXML)
/// SaaS 标配 — 一键导出业务数据给老板 / 财务
/// </summary>
public class ExcelExportService
{
    /// <summary>
    /// 导出采购订单列表(支持时间范围筛选)
    /// </summary>
    public byte[] ExportPurchaseOrders(List<PurchaseOrderDto> orders, DateTime? start = null, DateTime? end = null)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("采购订单");

        // 标题行(粗体蓝底白字)
        var headers = new[] { "订单号", "供应商", "状态", "金额(¥)", "创建时间", "入库时间", "备注", "配件明细" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#206bc4");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        // 数据行
        int row = 2;
        decimal totalAmount = 0;
        foreach (var o in orders)
        {
            // 时间筛选
            if (start.HasValue && o.CreatedAt < start.Value) continue;
            if (end.HasValue && o.CreatedAt > end.Value) continue;

            ws.Cell(row, 1).Value = o.OrderNo;
            ws.Cell(row, 2).Value = o.SupplierName;
            ws.Cell(row, 3).Value = o.StatusText;
            ws.Cell(row, 4).Value = o.TotalAmount;
            ws.Cell(row, 4).Style.NumberFormat.Format = "¥#,##0.00";
            ws.Cell(row, 5).Value = o.CreatedAt;
            ws.Cell(row, 5).Style.NumberFormat.Format = "yyyy-MM-dd HH:mm";
            ws.Cell(row, 6).Value = o.ReceivedAt?.ToString("yyyy-MM-dd HH:mm") ?? "-";
            ws.Cell(row, 7).Value = o.Remark ?? "";
            // 配件明细(件号 x 数量)
            var details = string.Join("; ", o.Items.Select(i => $"{i.PartNumber}×{i.Quantity}"));
            ws.Cell(row, 8).Value = details;
            totalAmount += o.TotalAmount;
            row++;
        }

        // 合计行
        ws.Cell(row, 1).Value = "合计";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 4).Value = totalAmount;
        ws.Cell(row, 4).Style.NumberFormat.Format = "¥#,##0.00";
        ws.Cell(row, 4).Style.Font.Bold = true;
        ws.Cell(row, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#f8f9fa");

        // 自动列宽
        ws.Columns().AdjustToContents();
        // 冻结首行
        ws.SheetView.FreezeRows(1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// 导出销售订单列表(支持时间范围筛选)
    /// </summary>
    public byte[] ExportSalesOrders(List<SalesOrderDto> orders, DateTime? start = null, DateTime? end = null)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("销售订单");

        var headers = new[] { "订单号", "客户", "状态", "金额(¥)", "创建时间", "出库时间", "退货时间", "备注", "配件明细" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#2fb344");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        int row = 2;
        decimal totalAmount = 0;
        foreach (var o in orders)
        {
            if (start.HasValue && o.CreatedAt < start.Value) continue;
            if (end.HasValue && o.CreatedAt > end.Value) continue;

            ws.Cell(row, 1).Value = o.OrderNo;
            ws.Cell(row, 2).Value = o.CustomerName;
            ws.Cell(row, 3).Value = o.StatusText;
            ws.Cell(row, 4).Value = o.TotalAmount;
            ws.Cell(row, 4).Style.NumberFormat.Format = "¥#,##0.00";
            ws.Cell(row, 5).Value = o.CreatedAt;
            ws.Cell(row, 5).Style.NumberFormat.Format = "yyyy-MM-dd HH:mm";
            ws.Cell(row, 6).Value = o.ShippedAt?.ToString("yyyy-MM-dd HH:mm") ?? "-";
            ws.Cell(row, 7).Value = o.ReturnedAt?.ToString("yyyy-MM-dd HH:mm") ?? "-";
            ws.Cell(row, 8).Value = o.Remark ?? "";
            var details = string.Join("; ", o.Items.Select(i => $"{i.PartNumber}×{i.Quantity}@¥{i.UnitPrice:N2}"));
            ws.Cell(row, 9).Value = details;
            totalAmount += o.TotalAmount;
            row++;
        }

        ws.Cell(row, 1).Value = "合计";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 4).Value = totalAmount;
        ws.Cell(row, 4).Style.NumberFormat.Format = "¥#,##0.00";
        ws.Cell(row, 4).Style.Font.Bold = true;
        ws.Cell(row, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#f8f9fa");

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}