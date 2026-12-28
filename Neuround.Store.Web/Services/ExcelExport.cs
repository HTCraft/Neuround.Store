using ClosedXML.Excel;
using Microsoft.Extensions.Localization;
using Neuround.Store.Web.Models;

namespace Neuround.Store.Web.Services;

public sealed class ExcelExport(IStringLocalizer<SharedResource> localizer)
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private string L(string key) => localizer[key].Value;

    public byte[] Document(Document d, Names names)
    {
        var header = new List<(string, XLCellValue)>
        {
            ("Date", d.DocumentDate.ToDateTime(TimeOnly.MinValue)),
            ("Status", L(d.Status)),
            ("Warehouse", Names.Get(names.Warehouses, d.WarehouseId))
        };
        if (d.TargetWarehouseId is not null)
            header.Add(("TargetWarehouse", Names.Get(names.Warehouses, d.TargetWarehouseId)));
        if (d.CounterpartyId is not null)
            header.Add(("Counterparty", Names.Get(names.Counterparties, d.CounterpartyId)));
        if (!string.IsNullOrEmpty(d.Comment))
            header.Add(("Comment", d.Comment));

        var inventory = d.Type == "Inventory";
        string[] columns =
        [
            "Product", "Batch", "ExpiresOn", "SerialNumber", "Cell", "TargetCell",
            inventory ? "ActualQuantity" : "Quantity", inventory ? "BookQuantity" : "Price",
            inventory ? "Difference" : "Amount"
        ];

        var rows = d.Lines.Select(x => new XLCellValue[]
        {
            Names.Get(names.Products, x.ProductId),
            x.BatchNumber ?? (d.Type is "Issue" or "Transfer" or "WriteOff" ? L("AutoFefo") : ""),
            DateOnly.TryParse(x.ExpiresOn, out var expires)
                ? expires.ToDateTime(TimeOnly.MinValue) : Blank.Value,
            x.SerialNumber ?? "",
            Names.Get(names.Cells, x.CellId),
            Names.Get(names.Cells, x.TargetCellId),
            x.Quantity,
            Number(inventory ? x.BookQuantity : x.Price),
            Number(inventory ? x.Quantity - x.BookQuantity : x.Quantity * x.Price)
        });

        return Build($"{L(d.Type)} {d.Number}", header, columns, rows, signatures: true);
    }

    public byte[] Journal(List<Document> documents, Names names)
        => Build(L("Documents"), [], ["Number", "Date", "Type", "Status", "Warehouse", "Counterparty", "Comment"],
            documents.Select(d => new XLCellValue[]
            {
                d.Number, d.DocumentDate.ToDateTime(TimeOnly.MinValue), L(d.Type), L(d.Status),
                Names.Get(names.Warehouses, d.WarehouseId),
                Names.Get(names.Counterparties, d.CounterpartyId), d.Comment ?? ""
            }));

    public byte[] Stock(List<Balance> balances)
        => Build(L("Stock"), [],
            ["Sku", "Product", "Warehouse", "Cell", "Batch", "ExpiresOn", "SerialNumber", "Quantity"],
            balances.Select(x => new XLCellValue[]
            {
                x.Sku, x.ProductName, x.Warehouse, x.Cell ?? "", x.Batch ?? "",
                x.ExpiresOn is { } e ? e.ToDateTime(TimeOnly.MinValue) : Blank.Value,
                x.SerialNumber ?? "", x.Quantity
            }));

    private static XLCellValue Number(decimal? value) => value is { } v ? v : Blank.Value;

    // Строки записываются как значения, а не формулы.
    private byte[] Build(string title, List<(string Key, XLCellValue Value)> header, string[] columns,
        IEnumerable<XLCellValue[]> rows, bool signatures = false)
    {
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add("Report");
        sheet.Cell(1, 1).Value = title;
        sheet.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);

        var row = 3;
        foreach (var (key, value) in header)
        {
            sheet.Cell(row, 1).Value = L(key);
            sheet.Cell(row, 2).Value = value;
            sheet.Cell(row++, 2).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
        }
        row++;

        for (var i = 0; i < columns.Length; i++)
            sheet.Cell(row, i + 1).Value = L(columns[i]);
        var head = sheet.Range(row, 1, row, columns.Length);
        head.Style.Font.SetBold();
        head.Style.Fill.SetBackgroundColor(XLColor.LightGray);
        var first = row++;

        foreach (var values in rows)
        {
            for (var i = 0; i < values.Length; i++)
                sheet.Cell(row, i + 1).Value = values[i];
            row++;
        }

        var table = sheet.Range(first, 1, row - 1, columns.Length);
        table.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin);
        table.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);

        if (signatures)
        {
            sheet.Cell(row + 2, 1).Value = $"{L("ReleasedBy")}: ____________________";
            sheet.Cell(row + 4, 1).Value = $"{L("ReceivedBy")}: ____________________";
        }

        sheet.Columns().AdjustToContents(first, Math.Max(first, row - 1));
        sheet.Column(1).Width = Math.Max(sheet.Column(1).Width, 24);
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.FitToPages(1, 0);

        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }
}
