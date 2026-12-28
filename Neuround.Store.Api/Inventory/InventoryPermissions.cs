namespace Neuround.Store.Api.Inventory;

public static class InventoryPermissions
{
    public const string CatalogView = "Catalog.View";
    public const string CatalogManage = "Catalog.Manage";
    public const string StockView = "Stock.View";
    public const string DocumentsView = "Documents.View";
    public const string DocumentsEdit = "Documents.Edit";
    public const string DocumentsPost = "Documents.Post";
    public const string DocumentsCancel = "Documents.Cancel";

    public static readonly string[] Auditor = [CatalogView, StockView, DocumentsView];
    public static readonly string[] Operator = [.. Auditor, DocumentsEdit];
    public static readonly string[] Manager =
        [.. Operator, CatalogManage, DocumentsPost, DocumentsCancel];
    public static readonly string[] Administrator = Manager;
}