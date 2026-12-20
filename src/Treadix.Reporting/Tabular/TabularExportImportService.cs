using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;

namespace Treadix.Reporting.Tabular;

public sealed class TabularExportImportService
{
    public async Task ExportToCsvAsync<T>(string filePath, IEnumerable<T> rows, CancellationToken ct = default)
    {
        var config = new CsvConfiguration(new CultureInfo("tr-TR"))
        {
            Delimiter = ";",
            HasHeaderRecord = true
        };

        await using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        // UTF-8 BOM ensures Microsoft Excel on Windows opens Turkish characters cleanly
        await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        await using var csv = new CsvWriter(writer, config);
        await csv.WriteRecordsAsync(rows, ct);
    }

    public Task ExportToExcelAsync(string filePath, string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<object?>> rows, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add(sheetName);

            for (var col = 0; col < headers.Count; col++)
            {
                var cell = ws.Cell(1, col + 1);
                cell.Value = headers[col];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#EBEEF2");
            }

            var rowIdx = 2;
            foreach (var row in rows)
            {
                ct.ThrowIfCancellationRequested();
                for (var col = 0; col < row.Count; col++)
                {
                    ws.Cell(rowIdx, col + 1).Value = XLCellValue.FromObject(row[col]);
                }
                rowIdx++;
            }

            ws.Columns().AdjustToContents();
            workbook.SaveAs(filePath);
        }, ct);
    }

    public Task<IReadOnlyList<Dictionary<string, string>>> ReadExcelRowsAsync(string filePath, CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<Dictionary<string, string>>>(() =>
        {
            ct.ThrowIfCancellationRequested();
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(fs);
            var ws = workbook.Worksheets.First();
            var range = ws.RangeUsed();
            if (range is null) return [];

            var headerCells = range.FirstRow().Cells().Select(c => c.GetString().Trim()).ToList();
            var result = new List<Dictionary<string, string>>();

            foreach (var dataRow in range.RowsUsed().Skip(1))
            {
                ct.ThrowIfCancellationRequested();
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < headerCells.Count; i++)
                {
                    if (!string.IsNullOrEmpty(headerCells[i]))
                    {
                        dict[headerCells[i]] = dataRow.Cell(i + 1).GetString().Trim();
                    }
                }
                result.Add(dict);
            }

            return result;
        }, ct);
    }
}
