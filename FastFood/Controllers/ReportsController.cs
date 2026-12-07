using ClosedXML.Excel;
using FastFood.Data;
using FastFoodMVC.Models;
using FastFoodMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FastFood.Controllers;

[Authorize(Roles = "Admin")]
public class ReportsController(ApplicationDbContext context) : Controller
{
    private async Task<ReportsViewModel> GetReportAsync()
    {
        var now = DateTime.UtcNow;
        var since = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var completed = context.Orders.AsNoTracking().Where(o => o.Status == "Completed");
        var orders = await completed.Where(o => o.CreatedAt >= since)
            .Select(o => new { o.Id, o.CreatedAt, Items = o.Items.Select(i => new { i.Quantity, i.UnitPrice, Name = i.FoodItem!.Name }).ToList() })
            .ToListAsync();

        var vm = new ReportsViewModel
        {
            CompletedOrders = orders.Count,
            Revenue = orders.SelectMany(o => o.Items).Sum(i => i.Quantity * i.UnitPrice),
            ItemsSold = orders.SelectMany(o => o.Items).Sum(i => i.Quantity)
        };
        for (var date = since; date <= now; date = date.AddMonths(1))
        {
            var monthOrders = orders.Where(o => o.CreatedAt.Year == date.Year && o.CreatedAt.Month == date.Month).ToList();
            vm.MonthlySales.Add(new MonthlySalesRow
            {
                Month = date.ToString("MMM yyyy", new System.Globalization.CultureInfo("bg-BG")),
                Orders = monthOrders.Count,
                Revenue = monthOrders.SelectMany(o => o.Items).Sum(i => i.Quantity * i.UnitPrice)
            });
        }
        vm.TopProducts = orders.SelectMany(o => o.Items)
            .GroupBy(i => i.Name)
            .Select(g => new ProductSalesRow { Product = g.Key, Quantity = g.Sum(i => i.Quantity), Revenue = g.Sum(i => i.Quantity * i.UnitPrice) })
            .OrderByDescending(p => p.Quantity).Take(10).ToList();
        return vm;
    }

    public async Task<IActionResult> Index() => View(await GetReportAsync());

    public async Task<IActionResult> Excel()
    {
        var report = await GetReportAsync();
        using var workbook = new XLWorkbook();
        var monthly = workbook.Worksheets.Add("Продажби по месеци");
        monthly.Cell(1, 1).Value = "Месец"; monthly.Cell(1, 2).Value = "Завършени поръчки"; monthly.Cell(1, 3).Value = "Приходи";
        for (var i = 0; i < report.MonthlySales.Count; i++)
        {
            var row = i + 2; var item = report.MonthlySales[i];
            monthly.Cell(row, 1).Value = item.Month; monthly.Cell(row, 2).Value = item.Orders; monthly.Cell(row, 3).Value = item.Revenue;
        }
        monthly.Columns().AdjustToContents();
        var products = workbook.Worksheets.Add("Топ продукти");
        products.Cell(1, 1).Value = "Продукт"; products.Cell(1, 2).Value = "Продадени бройки"; products.Cell(1, 3).Value = "Приходи";
        for (var i = 0; i < report.TopProducts.Count; i++)
        {
            var row = i + 2; var item = report.TopProducts[i];
            products.Cell(row, 1).Value = item.Product; products.Cell(row, 2).Value = item.Quantity; products.Cell(row, 3).Value = item.Revenue;
        }
        products.Columns().AdjustToContents();
        using var stream = new MemoryStream(); workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "fastfood-report.xlsx");
    }

    public async Task<IActionResult> Pdf()
    {
        var report = await GetReportAsync();
        var bytes = Document.Create(document => document.Page(page =>
        {
            page.Margin(35); page.Size(PageSizes.A4); page.DefaultTextStyle(x => x.FontSize(10));
            page.Header().Text("FastFood — справка за последните 12 месеца").SemiBold().FontSize(18);
            page.Content().PaddingVertical(15).Column(column =>
            {
                column.Item().Text($"Завършени поръчки: {report.CompletedOrders}    Продадени бройки: {report.ItemsSold}    Приходи: {report.Revenue:F2} лв.");
                column.Item().PaddingTop(15).Text("Продажби по месеци").SemiBold().FontSize(14);
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(c => { c.RelativeColumn(2); c.RelativeColumn(); c.RelativeColumn(); });
                    table.Header(h => { h.Cell().Text("Месец"); h.Cell().Text("Поръчки"); h.Cell().Text("Приходи"); });
                    foreach (var row in report.MonthlySales) { table.Cell().Text(row.Month); table.Cell().Text(row.Orders.ToString()); table.Cell().Text($"{row.Revenue:F2} лв."); }
                });
                column.Item().PaddingTop(15).Text("Най-търсени продукти").SemiBold().FontSize(14);
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(c => { c.RelativeColumn(2); c.RelativeColumn(); c.RelativeColumn(); });
                    table.Header(h => { h.Cell().Text("Продукт"); h.Cell().Text("Бройки"); h.Cell().Text("Приходи"); });
                    foreach (var row in report.TopProducts) { table.Cell().Text(row.Product); table.Cell().Text(row.Quantity.ToString()); table.Cell().Text($"{row.Revenue:F2} лв."); }
                });
            });
            page.Footer().AlignCenter().Text(text => { text.Span("Генерирано на "); text.Span(DateTime.Now.ToString("dd.MM.yyyy HH:mm")); });
        })).GeneratePdf();
        return File(bytes, "application/pdf", "fastfood-report.pdf");
    }
}
