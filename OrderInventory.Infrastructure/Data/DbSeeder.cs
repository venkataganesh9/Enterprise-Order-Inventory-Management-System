using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderInventory.Domain.Entities;
using OrderInventory.Infrastructure.Identity;

namespace OrderInventory.Infrastructure.Data;

/// <summary>
/// Applies pending migrations and seeds roles, an admin user, document-number
/// sequences and sample master data (with some stock deliberately below the
/// reorder level so the reorder-alert feature has something to raise).
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp, string adminEmail, string adminPassword)
    {
        var context = sp.GetRequiredService<AppDbContext>();
        await context.Database.MigrateAsync();

        var roleManager = sp.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        // ---- Roles ----
        string[] roles = { "Admin", "Manager", "Clerk" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new ApplicationRole(role) { Description = $"{role} role" });
        }

        // ---- Admin user ----
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "System Administrator"
            };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }

        // ---- Document number sequences ----
        await EnsureSequenceAsync(context, "SO", "SO");
        await EnsureSequenceAsync(context, "PO", "PO");
        await EnsureSequenceAsync(context, "GRN", "GRN");

        // ---- Master data (only once) ----
        if (!await context.Products.AnyAsync())
        {
            var ea = new UnitOfMeasure { Code = "EA", Name = "Each" };
            var box = new UnitOfMeasure { Code = "BOX", Name = "Box" };
            var kg = new UnitOfMeasure { Code = "KG", Name = "Kilogram" };
            context.UnitsOfMeasure.AddRange(ea, box, kg);

            var catElec = new Category { Name = "Electronics" };
            var catStat = new Category { Name = "Stationery" };
            var catGroc = new Category { Name = "Groceries" };
            context.Categories.AddRange(catElec, catStat, catGroc);

            var main = new Warehouse { Name = "Main Warehouse", Code = "MAIN", Address = "123 Industrial Rd" };
            var east = new Warehouse { Name = "East Depot", Code = "EAST" };
            context.Warehouses.AddRange(main, east);

            var acme = new Supplier { Name = "Acme Distribution", Email = "sales@acme.example", Phone = "555-0100" };
            var global = new Supplier { Name = "Global Supply Co", Email = "orders@globalsupply.example" };
            context.Suppliers.AddRange(acme, global);

            var retail = new Customer { Name = "Retail Mart", Email = "buy@retailmart.example" };
            var corner = new Customer { Name = "Corner Store", Email = "orders@cornerstore.example" };
            context.Customers.AddRange(retail, corner);

            await context.SaveChangesAsync();

            var products = new List<Product>
            {
                new() { Sku = "ELEC-001", Name = "Wireless Mouse",       CategoryId = catElec.Id, UnitOfMeasureId = ea.Id,  UnitPrice = 24.99m, UnitCost = 12.00m, ReorderLevel = 20,  ReorderQuantity = 50 },
                new() { Sku = "ELEC-002", Name = "USB-C Cable 1m",        CategoryId = catElec.Id, UnitOfMeasureId = ea.Id,  UnitPrice = 9.99m,  UnitCost = 3.50m,  ReorderLevel = 50,  ReorderQuantity = 100 },
                new() { Sku = "STAT-001", Name = "A4 Notebook",           CategoryId = catStat.Id, UnitOfMeasureId = ea.Id,  UnitPrice = 3.49m,  UnitCost = 1.20m,  ReorderLevel = 100, ReorderQuantity = 200 },
                new() { Sku = "STAT-002", Name = "Ballpoint Pen (Box)",   CategoryId = catStat.Id, UnitOfMeasureId = box.Id, UnitPrice = 6.99m,  UnitCost = 2.50m,  ReorderLevel = 30,  ReorderQuantity = 60 },
                new() { Sku = "GROC-001", Name = "Coffee Beans 1kg",      CategoryId = catGroc.Id, UnitOfMeasureId = kg.Id,  UnitPrice = 18.50m, UnitCost = 9.00m,  ReorderLevel = 15,  ReorderQuantity = 40 },
            };
            context.Products.AddRange(products);
            await context.SaveChangesAsync();

            // Initial on-hand at the main warehouse; a few are intentionally at/below reorder level.
            context.InventoryItems.AddRange(
                new InventoryItem { ProductId = products[0].Id, WarehouseId = main.Id, QuantityOnHand = 8 },    // below 20
                new InventoryItem { ProductId = products[1].Id, WarehouseId = main.Id, QuantityOnHand = 120 },
                new InventoryItem { ProductId = products[2].Id, WarehouseId = main.Id, QuantityOnHand = 100 },   // at 100
                new InventoryItem { ProductId = products[3].Id, WarehouseId = main.Id, QuantityOnHand = 45 },
                new InventoryItem { ProductId = products[4].Id, WarehouseId = main.Id, QuantityOnHand = 10 });   // below 15
            await context.SaveChangesAsync();
        }
    }

    private static async Task EnsureSequenceAsync(AppDbContext ctx, string module, string prefix)
    {
        if (!await ctx.NumberSequences.AnyAsync(n => n.Module == module))
        {
            ctx.NumberSequences.Add(new NumberSequence { Module = module, Prefix = prefix, NextNumber = 1, Padding = 6 });
            await ctx.SaveChangesAsync();
        }
    }
}
