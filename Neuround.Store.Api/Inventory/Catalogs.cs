namespace Neuround.Store.Api.Inventory;

public interface ICatalogEntity { int Id { get; } }

public class Category : ICatalogEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int? ParentId { get; set; }
    public Category? Parent { get; set; }
    public bool IsActive { get; set; } = true;
}

public class MeasureUnit : ICatalogEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public class Product : ICatalogEntity
{
    public int Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Barcode { get; set; }
    public string? Description { get; set; }
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    public int UnitId { get; set; }
    public MeasureUnit Unit { get; set; } = null!;
    public decimal MinStock { get; set; }
    public bool TrackBatches { get; set; }
    /// <summary>Требует TrackBatches: срок хранится в партии.</summary>
    public bool TrackExpiry { get; set; }
    public bool TrackSerials { get; set; }
    public bool IsActive { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];
}

public class Batch
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string Number { get; set; } = "";
    public DateOnly? ManufacturedOn { get; set; }
    public DateOnly? ExpiresOn { get; set; }
}

public class SerialNumber
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int? BatchId { get; set; }
    public Batch? Batch { get; set; }
    public string Number { get; set; } = "";
}

public class Warehouse : ICatalogEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public List<StorageCell> Cells { get; set; } = [];
}

public class StorageCell : ICatalogEntity
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public string Code { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

[System.Text.Json.Serialization.JsonConverter(
    typeof(System.Text.Json.Serialization.JsonStringEnumConverter<CounterpartyType>))]
public enum CounterpartyType { Supplier, Customer, Both }

public class Counterparty : ICatalogEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public CounterpartyType Type { get; set; }
    public string? TaxId { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
}