using System.ComponentModel.DataAnnotations;
using Neuround.Store.Api.Inventory;

namespace Neuround.Store.Api.Contracts;

public sealed record PageResult<T>(int Total, int Page, int PageSize, IReadOnlyList<T> Items);

// Id в запросах игнорируется: идентификатор берётся из маршрута.
public sealed class CategoryDto
{
    public int Id { get; set; }
    [Required, StringLength(200)] public string Name { get; set; } = "";
    public int? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class MeasureUnitDto
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string Code { get; set; } = "";
    [Required, StringLength(100)] public string Name { get; set; } = "";
}

public sealed class ProductDto
{
    public int Id { get; set; }
    [Required, StringLength(64)] public string Sku { get; set; } = "";
    [Required, StringLength(300)] public string Name { get; set; } = "";
    [StringLength(64)] public string? Barcode { get; set; }
    [StringLength(2000)] public string? Description { get; set; }
    public int? CategoryId { get; set; }
    public int UnitId { get; set; }
    [Range(typeof(decimal), "0", "999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal MinStock { get; set; }
    public bool TrackBatches { get; set; }
    public bool TrackExpiry { get; set; }
    public bool TrackSerials { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Обязателен при изменении: берётся из последнего чтения.</summary>
    public byte[]? RowVersion { get; set; }
}

public sealed class WarehouseDto
{
    public int Id { get; set; }
    [Required, StringLength(32)] public string Code { get; set; } = "";
    [Required, StringLength(200)] public string Name { get; set; } = "";
    [StringLength(500)] public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class StorageCellDto
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }
    [Required, StringLength(50)] public string Code { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class CounterpartyDto
{
    public int Id { get; set; }
    [Required, StringLength(300)] public string Name { get; set; } = "";
    [Required, EnumDataType(typeof(CounterpartyType))] public CounterpartyType? Type { get; set; }
    [StringLength(32)] public string? TaxId { get; set; }
    [StringLength(32)] public string? Phone { get; set; }
    [EmailAddress, StringLength(254)] public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
}
