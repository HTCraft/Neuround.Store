namespace Neuround.Store.Web.Models;

public sealed record Paged<T>(int Total, int Page, int PageSize, List<T> Items);

public sealed record DocumentLine(int ProductId, decimal Quantity, decimal? BookQuantity,
    string? BatchNumber, string? ManufacturedOn, string? ExpiresOn, string? SerialNumber,
    int? CellId, int? TargetCellId, decimal? Price);

public sealed record Document(int Id, string Number, string Type, string Status, DateOnly DocumentDate,
    int WarehouseId, int? TargetWarehouseId, int? CounterpartyId, string? Comment,
    string RowVersion, List<DocumentLine> Lines);

public sealed record Balance(string Sku, string ProductName, string Warehouse, string? Cell,
    string? Batch, DateOnly? ExpiresOn, string? SerialNumber, decimal Quantity);

public sealed record Names(Dictionary<int, string> Products, Dictionary<int, string> Warehouses,
    Dictionary<int, string> Cells, Dictionary<int, string> Counterparties)
{
    public static string Get(Dictionary<int, string> source, int? id)
        => id is { } key ? source.GetValueOrDefault(key, $"#{key}") : "";
}

public sealed class LineForm
{
    public int? ProductId { get; set; }
    public string? Quantity { get; set; }
    public string? BatchNumber { get; set; }
    public string? ManufacturedOn { get; set; }
    public string? ExpiresOn { get; set; }
    public string? SerialNumber { get; set; }
    public int? CellId { get; set; }
    public int? TargetCellId { get; set; }
    public string? Price { get; set; }
}

public sealed class DocumentForm
{
    public string Type { get; set; } = "Receipt";
    public string? DocumentDate { get; set; }
    public int? WarehouseId { get; set; }
    public int? TargetWarehouseId { get; set; }
    public int? CounterpartyId { get; set; }
    public string? Comment { get; set; }
    public string? RowVersion { get; set; }
    public List<LineForm> Lines { get; set; } = [];
}

public sealed record DocumentEditPage(int? Id, DocumentForm Form, Names Names, string? Error);
public sealed record LineRow(string Index, LineForm Line, string Type, Names Names);
public sealed record DocumentListPage(Paged<Document> Data, Names Names, string? Type, string? Status);
public sealed record StockPage(Paged<Balance> Data, Names Names, int? WarehouseId, int? ProductId);

public static class DocumentKinds
{
    public static readonly string[] Types = ["Receipt", "Issue", "Transfer", "WriteOff", "Inventory"];
    public static readonly string[] Statuses = ["Draft", "Posted", "Cancelled"];
}
