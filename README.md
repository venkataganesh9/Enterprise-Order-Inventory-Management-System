# Enterprise Order & Inventory Management System

A modular ASP.NET Core application for managing a product catalog, purchasing, sales,
and **real-time stock** across multiple warehouses — with reorder-point alerts,
SQL Server stored procedures, and role-based access control.

> Built with a **pragmatic layered architecture** (Domain → Application → Infrastructure → Web),
> .NET 8 LTS, EF Core 8, and SQL Server (LocalDB). Stock changes from sales orders and goods
> receipts run through **transactional stored procedures** (with table-valued parameters); manual
> stock adjustments write the on-hand change and its ledger row atomically via EF Core.

---

## Tech stack

| Concern | Technology |
|---|---|
| Runtime | .NET 8 (LTS), C# 12 |
| Web | ASP.NET Core **MVC** (UI) + **Web API** controllers |
| Data | **EF Core 8** + **SQL Server** (LocalDB) |
| Stored procs | T-SQL procedures with **table-valued parameters** |
| Auth | **ASP.NET Core Identity** with role-based access |
| API docs | Swagger / Swashbuckle (`/swagger`) |
| UI | Razor views + Bootstrap 5 |

---

## Architecture (layered)

```
OrderInventory.Web            ← MVC controllers, Web API, Razor views, Program.cs
        │  depends on
OrderInventory.Application    ← service interfaces, DTOs, IAppDbContext seam
        │  implemented by
OrderInventory.Infrastructure ← EF Core AppDbContext, Identity, service impls,
        │                        migrations, stored procedures, DbSeeder
OrderInventory.Domain         ← entities + enums (no dependencies)
```

- **Domain** — POCO entities (`Product`, `InventoryItem`, `SalesOrder`, …) and enums. No framework dependencies.
- **Application** — `IProductService`, `ISalesOrderService`, … plus DTOs and `IAppDbContext` (the abstraction that keeps Application free of EF specifics).
- **Infrastructure** — `AppDbContext` (integrates Identity + business schema), service implementations (including the stored-procedure callers), EF migrations, and the data seeder.
- **Web** — thin MVC controllers and JSON Web API controllers that call the services; DI wiring in `Program.cs`.

*Why layered and not CQRS/MediatR?* The résumé describes “ASP.NET Core MVC and a layered Web API”. A clean layered design maps directly to that, is faster to reason about, and every piece is easy to explain — no hidden framework magic.

---

## Database schema — 24 tables (17 business + 7 ASP.NET Identity)

**Catalog:** `Categories`, `UnitsOfMeasure`, `Products`, `Suppliers`, `ProductSuppliers` (M:N), `Customers`, `Warehouses`
**Inventory:** `InventoryItems` (on-hand per product/warehouse, unique index), `StockMovements` (append-only ledger), `ReorderAlerts`
**Purchasing:** `PurchaseOrders`, `PurchaseOrderLines`, `GoodsReceipts`, `GoodsReceiptLines`
**Sales:** `SalesOrders`, `SalesOrderLines`
**Support:** `NumberSequences` (document numbering)
**Identity:** `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`

Key design points:
- **Reorder point** lives on `Product.ReorderLevel` / `ReorderQuantity` (none of the reference projects modelled this — it’s the differentiator behind the alert feature).
- **On-hand** is a denormalised cache in `InventoryItems`, always changed inside the same transaction as a `StockMovements` ledger row → full audit trail + fast queries.
- Unique constraints: `Products.Sku`, `InventoryItems(ProductId, WarehouseId)`, `PurchaseOrders.PoNumber`, `SalesOrders.SoNumber`, `NumberSequences.Module`, etc.
- All money columns are `decimal(18,2)` (configured once via `ConfigureConventions`).

Schema is created by EF migrations in `OrderInventory.Infrastructure/Data/Migrations`.

---

## Stored procedures & table-valued parameters

Defined in migration `AddStoredProcedures`; all are transactional (`TRY/CATCH` + `ROLLBACK`) and take order lines as **table-valued parameters**.

| Object | Purpose |
|---|---|
| `dbo.SalesOrderLineType` (TVP) | Order lines passed to the sales proc |
| `dbo.GoodsReceiptLineType` (TVP) | Received lines passed to the receiving proc |
| `usp_PlaceSalesOrder` | Inserts the order + lines, **decrements** on-hand stock, writes the ledger, allocates the SO number — and **rejects** the order if stock is short (`THROW 51000`). |
| `usp_ReceiveGoods` | Records a goods-receipt note, **increments** stock, updates received quantities, rolls PO status forward (Partially/Received). |
| `usp_GenerateReorderAlerts` | Raises an alert for every product at or below its reorder level that doesn’t already have an open one. |

Called from C# with parameterised `SqlParameter`s and `DataTable` TVPs — see `Infrastructure/Services/SalesOrderService.cs`, `PurchaseOrderService.cs`, `ReorderService.cs`.

---

## Security

- **ASP.NET Identity** with three seeded roles: **Admin**, **Manager**, **Clerk**.
- Controllers guarded with `[Authorize]` / `[Authorize(Roles = "Admin,Manager")]` (e.g. Reorder + Purchasing are Admin/Manager only).
- **Parameterised queries everywhere** — EF Core parameterises all LINQ, and the stored procedures use typed `SqlParameter`s / TVPs (no string concatenation).
- Anti-forgery tokens on all state-changing MVC forms; API endpoints return `401/403` instead of HTML redirects.
- Self-registration is limited to non-privileged roles.

---

## Getting started

**Prerequisites** (already installed on this machine):
- .NET 8 SDK
- SQL Server 2022 **LocalDB** (instance `MSSQLLocalDB`)

```bash
# from the OrderInventory folder

# 1. (already done) apply schema + stored procedures to LocalDB
dotnet ef database update -p OrderInventory.Infrastructure -s OrderInventory.Infrastructure

# 2. run the app (it also migrates + seeds on startup)
dotnet run --project OrderInventory.Web
```

- App: the console prints the URL (e.g. `http://localhost:5099`)
- API docs: `/swagger`
- **Seeded admin login:** `admin@orderinventory.local` / `Admin#12345`

> `dotnet` may only be on the full path `C:\Program Files\dotnet` in a fresh shell.

---

## Résumé bullet → code map

> *Architected a modular web application with ASP.NET Core MVC and a layered Web API supporting product catalogs, purchase orders, and real-time stock adjustments.*

| Claim | Where it lives |
|---|---|
| Modular / layered | 4 projects: `Domain`, `Application`, `Infrastructure`, `Web` |
| ASP.NET Core MVC | `Web/Controllers/*Controller.cs` + `Web/Views/**` |
| Layered Web API | `Web/Controllers/Api/*ApiController.cs` (+ Swagger) |
| Product catalog | `ProductsController`, `ProductService`, `Products` table |
| Purchase orders | `PurchaseOrdersController`, `PurchaseOrderService`, `PurchaseOrders`/`Lines` |
| Real-time stock adjustments | `usp_PlaceSalesOrder`, `usp_ReceiveGoods`, `InventoryService.AdjustStockAsync`, `StockMovements` ledger |

> *Designed a normalized SQL Server schema (15+ tables) with stored procedures and reorder-point alerts, and secured the app with ASP.NET Identity role-based access and parameterized queries.*

| Claim | Where it lives |
|---|---|
| Normalised schema (15+ tables) | 17 business tables — `Domain/Entities/*`, `AppDbContext.OnModelCreating` |
| Stored procedures | `Infrastructure/Data/Migrations/*_AddStoredProcedures.cs` |
| Reorder-point alerts | `Product.ReorderLevel`, `usp_GenerateReorderAlerts`, `ReorderController` |
| ASP.NET Identity RBAC | `AddIdentity` in `Infrastructure/DependencyInjection.cs`, `[Authorize(Roles=…)]`, `DbSeeder` |
| Parameterised queries | EF Core LINQ + `SqlParameter`/TVP in the proc-calling services |

---

## Feature walkthrough

- **Dashboard** — KPIs (active products, low-stock count, open POs, stock value) + low-stock table.
- **Products** — full CRUD, reorder configuration, activate/deactivate.
- **Inventory** — stock by warehouse, below-reorder filter, manual adjustment (writes the ledger).
- **Reorder alerts** — run the scan (stored proc), resolve alerts. *(Admin/Manager)*
- **Sales orders** — place an order → stock decremented atomically; over-selling is blocked.
- **Purchase orders** — create → receive goods → stock incremented, PO status advances. *(Admin/Manager)*
- **Master data** — categories, suppliers, customers.
- **Web API** — `/api/products`, `/api/inventory`, `/api/sales-orders`, `/api/reorder` (browse in `/swagger`).

---

## Verified behaviour

Exercised end-to-end against LocalDB:
- Login + role-based API access ✔
- Place sales order → on-hand **120 → 115**; over-order **rejected** by the stock check ✔
- Receive goods → on-hand **115 → 125**, PO status → **Received** ✔
- Reorder scan → correct alerts for products at/below level ✔

---

## Interview talking points

- **Why a stored proc for orders?** Stock check + decrement + ledger + numbering must be atomic; doing it in one transactional proc with a TVP avoids race conditions and round-trips, and rejects oversell at the database boundary.
- **Ledger vs. cached on-hand.** `StockMovements` is the source of truth (audit trail); `InventoryItems.QuantityOnHand` is a cache updated in the same transaction — fast reads without losing history.
- **Why `IAppDbContext`?** Lets the Application layer depend on an abstraction, not on EF/Infrastructure — keeps the dependency direction clean.
- **RBAC.** Roles seeded at startup; controllers use `[Authorize(Roles=…)]`; purchasing and reorder are restricted to Admin/Manager.
- **Parameterisation.** No string-built SQL anywhere — EF parameterises LINQ, procs use typed parameters and TVPs.
