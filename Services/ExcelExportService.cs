using ClosedXML.Excel;
using CurrencyCalculator.Models;

namespace CurrencyCalculator.Services;

public sealed class ExcelExportService
{
    public byte[] CreateWorkbook(IReadOnlyList<ExchangeRateDay> days)
    {
        using var workbook = new XLWorkbook();
        CreateEuroSheet(workbook, days);
        CreatePlnSheet(workbook, days);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void CreateEuroSheet(XLWorkbook workbook, IReadOnlyList<ExchangeRateDay> days)
    {
        var sheet = workbook.Worksheets.Add("Względem EUR");
        AddTitle(sheet, "Kursy ECB względem EUR", "1 EUR = wartość w danej walucie");
        AddHeaders(sheet, "Data", "Waluta", "Kurs za 1 EUR");

        var row = 5;
        foreach (var day in days.OrderBy(day => day.Date))
        {
            foreach (var rate in day.Rates.OrderBy(rate => rate.Key))
            {
                sheet.Cell(row, 1).Value = day.Date.ToDateTime(TimeOnly.MinValue);
                sheet.Cell(row, 2).Value = rate.Key;
                sheet.Cell(row, 3).Value = rate.Value;
                row++;
            }
        }

        FormatSheet(sheet, row - 1);
    }

    private static void CreatePlnSheet(XLWorkbook workbook, IReadOnlyList<ExchangeRateDay> days)
    {
        var sheet = workbook.Worksheets.Add("Względem PLN");
        AddTitle(sheet, "Kursy ECB przeliczone na PLN", "1 jednostka waluty = wartość w PLN");
        AddHeaders(sheet, "Data", "Waluta", "Kurs w PLN");

        var row = 5;
        foreach (var day in days.OrderBy(day => day.Date))
        {
            var plnRate = day.Rates["PLN"];
            foreach (var rate in day.Rates.OrderBy(rate => rate.Key))
            {
                sheet.Cell(row, 1).Value = day.Date.ToDateTime(TimeOnly.MinValue);
                sheet.Cell(row, 2).Value = rate.Key;
                sheet.Cell(row, 3).Value = plnRate / rate.Value;
                row++;
            }
        }

        FormatSheet(sheet, row - 1);
    }

    private static void AddTitle(IXLWorksheet sheet, string title, string subtitle)
    {
        sheet.Range("A1:C1").Merge().Value = title;
        sheet.Range("A1:C1").Style.Font.Bold = true;
        sheet.Range("A1:C1").Style.Font.FontSize = 16;
        sheet.Range("A1:C1").Style.Fill.BackgroundColor = XLColor.FromHtml("111B36");
        sheet.Range("A1:C1").Style.Font.FontColor = XLColor.White;
        sheet.Range("A2:C2").Merge().Value = subtitle;
        sheet.Range("A2:C2").Style.Font.Italic = true;
        sheet.Cell("A3").Value = "Źródło: Europejski Bank Centralny (ECB), eurofxref-hist-90d.xml";
        sheet.Range("A3:C3").Merge();
    }

    private static void AddHeaders(IXLWorksheet sheet, string date, string currency, string rate)
    {
        sheet.Cell(4, 1).Value = date;
        sheet.Cell(4, 2).Value = currency;
        sheet.Cell(4, 3).Value = rate;
        sheet.Range("A4:C4").Style.Font.Bold = true;
        sheet.Range("A4:C4").Style.Fill.BackgroundColor = XLColor.FromHtml("DCE6FF");
    }

    private static void FormatSheet(IXLWorksheet sheet, int lastRow)
    {
        sheet.Range($"A5:A{lastRow}").Style.DateFormat.Format = "yyyy-mm-dd";
        sheet.Range($"C5:C{lastRow}").Style.NumberFormat.Format = "0.0000";
        sheet.Range($"A4:C{lastRow}").SetAutoFilter();
        sheet.SheetView.FreezeRows(4);
        sheet.Columns().AdjustToContents();
        sheet.Column(3).Width = Math.Max(sheet.Column(3).Width, 18);
    }
}
