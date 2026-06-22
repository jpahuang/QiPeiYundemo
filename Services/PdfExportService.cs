using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace PartsMgmt.Services;

/// <summary>
/// PDF 报表导出(用 PdfSharpCore + 系统字体支持中文)
/// </summary>
public class PdfExportService
{
    // Windows 系统自带中文字体(优先顺序)
    private static readonly string[] ChineseFonts =
    {
        "Microsoft YaHei UI",
        "Microsoft YaHei",
        "SimSun",
        "SimHei",
        "DengXian",
        "PingFang SC"
    };

    private static string GetChineseFont()
    {
        // 简单返回第一个(Windows 默认有 Microsoft YaHei UI)
        return ChineseFonts[0];
    }

    public byte[] ExportPurchaseOrders(List<PurchaseOrderDto> orders, DateTime? start = null, DateTime? end = null)
    {
        var filtered = orders.AsEnumerable();
        if (start.HasValue) filtered = filtered.Where(o => o.CreatedAt >= start.Value);
        if (end.HasValue) filtered = filtered.Where(o => o.CreatedAt <= end.Value);
        var list = filtered.ToList();

        var document = new PdfDocument();
        document.Info.Title = "采购订单报表";
        document.Info.Author = "PartsMgmt";
        document.Info.Subject = $"共 {list.Count} 单 · {DateTime.Now:yyyy-MM-dd HH:mm}";

        var page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.A4;
        var gfx = XGraphics.FromPdfPage(page);

        var titleFont = new XFont(GetChineseFont(), 18, XFontStyle.Bold);
        var normalFont = new XFont(GetChineseFont(), 10, XFontStyle.Regular);
        var boldFont = new XFont(GetChineseFont(), 10, XFontStyle.Bold);

        double y = 40;
        double leftMargin = 40;
        double pageWidth = page.Width - 80;

        gfx.DrawString("采购订单报表", titleFont, XBrushes.DodgerBlue, new XRect(leftMargin, y, pageWidth, 30), XStringFormats.TopLeft);
        y += 30;

        gfx.DrawString($"生成时间: {DateTime.Now:yyyy-MM-dd HH:mm} · 共 {list.Count} 单", normalFont, XBrushes.Gray,
            new XRect(leftMargin, y, pageWidth, 20), XStringFormats.TopLeft);
        y += 30;

        if (list.Count == 0)
        {
            gfx.DrawString("暂无数据", normalFont, XBrushes.Gray, new XRect(leftMargin, y, pageWidth, 20), XStringFormats.TopLeft);
        }
        else
        {
            // 表头
            var colWidths = new[] { 110.0, 90.0, 60.0, 70.0, 110.0 };
            var headers = new[] { "订单号", "供应商", "状态", "金额(¥)", "入库时间" };
            DrawTableRow(gfx, boldFont, headers, colWidths, leftMargin, y, XBrushes.White, XBrushes.DodgerBlue);
            y += 24;

            decimal total = 0;
            int rowIndex = 0;
            foreach (var o in list)
            {
                if (y > page.Height - 60)
                {
                    // 新页
                    page = document.AddPage();
                    page.Size = PdfSharpCore.PageSize.A4;
                    gfx = XGraphics.FromPdfPage(page);
                    y = 40;
                    DrawTableRow(gfx, boldFont, headers, colWidths, leftMargin, y, XBrushes.White, XBrushes.DodgerBlue);
                    y += 24;
                }

                var rowBg = rowIndex % 2 == 0 ? XBrushes.White : XBrushes.LightGray;
                var cells = new[]
                {
                    o.OrderNo, o.SupplierName, o.StatusText,
                    $"¥{o.TotalAmount:N2}",
                    o.ReceivedAt?.ToString("yyyy-MM-dd HH:mm") ?? "-"
                };
                DrawTableRow(gfx, normalFont, cells, colWidths, leftMargin, y, XBrushes.Black, rowBg);
                y += 20;
                total += o.TotalAmount;
                rowIndex++;
            }

            // 合计行
            if (y > page.Height - 60)
            {
                page = document.AddPage();
                gfx = XGraphics.FromPdfPage(page);
                y = 40;
            }
            var sumCells = new[] { "合计", "", "", $"¥{total:N2}", "" };
            DrawTableRow(gfx, boldFont, sumCells, colWidths, leftMargin, y, XBrushes.Black, XBrushes.LightYellow);
        }

        // 页脚
        DrawFooter(gfx, normalFont, page, document);

        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }

    public byte[] ExportSalesOrders(List<SalesOrderDto> orders, DateTime? start = null, DateTime? end = null)
    {
        var filtered = orders.AsEnumerable();
        if (start.HasValue) filtered = filtered.Where(o => o.CreatedAt >= start.Value);
        if (end.HasValue) filtered = filtered.Where(o => o.CreatedAt <= end.Value);
        var list = filtered.ToList();

        var document = new PdfDocument();
        document.Info.Title = "销售订单报表";
        document.Info.Author = "PartsMgmt";
        document.Info.Subject = $"共 {list.Count} 单 · {DateTime.Now:yyyy-MM-dd HH:mm}";

        var page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.A4;
        var gfx = XGraphics.FromPdfPage(page);

        var titleFont = new XFont(GetChineseFont(), 18, XFontStyle.Bold);
        var normalFont = new XFont(GetChineseFont(), 10, XFontStyle.Regular);
        var boldFont = new XFont(GetChineseFont(), 10, XFontStyle.Bold);

        double y = 40;
        double leftMargin = 40;
        double pageWidth = page.Width - 80;

        gfx.DrawString("销售订单报表", titleFont, XBrushes.SeaGreen, new XRect(leftMargin, y, pageWidth, 30), XStringFormats.TopLeft);
        y += 30;

        gfx.DrawString($"生成时间: {DateTime.Now:yyyy-MM-dd HH:mm} · 共 {list.Count} 单", normalFont, XBrushes.Gray,
            new XRect(leftMargin, y, pageWidth, 20), XStringFormats.TopLeft);
        y += 30;

        if (list.Count == 0)
        {
            gfx.DrawString("暂无数据", normalFont, XBrushes.Gray, new XRect(leftMargin, y, pageWidth, 20), XStringFormats.TopLeft);
        }
        else
        {
            var colWidths = new[] { 110.0, 90.0, 60.0, 70.0, 110.0 };
            var headers = new[] { "订单号", "客户", "状态", "金额(¥)", "出库时间" };
            DrawTableRow(gfx, boldFont, headers, colWidths, leftMargin, y, XBrushes.White, XBrushes.SeaGreen);
            y += 24;

            decimal total = 0;
            int rowIndex = 0;
            foreach (var o in list)
            {
                if (y > page.Height - 60)
                {
                    page = document.AddPage();
                    gfx = XGraphics.FromPdfPage(page);
                    y = 40;
                    DrawTableRow(gfx, boldFont, headers, colWidths, leftMargin, y, XBrushes.White, XBrushes.SeaGreen);
                    y += 24;
                }

                var rowBg = rowIndex % 2 == 0 ? XBrushes.White : XBrushes.LightGray;
                var cells = new[]
                {
                    o.OrderNo, o.CustomerName, o.StatusText,
                    $"¥{o.TotalAmount:N2}",
                    o.ShippedAt?.ToString("yyyy-MM-dd HH:mm") ?? "-"
                };
                DrawTableRow(gfx, normalFont, cells, colWidths, leftMargin, y, XBrushes.Black, rowBg);
                y += 20;
                total += o.TotalAmount;
                rowIndex++;
            }

            if (y > page.Height - 60)
            {
                page = document.AddPage();
                gfx = XGraphics.FromPdfPage(page);
                y = 40;
            }
            var sumCells = new[] { "合计", "", "", $"¥{total:N2}", "" };
            DrawTableRow(gfx, boldFont, sumCells, colWidths, leftMargin, y, XBrushes.Black, XBrushes.LightYellow);
        }

        DrawFooter(gfx, normalFont, page, document);

        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }

    private static void DrawTableRow(XGraphics gfx, XFont font, string[] cells, double[] colWidths, double x, double y, XBrush textBrush, XBrush bgBrush)
    {
        double totalWidth = colWidths.Sum();
        double rowHeight = 20;

        // 背景
        gfx.DrawRectangle(bgBrush, x, y, totalWidth, rowHeight);

        // 文本
        double cellX = x;
        for (int i = 0; i < cells.Length; i++)
        {
            gfx.DrawString(cells[i], font, textBrush,
                new XRect(cellX + 4, y + 3, colWidths[i] - 8, rowHeight - 4),
                XStringFormats.TopLeft);
            cellX += colWidths[i];
        }

        // 边框
        var pen = new XPen(XColors.LightGray, 0.5);
        gfx.DrawRectangle(pen, x, y, totalWidth, rowHeight);
    }

    private static void DrawFooter(XGraphics gfx, XFont font, PdfPage page, PdfDocument document)
    {
        var text = $"PartsMgmt · 共 {document.PageCount} 页 · {DateTime.Now:yyyy-MM-dd HH:mm}";
        gfx.DrawString(text, font, XBrushes.Gray,
            new XRect(0, page.Height - 30, page.Width, 20),
            new XStringFormat { Alignment = XStringAlignment.Center });
    }
}