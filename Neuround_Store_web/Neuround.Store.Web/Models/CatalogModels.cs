using System.Text.Json.Nodes;

namespace Neuround.Store.Web.Models;

public sealed record Field(string Name, string Label, string Type = "text",
    bool Required = false, int? Max = null, string? Lookup = null, bool InList = false);

public sealed record Catalog(string Key, string Title, string Icon, Field[] Fields);

public sealed record ListPage(Catalog Catalog, List<JsonObject> Items,
    Dictionary<string, Dictionary<int, string>> Lookups,
    int Total, int Page, int PageSize, string? Search, bool IncludeInactive);

public sealed record EditPage(Catalog Catalog, int? Id, Dictionary<string, string?> Values,
    Dictionary<string, Dictionary<int, string>> Lookups, string? Error);

public static class Catalogs
{
    public static readonly string[] CounterpartyTypes = ["Supplier", "Customer", "Both"];

    private static Field Name(int max) => new("name", "Name", Required: true, Max: max, InList: true);
    private static Field Code(int max) => new("code", "Code", Required: true, Max: max, InList: true);
    private static readonly Field Active = new("isActive", "Active", "bool", InList: true);

    // Ключ совпадает с сегментом маршрута API.
    public static readonly Catalog[] All =
    [
        new("products", "Products", "bi-box-seam",
        [
            new("sku", "Sku", Required: true, Max: 64, InList: true), Name(300),
            new("barcode", "Barcode", Max: 64, InList: true),
            new("categoryId", "Category", "lookup", Lookup: "categories", InList: true),
            new("unitId", "Unit", "lookup", Required: true, Lookup: "units", InList: true),
            new("minStock", "MinStock", "number", Required: true),
            new("description", "Description", "textarea", Max: 2000),
            new("trackBatches", "TrackBatches", "bool"),
            new("trackExpiry", "TrackExpiry", "bool"),
            new("trackSerials", "TrackSerials", "bool"), Active
        ]),
        new("warehouses", "Warehouses", "bi-building",
            [Code(32), Name(200), new("address", "Address", Max: 500, InList: true), Active]),
        new("storage-cells", "StorageCells", "bi-grid-3x3-gap",
            [new("warehouseId", "Warehouse", "lookup", Required: true, Lookup: "warehouses", InList: true),
             Code(50), Active]),
        new("counterparties", "Counterparties", "bi-person-vcard",
        [
            Name(300), new("type", "Type", "enum", Required: true, InList: true),
            new("taxId", "TaxId", Max: 32, InList: true), new("phone", "Phone", Max: 32, InList: true),
            new("email", "Email", "email", Max: 254), Active
        ]),
        new("categories", "Categories", "bi-tags",
            [Name(200), new("parentId", "ParentCategory", "lookup", Lookup: "categories", InList: true), Active]),
        new("units", "Units", "bi-rulers", [Code(20), Name(100)])
    ];

    public static Catalog? Find(string key) => All.FirstOrDefault(x => x.Key == key);
}
