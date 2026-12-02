using System.Globalization;
using BagTrace.Web.Models.ViewModels;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace BagTrace.Web.Services;

public interface IReportExport
{
    byte[] Pdf(OperationsReport report);
    byte[] Excel(OperationsReport report);
}

public sealed class ReportExport : IReportExport
{
    private const string Title = "BagTrace cases and delivery revenue";

    public byte[] Pdf(OperationsReport report) => Document.Create(document => document.Page(page =>
    {
        page.Size(PageSizes.A4);
        page.Margin(32);
        page.DefaultTextStyle(s => s.FontSize(10));
        page.Header().PaddingBottom(12).Column(column =>
        {
            column.Item().Text(Title).FontSize(18).SemiBold();
            column.Item().Text(report.Filter.Period);
            column.Item().Text(Generated(report));
        });
        page.Content().Column(column =>
        {
            foreach (var section in Sections(report))
            {
                column.Item().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        foreach (var heading in section.Headers)
                            columns.RelativeColumn();
                    });
                    table.Header(header =>
                    {
                        header.Cell().ColumnSpan((uint)section.Headers.Length).PaddingVertical(4)
                            .Text(section.Title).FontSize(12).SemiBold();
                        foreach (var heading in section.Headers)
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(heading).SemiBold();
                    });
                    foreach (var row in section.Rows)
                        foreach (var value in row)
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                .Padding(4).Text(Format(value));
                    if (section.Rows.Length == 0)
                        table.Cell().ColumnSpan((uint)section.Headers.Length).Padding(4).Text("No records in this period.");
                });
            }

            column.Item().PaddingTop(10).Text(OperationsReport.CaseDefinition);
            column.Item().Text(OperationsReport.RecoveryDefinition);
            column.Item().Text(OperationsReport.RevenueDefinition);
        });
        page.Footer().AlignRight().Text(text =>
        {
            text.Span("Page ");
            text.CurrentPageNumber();
        });
    })).GeneratePdf();

    public byte[] Excel(OperationsReport report)
    {
        using var book = new XLWorkbook();
        foreach (var section in Sections(report))
        {
            var sheet = book.AddWorksheet(section.Title);
            sheet.Cell(1, 1).Value = Title;
            sheet.Cell(1, 1).Style.Font.Bold = true;
            sheet.Cell(2, 1).Value = report.Filter.Period;
            sheet.Cell(3, 1).Value = Generated(report);
            for (var col = 0; col < section.Headers.Length; col++)
                sheet.Cell(5, col + 1).Value = section.Headers[col];
            sheet.Row(5).Style.Font.Bold = true;
            sheet.SheetView.FreezeRows(5);
            for (var row = 0; row < section.Rows.Length; row++)
                for (var col = 0; col < section.Headers.Length; col++)
                {
                    var cell = sheet.Cell(row + 6, col + 1);
                    switch (section.Rows[row][col])
                    {
                        case int count:
                            cell.Value = count;
                            break;
                        case decimal amount:
                            cell.Value = amount;
                            cell.Style.NumberFormat.Format = "0.00";
                            break;
                        default:
                            cell.Value = Format(section.Rows[row][col]);
                            break;
                    }
                }
            if (section.Rows.Length == 0)
                sheet.Cell(6, 1).Value = "No records in this period.";
            sheet.Column(1).Width = 46;
            sheet.Columns(2, section.Headers.Length).Width = 22;
        }

        var notes = book.AddWorksheet("Definitions");
        notes.Cell(1, 1).Value = OperationsReport.CaseDefinition;
        notes.Cell(2, 1).Value = OperationsReport.RecoveryDefinition;
        notes.Cell(3, 1).Value = OperationsReport.RevenueDefinition;
        notes.Column(1).Width = 100;
        notes.Column(1).Style.Alignment.WrapText = true;
        notes.Rows(1, 3).Height = 36;
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }

    private static string Generated(OperationsReport report) => $"Generated {report.GeneratedUtc:yyyy-MM-dd HH:mm:ss} UTC";

    private static string Format(object value) => value is decimal amount
        ? amount.ToString("0.00", CultureInfo.InvariantCulture)
        : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

    private static IEnumerable<Section> Sections(OperationsReport r)
    {
        yield return new("Summary", ["Metric", "Value"],
        [
            ["Cases received", r.Cases],
            ["Cases with a candidate selection", r.Matched],
            ["Match rate", r.MatchRate is { } rate ? FormattableString.Invariant($"{rate:0.0}%") : "Unavailable"],
            ["Successful recoveries", r.Recoveries], ["Confirmed pickups", r.Pickups],
            ["Confirmed deliveries", r.Deliveries], ["Recoveries with valid timing", r.TimedRecoveries],
            ["Average recovery time", r.AverageHours is { } hours ? FormattableString.Invariant($"{hours:0.0} hours") : "Unavailable"]
        ]);
        yield return new("Delivery revenue", ["Currency", "Payments", "Amount"],
            r.Revenue.Select(x => new object[] { string.IsNullOrWhiteSpace(x.Currency) ? "Unknown" : x.Currency, x.Payments, x.Amount }).ToArray());
        yield return Counts("Cases per day", "Receipt date (UTC)", r.Daily);
        yield return Counts("Case status", "Status", r.Statuses);
        yield return Counts("Top flights", "Flight", r.Flights);
        yield return Counts("Top routes", "Route", r.Routes);
    }

    private static Section Counts(string title, string label, IEnumerable<ReportCount> counts) =>
        new(title, [label, "Cases"], counts.Select(x => new object[] { x.Label, x.Count }).ToArray());

    private sealed record Section(string Title, string[] Headers, object[][] Rows);
}
