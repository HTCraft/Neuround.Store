namespace Neuround.Store.Api.Inventory;

/// <summary>Записи можно только добавлять.</summary>
public interface IAppendOnly { }

public enum StockDocumentType { Receipt, Issue, Transfer, WriteOff, Inventory }

public enum StockDocumentStatus { Draft, Posted, Cancelled }

public class StockDocument
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public StockDocumentType Type { get; set; }
    public StockDocumentStatus Status { get; set; }
    public DateOnly DocumentDate { get; set; }
    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    /// <summary>Только для перемещения.</summary>
    public int? TargetWarehouseId { get; set; }
    public Warehouse? TargetWarehouse { get; set; }
    public int? CounterpartyId { get; set; }
    public Counterparty? Counterparty { get; set; }
    public string? Comment { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public Guid? PostedByUserId { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public Guid? CancelledByUserId { get; set; }

    public byte[] RowVersion { get; set; } = [];
    public List<StockDocumentLine> Lines { get; set; } = [];
}

public class StockDocumentLine
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public StockDocument Document { get; set; } = null!;
    public int LineNumber { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int? BatchId { get; set; }
    public Batch? Batch { get; set; }
    public int? SerialNumberId { get; set; }
    public SerialNumber? SerialNumber { get; set; }
    public int? CellId { get; set; }
    public StorageCell? Cell { get; set; }
    public int? TargetCellId { get; set; }
    public StorageCell? TargetCell { get; set; }
    /// <summary>Для инвентаризации это фактическое количество.</summary>
    public decimal Quantity { get; set; }
    /// <summary>Учётное количество, только для инвентаризации.</summary>
    public decimal? BookQuantity { get; set; }
    public decimal? Price { get; set; }
}

public class StockMovement : IAppendOnly
{
    public long Id { get; set; }
    public int DocumentId { get; set; }
    public StockDocument Document { get; set; } = null!;
    public int LineId { get; set; }
    public StockDocumentLine Line { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public int? CellId { get; set; }
    public StorageCell? Cell { get; set; }
    public int? BatchId { get; set; }
    public Batch? Batch { get; set; }
    public int? SerialNumberId { get; set; }
    public SerialNumber? SerialNumber { get; set; }
    /// <summary>Плюс — поступление, минус — выбытие.</summary>
    public decimal Quantity { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public Guid UserId { get; set; }
    /// <summary>Исходное движение, если это отмена.</summary>
    public long? ReversalOfId { get; set; }
    public StockMovement? ReversalOf { get; set; }
}

public class StockBalance
{
    public long Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;
    public int? CellId { get; set; }
    public StorageCell? Cell { get; set; }
    public int? BatchId { get; set; }
    public Batch? Batch { get; set; }
    public int? SerialNumberId { get; set; }
    public SerialNumber? SerialNumber { get; set; }
    public decimal Quantity { get; set; }
    public byte[] RowVersion { get; set; } = [];
}