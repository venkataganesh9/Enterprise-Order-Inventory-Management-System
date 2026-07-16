using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Application.Common;
using OrderInventory.Domain.Entities;
using OrderInventory.Infrastructure.Identity;

namespace OrderInventory.Infrastructure.Data;

/// <summary>
/// EF Core context integrating ASP.NET Identity (users/roles) with the business
/// schema. Implements <see cref="IAppDbContext"/> so the Application layer can
/// depend on the abstraction rather than this concrete type.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<ProductSupplier> ProductSuppliers => Set<ProductSupplier>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();
    public DbSet<ReorderAlert> ReorderAlerts => Set<ReorderAlert>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // configures the Identity tables

        // ---- Bound string lengths (required: SQL Server can't index nvarchar(max)) ----
        builder.Entity<Product>().Property(p => p.Sku).HasMaxLength(64);
        builder.Entity<Product>().Property(p => p.Name).HasMaxLength(200);
        builder.Entity<Category>().Property(c => c.Name).HasMaxLength(100);
        builder.Entity<UnitOfMeasure>().Property(u => u.Code).HasMaxLength(16);
        builder.Entity<UnitOfMeasure>().Property(u => u.Name).HasMaxLength(64);
        builder.Entity<Supplier>().Property(s => s.Name).HasMaxLength(200);
        builder.Entity<Customer>().Property(c => c.Name).HasMaxLength(200);
        builder.Entity<Warehouse>().Property(w => w.Name).HasMaxLength(120);
        builder.Entity<Warehouse>().Property(w => w.Code).HasMaxLength(20);
        builder.Entity<PurchaseOrder>().Property(p => p.PoNumber).HasMaxLength(40);
        builder.Entity<SalesOrder>().Property(s => s.SoNumber).HasMaxLength(40);
        builder.Entity<GoodsReceipt>().Property(g => g.GrnNumber).HasMaxLength(40);
        builder.Entity<NumberSequence>().Property(n => n.Module).HasMaxLength(20);
        builder.Entity<NumberSequence>().Property(n => n.Prefix).HasMaxLength(20);

        // ---- Unique constraints & lookup indexes ----
        builder.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
        builder.Entity<Category>().HasIndex(c => c.Name);
        builder.Entity<UnitOfMeasure>().HasIndex(u => u.Code).IsUnique();
        builder.Entity<InventoryItem>().HasIndex(i => new { i.ProductId, i.WarehouseId }).IsUnique();
        builder.Entity<ProductSupplier>().HasIndex(ps => new { ps.ProductId, ps.SupplierId }).IsUnique();
        builder.Entity<PurchaseOrder>().HasIndex(po => po.PoNumber).IsUnique();
        builder.Entity<SalesOrder>().HasIndex(so => so.SoNumber).IsUnique();
        builder.Entity<GoodsReceipt>().HasIndex(gr => gr.GrnNumber).IsUnique();
        builder.Entity<NumberSequence>().HasIndex(n => n.Module).IsUnique();
        builder.Entity<StockMovement>().HasIndex(s => new { s.ProductId, s.WarehouseId, s.MovementDate });

        // ---- Default all business FKs to Restrict to avoid SQL Server
        //      multiple-cascade-path errors; leave Identity's cascades intact. ----
        foreach (var fk in builder.Model.GetEntityTypes()
                     .Where(e => e.ClrType.Namespace == "OrderInventory.Domain.Entities")
                     .SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }

        // ---- Re-enable cascade for header -> line aggregates only ----
        builder.Entity<PurchaseOrder>()
            .HasMany(p => p.Lines).WithOne(l => l.PurchaseOrder)
            .HasForeignKey(l => l.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<SalesOrder>()
            .HasMany(s => s.Lines).WithOne(l => l.SalesOrder)
            .HasForeignKey(l => l.SalesOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<GoodsReceipt>()
            .HasMany(g => g.Lines).WithOne(l => l.GoodsReceipt)
            .HasForeignKey(l => l.GoodsReceiptId).OnDelete(DeleteBehavior.Cascade);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Money columns: SQL Server decimal(18,2) across the board.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }
}
