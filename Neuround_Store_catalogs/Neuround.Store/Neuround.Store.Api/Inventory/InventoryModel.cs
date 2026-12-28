using Microsoft.EntityFrameworkCore;

namespace Neuround.Store.Api.Inventory;

public static class InventoryModel
{
    public static void ConfigureInventory(this ModelBuilder model)
    {
        model.Entity<Category>(e =>
        {
            e.ToTable("Categories");
            e.Property(x => x.Name).HasMaxLength(200);
        });

        model.Entity<MeasureUnit>(e =>
        {
            e.ToTable("MeasureUnits");
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(100);
            e.HasIndex(x => x.Code).IsUnique();
        });

        model.Entity<Product>(e =>
        {
            e.ToTable("Products", t => t.HasCheckConstraint(
                "CK_Products_Expiry", "[TrackExpiry] = 0 OR [TrackBatches] = 1"));
            e.Property(x => x.Sku).HasMaxLength(64);
            e.Property(x => x.Name).HasMaxLength(300);
            e.Property(x => x.Barcode).HasMaxLength(64);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.MinStock).HasPrecision(18, 3);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Sku).IsUnique();
            e.HasIndex(x => x.Barcode).IsUnique();
        });

        model.Entity<Batch>(e =>
        {
            e.ToTable("Batches");
            e.Property(x => x.Number).HasMaxLength(100);
            e.HasIndex(x => new { x.ProductId, x.Number }).IsUnique();
            e.HasIndex(x => x.ExpiresOn);
        });

        model.Entity<SerialNumber>(e =>
        {
            e.ToTable("SerialNumbers");
            e.Property(x => x.Number).HasMaxLength(100);
            e.HasIndex(x => new { x.ProductId, x.Number }).IsUnique();
        });

        model.Entity<Warehouse>(e =>
        {
            e.ToTable("Warehouses");
            e.Property(x => x.Code).HasMaxLength(32);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Address).HasMaxLength(500);
            e.HasIndex(x => x.Code).IsUnique();
        });

        model.Entity<StorageCell>(e =>
        {
            e.ToTable("StorageCells");
            e.Property(x => x.Code).HasMaxLength(50);
            e.HasIndex(x => new { x.WarehouseId, x.Code }).IsUnique();
        });

        model.Entity<Counterparty>(e =>
        {
            e.ToTable("Counterparties");
            e.Property(x => x.Name).HasMaxLength(300);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.TaxId).HasMaxLength(32);
            e.Property(x => x.Phone).HasMaxLength(32);
            e.Property(x => x.Email).HasMaxLength(254);
            e.HasIndex(x => x.Name);
        });

        model.Entity<StockDocument>(e =>
        {
            e.ToTable("StockDocuments");
            e.Property(x => x.Number).HasMaxLength(32);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => new { x.Status, x.DocumentDate });
        });

        model.Entity<StockDocumentLine>(e =>
        {
            e.ToTable("StockDocumentLines", t =>
            {
                t.HasCheckConstraint("CK_StockDocumentLines_Quantity", "[Quantity] >= 0");
                t.HasCheckConstraint("CK_StockDocumentLines_Serial",
                    "[SerialNumberId] IS NULL OR [Quantity] IN (0, 1)");
            });
            e.Property(x => x.Quantity).HasPrecision(18, 3);
            e.Property(x => x.BookQuantity).HasPrecision(18, 3);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.HasIndex(x => new { x.DocumentId, x.LineNumber }).IsUnique();
        });

        model.Entity<StockMovement>(e =>
        {
            e.ToTable("StockMovements", t =>
            {
                // Без HasTrigger EF не сможет вставлять строки в таблицу с триггером.
                t.HasTrigger("TR_StockMovements_AppendOnly");
                t.HasCheckConstraint("CK_StockMovements_Quantity", "[Quantity] <> 0");
            });
            e.Property(x => x.Quantity).HasPrecision(18, 3);
            e.HasIndex(x => new { x.ProductId, x.OccurredAtUtc });
            // Одно движение можно отменить только один раз.
            e.HasIndex(x => x.ReversalOfId).IsUnique();
        });

        model.Entity<StockBalance>(e =>
        {
            e.ToTable("StockBalances", t =>
            {
                t.HasCheckConstraint("CK_StockBalances_Quantity", "[Quantity] >= 0");
                t.HasCheckConstraint("CK_StockBalances_Serial",
                    "[SerialNumberId] IS NULL OR [Quantity] IN (0, 1)");
            });
            e.Property(x => x.Quantity).HasPrecision(18, 3);
            e.Property(x => x.RowVersion).IsRowVersion();
            // HasFilter(null): уникальность действует и для пустых ячеек и партий.
            e.HasIndex(x => new
            { x.ProductId, x.WarehouseId, x.CellId, x.BatchId, x.SerialNumberId })
                .IsUnique()
                .HasFilter(null)
                .HasDatabaseName("UX_StockBalances_Key");
            // Серийный номер не может находиться в двух местах.
            e.HasIndex(x => x.SerialNumberId)
                .IsUnique()
                .HasFilter("[SerialNumberId] IS NOT NULL AND [Quantity] > 0")
                .HasDatabaseName("UX_StockBalances_Serial");
        });

        // Каскадно удаляются только строки вместе с документом.
        var foreignKeys = model.Model.GetEntityTypes()
            .Where(t => t.ClrType.Namespace == typeof(Product).Namespace)
            .SelectMany(t => t.GetForeignKeys())
            .ToList();

        foreach (var fk in foreignKeys)
        {
            var isDocumentLine =
                fk.DeclaringEntityType.ClrType == typeof(StockDocumentLine) &&
                fk.PrincipalEntityType.ClrType == typeof(StockDocument);

            fk.DeleteBehavior = isDocumentLine
                ? DeleteBehavior.Cascade
                : DeleteBehavior.Restrict;
        }
    }
}