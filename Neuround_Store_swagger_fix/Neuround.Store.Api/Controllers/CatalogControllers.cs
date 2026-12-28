using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Neuround.Store.Api.Authorization;
using Neuround.Store.Api.Contracts;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Inventory;
using Neuround.Store.Api.Services;

namespace Neuround.Store.Api.Controllers;

[Route("api/v1/categories")]
public sealed class CategoriesController(NeuroundStoreDbContext db, IAuditLogger audit)
    : CatalogController<Category, CategoryDto>(db, audit)
{
    protected override IQueryable<Category> Filter(IQueryable<Category> q, string? s, bool all)
        => q.Where(x => (all || x.IsActive) && (s == null || x.Name.Contains(s)));

    protected override CategoryDto ToDto(Category x)
        => new() { Id = x.Id, Name = x.Name, ParentId = x.ParentId, IsActive = x.IsActive };

    protected override void Apply(CategoryDto d, Category x)
        => (x.Name, x.ParentId, x.IsActive) = (d.Name.Trim(), d.ParentId, d.IsActive);

    protected override async Task<string?> ValidateAsync(CategoryDto d, Category? current, CancellationToken ct)
    {
        // Поднимаемся по родителям, чтобы не допустить цикл.
        var visited = new HashSet<int>();
        for (var parentId = d.ParentId; parentId is not null;)
        {
            if (parentId == current?.Id || !visited.Add(parentId.Value))
                return "Категория не может входить сама в себя.";

            var parent = await Db.Categories.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == parentId, ct);
            if (parent is null)
                return "Родительская категория не найдена.";

            parentId = parent.ParentId;
        }
        return null;
    }
}

[Route("api/v1/units")]
public sealed class MeasureUnitsController(NeuroundStoreDbContext db, IAuditLogger audit)
    : CatalogController<MeasureUnit, MeasureUnitDto>(db, audit)
{
    protected override IQueryable<MeasureUnit> Filter(IQueryable<MeasureUnit> q, string? s, bool all)
        => q.Where(x => s == null || x.Code.Contains(s) || x.Name.Contains(s));

    protected override MeasureUnitDto ToDto(MeasureUnit x)
        => new() { Id = x.Id, Code = x.Code, Name = x.Name };

    protected override void Apply(MeasureUnitDto d, MeasureUnit x)
        => (x.Code, x.Name) = (d.Code.Trim(), d.Name.Trim());
}

[Route("api/v1/products")]
public sealed class ProductsController(NeuroundStoreDbContext db, IAuditLogger audit)
    : CatalogController<Product, ProductDto>(db, audit)
{
    protected override IQueryable<Product> Filter(IQueryable<Product> q, string? s, bool all)
        => q.Where(x => (all || x.IsActive) &&
            (s == null || x.Name.Contains(s) || x.Sku.Contains(s) || x.Barcode == s));

    protected override ProductDto ToDto(Product x) => new()
    {
        Id = x.Id, Sku = x.Sku, Name = x.Name, Barcode = x.Barcode, Description = x.Description,
        CategoryId = x.CategoryId, UnitId = x.UnitId, MinStock = x.MinStock,
        TrackBatches = x.TrackBatches, TrackExpiry = x.TrackExpiry, TrackSerials = x.TrackSerials,
        IsActive = x.IsActive, RowVersion = x.RowVersion
    };

    protected override void Apply(ProductDto d, Product x)
    {
        // Защита от потери чужих изменений (только для существующих записей).
        if (x.Id != 0)
            Db.Entry(x).Property(p => p.RowVersion).OriginalValue = d.RowVersion!;

        x.Sku = d.Sku.Trim();
        x.Name = d.Name.Trim();
        x.Barcode = Clean(d.Barcode);
        x.Description = Clean(d.Description);
        x.CategoryId = d.CategoryId;
        x.UnitId = d.UnitId;
        x.MinStock = d.MinStock;
        x.TrackBatches = d.TrackBatches;
        x.TrackExpiry = d.TrackExpiry;
        x.TrackSerials = d.TrackSerials;
        x.IsActive = d.IsActive;
    }

    protected override async Task<string?> ValidateAsync(ProductDto d, Product? current, CancellationToken ct)
    {
        if (d.TrackExpiry && !d.TrackBatches)
            return "Учёт срока годности требует учёта партий.";
        if (!await Db.MeasureUnits.AnyAsync(x => x.Id == d.UnitId, ct))
            return "Единица измерения не найдена.";
        if (d.CategoryId is not null && !await Db.Categories.AnyAsync(x => x.Id == d.CategoryId, ct))
            return "Категория не найдена.";
        if (current is null)
            return null;
        if (d.RowVersion is not { Length: > 0 })
            return "Не передан RowVersion.";

        var accountingChanged = current.UnitId != d.UnitId ||
            current.TrackBatches != d.TrackBatches ||
            current.TrackExpiry != d.TrackExpiry ||
            current.TrackSerials != d.TrackSerials;

        // Строки черновиков тоже считаются: они заполнены по старым правилам.
        if (accountingChanged && await Db.Set<StockDocumentLine>().AnyAsync(x => x.ProductId == current.Id, ct))
            return "Товар уже есть в документах: единицу и способ учёта менять нельзя.";
        if (!d.IsActive && await Db.StockBalances.AnyAsync(x => x.ProductId == current.Id && x.Quantity > 0, ct))
            return "Нельзя отключить товар с остатком.";
        return null;
    }
}

[Route("api/v1/warehouses")]
public sealed class WarehousesController(NeuroundStoreDbContext db, IAuditLogger audit)
    : CatalogController<Warehouse, WarehouseDto>(db, audit)
{
    protected override IQueryable<Warehouse> Filter(IQueryable<Warehouse> q, string? s, bool all)
        => q.Where(x => (all || x.IsActive) && (s == null || x.Code.Contains(s) || x.Name.Contains(s)));

    protected override WarehouseDto ToDto(Warehouse x)
        => new() { Id = x.Id, Code = x.Code, Name = x.Name, Address = x.Address, IsActive = x.IsActive };

    protected override void Apply(WarehouseDto d, Warehouse x)
        => (x.Code, x.Name, x.Address, x.IsActive) =
            (d.Code.Trim(), d.Name.Trim(), Clean(d.Address), d.IsActive);

    protected override async Task<string?> ValidateAsync(WarehouseDto d, Warehouse? current, CancellationToken ct)
        => current is not null && !d.IsActive &&
           await Db.StockBalances.AnyAsync(x => x.WarehouseId == current.Id && x.Quantity > 0, ct)
            ? "Нельзя отключить склад с остатками."
            : null;

    [HttpGet("{warehouseId:int}/cells")]
    [PermissionAuthorize(InventoryPermissions.CatalogView)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<StorageCellDto>>> Cells(
        int warehouseId, [FromQuery] bool includeInactive = false, CancellationToken ct = default)
    {
        if (!await Db.Warehouses.AnyAsync(x => x.Id == warehouseId, ct))
            return NotFound();

        return await Db.StorageCells.AsNoTracking()
            .Where(x => x.WarehouseId == warehouseId && (includeInactive || x.IsActive))
            .OrderBy(x => x.Code)
            .Select(x => new StorageCellDto
                { Id = x.Id, WarehouseId = x.WarehouseId, Code = x.Code, IsActive = x.IsActive })
            .ToListAsync(ct);
    }
}

[Route("api/v1/storage-cells")]
public sealed class StorageCellsController(NeuroundStoreDbContext db, IAuditLogger audit)
    : CatalogController<StorageCell, StorageCellDto>(db, audit)
{
    protected override IQueryable<StorageCell> Filter(IQueryable<StorageCell> q, string? s, bool all)
        => q.Where(x => (all || x.IsActive) && (s == null || x.Code.Contains(s)));

    protected override StorageCellDto ToDto(StorageCell x)
        => new() { Id = x.Id, WarehouseId = x.WarehouseId, Code = x.Code, IsActive = x.IsActive };

    protected override void Apply(StorageCellDto d, StorageCell x)
        => (x.WarehouseId, x.Code, x.IsActive) = (d.WarehouseId, d.Code.Trim(), d.IsActive);

    protected override async Task<string?> ValidateAsync(StorageCellDto d, StorageCell? current, CancellationToken ct)
    {
        if (current is not null && current.WarehouseId != d.WarehouseId)
            return "Ячейку нельзя перенести на другой склад.";
        if (!await Db.Warehouses.AnyAsync(x => x.Id == d.WarehouseId, ct))
            return "Склад не найден.";
        if (current is not null && !d.IsActive &&
            await Db.StockBalances.AnyAsync(x => x.CellId == current.Id && x.Quantity > 0, ct))
            return "Нельзя отключить ячейку с остатками.";
        return null;
    }
}

[Route("api/v1/counterparties")]
public sealed class CounterpartiesController(NeuroundStoreDbContext db, IAuditLogger audit)
    : CatalogController<Counterparty, CounterpartyDto>(db, audit)
{
    protected override IQueryable<Counterparty> Filter(IQueryable<Counterparty> q, string? s, bool all)
        => q.Where(x => (all || x.IsActive) && (s == null || x.Name.Contains(s) || x.TaxId == s));

    protected override CounterpartyDto ToDto(Counterparty x) => new()
    {
        Id = x.Id, Name = x.Name, Type = x.Type, TaxId = x.TaxId,
        Phone = x.Phone, Email = x.Email, IsActive = x.IsActive
    };

    protected override void Apply(CounterpartyDto d, Counterparty x)
        => (x.Name, x.Type, x.TaxId, x.Phone, x.Email, x.IsActive) =
            (d.Name.Trim(), d.Type!.Value, Clean(d.TaxId), Clean(d.Phone), Clean(d.Email), d.IsActive);
}
