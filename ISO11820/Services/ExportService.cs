using ISO11820.Config;
using ISO11820.Models;
using OfficeOpenXml;
using OfficeOpenXml.Drawing.Chart;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace ISO11820.Services;

public class ExportService
{
    private readonly AppSettings _settings;
    private readonly DbHelper _db;

    public ExportService(AppSettings settings, DbHelper db)
    {
        _settings = settings;
        _db = db;
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    public string ExportCsv(CurrentTestInfo test)
    {
        var src = Path.Combine(_settings.FileStorage.TestDataDirectory, test.ProductId, test.TestId, "sensor_data.csv");
        return src;
    }

    public string ExportExcel(CurrentTestInfo test, TemperatureSnapshot final, TestResultData result)
    {
        Directory.CreateDirectory(_settings.Report.OutputDirectory);
        var path = Path.Combine(_settings.Report.OutputDirectory, $"{test.TestId}_报告.xlsx");

        using var package = new ExcelPackage();
        var info = package.Workbook.Worksheets.Add("试验信息");
        info.Cells[1, 1].Value = "样品编号"; info.Cells[1, 2].Value = test.ProductId;
        info.Cells[2, 1].Value = "试验ID"; info.Cells[2, 2].Value = test.TestId;
        info.Cells[3, 1].Value = "操作员"; info.Cells[3, 2].Value = test.Operator;
        info.Cells[4, 1].Value = "试验前质量(g)"; info.Cells[4, 2].Value = test.PreWeight;
        info.Cells[5, 1].Value = "试验后质量(g)"; info.Cells[5, 2].Value = result.PostWeight;
        info.Cells[6, 1].Value = "失重率(%)"; info.Cells[6, 2].Value = test.PreWeight > 0 ? (test.PreWeight - result.PostWeight) / test.PreWeight * 100 : 0;
        info.Cells[7, 1].Value = "总时长(秒)"; info.Cells[7, 2].Value = test.TotalTestTime;
        info.Cells[8, 1].Value = "最终炉温1(°C)"; info.Cells[8, 2].Value = final.TF1;

        var csvPath = Path.Combine(_settings.FileStorage.TestDataDirectory, test.ProductId, test.TestId, "sensor_data.csv");
        var dataSheet = package.Workbook.Worksheets.Add("温度数据");
        if (File.Exists(csvPath))
        {
            var lines = File.ReadAllLines(csvPath);
            for (var i = 0; i < lines.Length; i++)
            {
                var cols = lines[i].Split(',');
                for (var j = 0; j < cols.Length; j++)
                    dataSheet.Cells[i + 1, j + 1].Value = cols[j];
            }

            if (lines.Length > 2)
            {
                var chartSheet = package.Workbook.Worksheets.Add("温度曲线");
                var chart = chartSheet.Drawings.AddChart("TempChart", eChartType.Line);
                chart.SetSize(800, 400);
                chart.Title.Text = "温度曲线";
                var endRow = lines.Length;
                var s1 = chart.Series.Add(dataSheet.Cells[2, 2, endRow, 2], dataSheet.Cells[2, 1, endRow, 1]);
                s1.Header = "炉温1";
                var s2 = chart.Series.Add(dataSheet.Cells[2, 3, endRow, 3], dataSheet.Cells[2, 1, endRow, 1]);
                s2.Header = "炉温2";
                var s3 = chart.Series.Add(dataSheet.Cells[2, 4, endRow, 4], dataSheet.Cells[2, 1, endRow, 1]);
                s3.Header = "表面温";
                var s4 = chart.Series.Add(dataSheet.Cells[2, 5, endRow, 5], dataSheet.Cells[2, 1, endRow, 1]);
                s4.Header = "中心温";
            }
        }

        package.SaveAs(new FileInfo(path));
        return path;
    }

    public string? ExportPdf(CurrentTestInfo test, TemperatureSnapshot final, TestResultData result)
    {
        if (!_settings.Report.EnablePdfExport) return null;

        Directory.CreateDirectory(_settings.Report.OutputDirectory);
        var path = Path.Combine(_settings.Report.OutputDirectory, $"{test.TestId}_报告.pdf");

        using var doc = new PdfDocument();
        var page = doc.AddPage();
        using var gfx = XGraphics.FromPdfPage(page);
        var fontTitle = new XFont("Arial", 16);
        var font = new XFont("Arial", 11);

        gfx.DrawString("ISO 11820 建筑材料不燃性试验报告", fontTitle, XBrushes.Black, new XPoint(40, 40));
        var y = 70.0;
        void Line(string label, string value)
        {
            gfx.DrawString($"{label}: {value}", font, XBrushes.Black, new XPoint(40, y));
            y += 20;
        }

        Line("样品编号", test.ProductId);
        Line("试验ID", test.TestId);
        Line("操作员", test.Operator);
        Line("试验时长", $"{test.TotalTestTime} 秒");
        Line("试验前质量", $"{test.PreWeight:F1} g");
        Line("试验后质量", $"{result.PostWeight:F1} g");

        var lostPer = test.PreWeight > 0 ? (test.PreWeight - result.PostWeight) / test.PreWeight * 100 : 0;
        var deltaTs = final.TS - test.AmbTemp;
        var passed = deltaTs <= 50 && lostPer <= 50 && result.FlameDuration < 5;
        Line("失重率", $"{lostPer:F2} %");
        Line("样品温升", $"{deltaTs:F1} °C");
        Line("判定结论", passed ? "通过" : "不通过");

        doc.Save(path);
        return path;
    }

    public string ExportHistoryExcel(IEnumerable<TestHistoryRow> rows)
    {
        Directory.CreateDirectory(_settings.Report.OutputDirectory);
        var path = Path.Combine(_settings.Report.OutputDirectory, $"历史记录_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        using var package = new ExcelPackage();
        var sheet = package.Workbook.Worksheets.Add("记录查询");
        sheet.Cells[1, 1].Value = "试验ID";
        sheet.Cells[1, 2].Value = "样品编号";
        sheet.Cells[1, 3].Value = "样品名称";
        sheet.Cells[1, 4].Value = "试验日期";
        sheet.Cells[1, 5].Value = "操作员";
        sheet.Cells[1, 6].Value = "时长(秒)";
        sheet.Cells[1, 7].Value = "失重率(%)";
        sheet.Cells[1, 8].Value = "温升(°C)";
        var row = 2;
        foreach (var r in rows)
        {
            sheet.Cells[row, 1].Value = r.TestId;
            sheet.Cells[row, 2].Value = r.ProductId;
            sheet.Cells[row, 3].Value = r.ProductName;
            sheet.Cells[row, 4].Value = r.TestDate.ToString("yyyy-MM-dd");
            sheet.Cells[row, 5].Value = r.Operator;
            sheet.Cells[row, 6].Value = r.TotalTestTime;
            sheet.Cells[row, 7].Value = r.LostWeightPer;
            sheet.Cells[row, 8].Value = r.DeltaTf;
            row++;
        }
        package.SaveAs(new FileInfo(path));
        return path;
    }
}
