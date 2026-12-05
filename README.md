# OrderFlow

Multi-tenant B2B order management SaaS: a .NET 10 API built with Clean Architecture and CQRS, and a React 19 single-page app. Companies (tenants) manage their catalog, inventory, orders and users, and their data stays isolated from other companies by construction.

> **Status:** Sprint 3 is complete: an inventory ledger, a SQL Server reporting warehouse fed by an incremental sync, analytics endpoints and an analytics page. Next: Docker images and AWS deployment. See the [roadmap](#roadmap).

## Highlights

### Backend

- **Tenant isolation by construction.** Every tenant-scoped type gets an EF Core global query filter, applied by reflection, and `SaveChanges` stamps the tenant on inserts. Handlers never filter by `TenantId`. A resource from another tenant simply does not exist: the API answers 404 and never confirms the id is valid.
- **CQRS with MediatR.** Commands and queries live in feature folders. The read side projects straight to DTOs with `AsNoTracking`.
- **Dashboard read model on a SQL view.** `OrderDailyStats` aggregates orders by tenant, UTC day and status. EF Core maps it as a keyless entity that implements `ITenantScoped`, so it inherits the tenant filter like any other entity. PostgreSQL pushes that filter into the view and uses the existing `(TenantId, Status)` index.
- **Pipeline behaviors.** FluentValidation runs before every handler, and commands marked `ITransactionalRequest` run inside a database transaction.
- **Inventory that cannot be oversold.** It uses an available-to-promise model: on hand, reserved and available. Adding an order line reserves stock, shipping commits the reservation and cancelling releases it.
- **Low stock per SKU.** Every product has a reorder point. A product is low on stock when its *available* quantity, not its physical quantity, reaches that point, because reserved units are already promised.
- **Order state machine.** An explicit transition table lives in the domain. The API returns `allowedTransitions`, so clients never duplicate the rules.
- **Gapless per-tenant order numbers** (`ORD-000001`). An atomic `UPDATE` on the tenant row inside the order transaction serializes concurrent orders of the same tenant. A rolled-back order leaves no hole in the numbering.
- **Optimistic concurrency.** Inventory rows use PostgreSQL's `xmin` system column as row version, with no extra column. A conflicting write gets a 409 instead of silently overwriting another one.
- **Role-based authorization.** Capability policies (`ManageCatalog`, `ManageInventory`, `ManageOrders`, `ManageUsers`) are mapped to the Admin, Operator and Viewer roles.
- **Consistent errors.** Every error is an RFC 7807 problem details response: 400 validation, 401/403 auth, 404 not found, 409 conflict, 422 business rule. Validation messages are always in Spanish, whatever the server culture.
- **Soft delete with filtered unique indexes.** A deleted product never blocks reusing its SKU, and a deleted user never blocks reusing their email.
- **Inventory ledger.** Every physical stock change (opening stock, adjustment, shipment) is recorded by the domain method that makes it, as an `InventoryMovement`. The sum of the movements always equals `QuantityOnHand`: the balance is there for fast reads and concurrency, the ledger for history. Reservations are not physical, so they are not recorded.

### Reporting (Sprint 3)

- **A separate analytics store on SQL Server.** Heavy reports never compete with order processing on PostgreSQL. The `rpt` schema is a small star: `DimDate` (2000–2099), `DimProduct` (SCD type 1), `FactOrder` (an accumulating snapshot with one row per order), `FactOrderLine` and `FactInventoryMovement`.
- **Derived metrics live in the schema.** Date keys and the hours spent in each fulfillment stage are persisted computed columns, so the sync copies source data as it is.
- **Incremental, idempotent sync.** A `BackgroundService` in the API runs every 30 seconds:
  - It reads three streams (products, orders with their lines, ledger movements) by a `ChangedAt` watermark that `SaveChanges` stamps on every insert and update.
  - It pages with a `(ChangedAt, Id)` keyset compared as a row value in PostgreSQL.
  - It re-reads a 5-minute lookback window to catch transactions that committed late.
  - Each page is sent as one JSON parameter to a `MERGE ... USING OPENJSON`. The merge only updates rows whose source stamp changed and saves the watermark in the same transaction, so running it twice applies nothing.
  - An `sp_getapplock` session lock keeps exactly one writer when several API instances run.
- **Two layers of tenant isolation.** `ReportingDbContext` has the same reflection-based global query filter as `AppDbContext`. Underneath it, SQL Server row-level security filters every tenant table by `SESSION_CONTEXT('TenantId')`. A connection interceptor sets that value read-only from the request's tenant, so hand-written SQL is covered too, and a session without a tenant sees no rows.
- **Exact average stock without daily snapshots.** Take the balance before the range, add each movement weighted by the days it stayed in the warehouse, and divide by the days. It takes one aggregate query per product. Turnover and days of cover come from that average.

| Report | Endpoint |
| --- | --- |
| Sales by day, ISO week or month, with the previous period | `GET /api/analytics/sales` |
| Top products by revenue or units | `GET /api/analytics/top-products` |
| Fulfillment: average hours per stage, P50/P90 lead time, distribution | `GET /api/analytics/fulfillment` |
| Inventory turnover and days of cover | `GET /api/analytics/inventory-turnover` |
| Data freshness (last completed sync) | `GET /api/analytics/status` |

### Frontend

- **Server state lives in RTK Query.** Every feature injects its endpoints into a single API slice. Writes invalidate tags: creating, shipping or cancelling an order refreshes orders, products and the dashboard. A status change writes the updated order straight into the cache, with no extra request.
- **Session handling.**
  - The JWT is restored on reload with `GET /api/auth/me`.
  - A 401 from any request ends the session in one place, the base query.
  - Logging out resets the whole cache, so the next user, who may belong to another tenant, never sees stale data.
- **The UI adapts to the role.** `permissions.ts` mirrors the API capability policies. Navigation, buttons and routes depend on them, while the API stays the authority.
- **Errors you can act on.**
  - Validation errors (400) land on their form fields; keys such as `Lines[0].Quantity` map to `lines.0.quantity`.
  - Conflicts (409) and business rules (422) show the server's own message.
- **Shareable views.** Filters and paging live in the URL: status, text, date range, page and page size.
- **Analytics page.**
  - Range shortcuts and a granularity that adapts to the range.
  - KPIs compared with the previous period.
  - MUI X charts for sales, top products, fulfillment stages and turnover.
  - Each card loads and fails on its own.
  - A freshness chip polls the sync status, because the reports are eventually consistent.

### Tests

- **92 domain tests:** the full transition table, line rules, reservations, the ledger and inventory invariants. A random sequence of 5,000 operations runs with a fixed seed and checks that the ledger always matches the stock.
- **39 integration tests:** the real API (`WebApplicationFactory<Program>`) on a throwaway PostgreSQL and SQL Server started in parallel by Testcontainers, with the real migrations. They cover:
  - tenant isolation, including the dashboard view, every report and row-level security on hand-written SQL;
  - the sync: first copy, idempotent re-runs, later changes, a late commit inside the lookback, soft deletes and concurrent runs;
  - every report against hand-computed numbers (fixed dates are set in PostgreSQL), and sales matching the dashboard;
  - no oversell with 20 concurrent orders;
  - gapless numbering when concurrent orders fail;
  - roles;
  - the error contract;
  - the dashboard aggregates.

## Architecture

```mermaid
flowchart LR
    WEB["frontend<br/>React 19 SPA · Redux Toolkit · RTK Query · MUI"] -->|"JSON + JWT bearer"| API
    API["OrderFlow.API<br/>controllers · policies · error middleware"] --> APP["OrderFlow.Application<br/>commands · queries · read models · behaviors"]
    API --> INF["OrderFlow.Infrastructure<br/>EF Core · JWT · tenant provider · seeding"]
    INF --> APP
    APP --> DOM["OrderFlow.Domain<br/>entities · business rules"]
    INF --> PG[("PostgreSQL 16<br/>operational")]
    INF -->|"read · RLS by tenant"| MS[("SQL Server 2022<br/>rpt star schema")]
    SYNC["ReportingSyncWorker<br/>every 30 s · MERGE · applock"] -->|"ChangedAt watermark"| PG
    SYNC --> MS
```

A request flows through these steps:

```text
HTTP → exception middleware → CORS (Development) → JWT authentication → authorization policy → controller
     → MediatR → ValidationBehavior → TransactionBehavior (opt-in) → handler
     → AppDbContext (tenant + soft-delete query filters) → PostgreSQL
     → ReportingDbContext (tenant query filter + SESSION_CONTEXT for row-level security) → SQL Server
```

Order lifecycle:

```mermaid
stateDiagram-v2
    [*] --> Draft: create (reserves stock)
    Draft --> Confirmed: confirm
    Confirmed --> Shipped: ship (stock leaves the warehouse)
    Shipped --> Delivered: deliver
    Draft --> Cancelled: cancel (releases stock)
    Confirmed --> Cancelled: cancel (releases stock)
    Delivered --> [*]
    Cancelled --> [*]
```

## Tech stack

- **Backend:** .NET 10 (LTS), ASP.NET Core, MediatR 12, FluentValidation 11, EF Core 10 with Npgsql and SQL Server providers, PostgreSQL 16, SQL Server 2022, JWT bearer authentication, BCrypt, Swagger/OpenAPI.
- **Frontend:** React 19, TypeScript 7, Vite 8, Redux Toolkit with RTK Query, React Router 8, MUI 9, MUI X (DataGrid, Charts, Date Pickers), react-hook-form, zod 4 and oxlint.
- **Tests:** xUnit, `Microsoft.AspNetCore.Mvc.Testing` and Testcontainers for PostgreSQL and SQL Server.
- **Tooling:** Docker Compose for local PostgreSQL and SQL Server.

## Getting started

You need the .NET 10 SDK, Node.js 22.22 or newer (tested with Node 26 LTS) and Docker.

### API

```bash
git clone https://github.com/JoelJPerez/OrderFlow.git
cd OrderFlow

# PostgreSQL 16 on localhost:5434 and SQL Server 2022 on localhost:1435
docker compose -f docker-compose.dev.yml up -d --wait

# Local settings (on Windows use `copy` instead of `cp`)
cp backend/OrderFlow.API/appsettings.Development.json.example backend/OrderFlow.API/appsettings.Development.json

dotnet run --project backend/OrderFlow.API --launch-profile http
```

Open Swagger at <http://localhost:5188/swagger>. In Development the API applies pending migrations to both databases and loads demo data on startup, so there is no manual database step. The sync fills the reporting database within seconds of startup. To start over with fresh demo data, run `docker compose -f docker-compose.dev.yml down -v` and start the API again.

The compose file publishes PostgreSQL on port **5434** and SQL Server on port **1435**, so they don't clash with native installs on the default ports. SQL Server needs about 2 GB of memory for Docker. The sync is configured under `Reporting:Sync` (interval, lookback, batch size, `Enabled`).

`backend/OrderFlow.API/OrderFlow.API.http` has ready-to-run requests for Visual Studio, VS Code or Rider.

### Frontend

With the API running:

```bash
cd frontend
npm install
npm run dev
```

Open <http://localhost:5173> and pick one of the demo accounts on the login page. The development API URL is set in `frontend/.env.development`. In Development the API allows CORS from `http://localhost:5173`, configured under `Cors:AllowedOrigins`.

| Command | What it does |
| --- | --- |
| `npm run dev` | Vite dev server on port 5173 |
| `npm run lint` | oxlint; warnings fail the run |
| `npm run build` | Type check with `tsc -b`, then the production bundle in `dist/` |

### Tests

```bash
dotnet test backend/OrderFlow.slnx
```

The integration tests start their own PostgreSQL and SQL Server containers, so Docker must be running. They never touch the development databases. The sync timer is off in tests: each test runs the sync explicitly and checks the result.

### Demo users

All demo users have the password `Password123!`.

| Email | Tenant | Role |
| --- | --- | --- |
| `admin@acme.com` | Acme Corp | Admin |
| `operator@acme.com` | Acme Corp | Operator |
| `viewer@acme.com` | Acme Corp | Viewer |
| `admin@globex.com` | Globex Inc | Admin |
| `operator@globex.com` | Globex Inc | Operator |

The seed adds 15 products with reorder points and about 50 orders from the last 60 days, in every status. A few products start below their reorder point. The orders are built with the domain methods, so the seeded inventory is consistent with reservations and shipments. The ledger opens each product's stock 90 days ago and records every shipment on its real date, so the analytics page has history to show.

## API overview

| Method | Route | Allowed for |
| --- | --- | --- |
| `POST` | `/api/auth/register-tenant` | anonymous |
| `POST` | `/api/auth/login` | anonymous |
| `GET` | `/api/auth/me` | any authenticated user |
| `GET` | `/api/dashboard` (orders by status, monthly and daily sales, low stock) | any authenticated user |
| `GET` | `/api/products` (filters: `search`, `includeInactive`, `lowStockOnly`, `page`, `pageSize`), `/api/products/{id}` | any authenticated user |
| `POST` `PUT` `DELETE` | `/api/products`, `/api/products/{id}` | Admin |
| `POST` | `/api/products/{id}/stock-adjustments` | Admin, Operator |
| `GET` | `/api/orders` (filters: `status`, `search`, `from`, `to`, `page`, `pageSize`), `/api/orders/{id}` | any authenticated user |
| `POST` | `/api/orders` | Admin, Operator |
| `POST` | `/api/orders/{id}/confirm` · `ship` · `deliver` · `cancel` | Admin, Operator |
| `GET` `POST` | `/api/users` | Admin |
| `GET` | `/api/analytics/sales` · `top-products` · `fulfillment` · `inventory-turnover` (`from`, `to`, `granularity`, `limit`, `sortBy`), `/api/analytics/status` | any authenticated user |

The analytics dates are inclusive UTC days. Without them the reports cover the last 90 days, and a range can span at most two years.

## Project structure

```text
backend/
  OrderFlow.Domain/          entities, business rules, DomainException
  OrderFlow.Application/     Features/<Feature>/<UseCase>/ (command or query, validator, handler),
                             read models, pipeline behaviors, interfaces implemented by Infrastructure
  OrderFlow.Infrastructure/  AppDbContext, migrations (including the dashboard view), JWT, tenant provider, demo seeder
    Reporting/               ReportingDbContext, RLS interceptor, SQL Server migrations, Sync/ (synchronizer and worker)
  OrderFlow.API/             thin controllers, authorization policies, exception middleware
  tests/
    OrderFlow.Domain.Tests/        state machine and inventory invariants
    OrderFlow.IntegrationTests/    API + Testcontainers PostgreSQL and SQL Server
frontend/
  src/app/                   store, router (lazy routes and guards), theme
  src/api/                   RTK Query base API, ProblemDetails normalization
  src/features/<feature>/    endpoints, pages, dialogs and schemas per feature: auth, dashboard, analytics, products, orders, users
  src/components/            layout and shared UI (DataGrid wrapper, form fields, dialogs)
docker-compose.dev.yml       local PostgreSQL and SQL Server
```

## Design decisions

- **Application-level isolation on PostgreSQL, plus row-level security on the reporting database.** Query filters are easy to debug and to test, and they protect every handler. The analytics store is where hand-written SQL and BI tools show up, so it gets RLS as a second layer. With a single login, RLS protects against query mistakes, not against someone who can run arbitrary SQL. The hardening step is a read-only login for the API.
- **A watermark sync instead of CDC or an outbox.** Change data capture (Debezium) needs extra infrastructure and logical replication. A transactional outbox touches every command. A `ChangedAt` column stamped in one place, read with a lookback window and loaded with an idempotent `MERGE`, is enough for minute-level freshness. Its blind spot is a transaction that commits more than the lookback after its stamp. For larger volumes, the next step is `SqlBulkCopy` into staging tables.
- **The order aggregate is the unit of sync.** An order travels with its lines, which only change together with the order. Lines that disappear from an order are deleted from the warehouse.
- **The sync lives inside the API for now.** The engine does not depend on its host. It can move to a worker service or a scheduled task without changes, and the applock already makes several API instances safe.
- **A ledger instead of daily stock snapshots.** The balance stays on the inventory row for fast reads and `xmin` concurrency. The ledger gives exact history: average stock comes from the movements, so there is no snapshot job and no gaps in the data. Existing stock was backfilled as an opening movement.
- **Reports aggregate by day in SQL and roll up in memory.** Facts are summed per day in SQL Server. The days of the range come from `DimDate` with their week and month. Every period appears in the series, including empty ones, and the `GROUP BY` never depends on a parameter. Percentiles are computed in C# from one light row per delivered order.
- **"Sale" is a domain rule.** `Order.SaleStatuses` (Confirmed, Shipped, Delivered) is shared by the dashboard and the analytics, so their numbers agree.
- **`IAppDbContext` exposes `DbSet`s instead of a repository layer.** EF Core already implements the unit of work and repository patterns, so a generic repository would only add indirection.
- **A plain view as the dashboard read model.** It is always consistent with the orders and needs no synchronization. If volume grows, the same contract can be backed by a materialized view or by projection tables, without touching the handler.
- **Gapless numbering serializes order creation within a tenant.** That's fine for B2B volumes. A high-volume tenant could switch to a PostgreSQL sequence and accept gaps.
- **Emails are unique across tenants.** Login identifies users by email alone, without a tenant picker, so the same email in two tenants would make it ambiguous.
- **Migrations run at startup only in Development.** With several instances in production they should run as a deployment step.
- **The JWT is kept in `localStorage`.** The session survives reloads, at the cost of exposure to XSS. The hardening path is an httpOnly cookie issued by a backend-for-frontend.
- **The UI mirrors permissions but never enforces them.** Hiding a button is a convenience, and every request is authorized again by the API.
- **Each integration test registers its own tenants.** Tenant isolation keeps tests independent, so one container serves the whole run with no cleanup between tests. The test server runs with an English culture, so the tests prove the messages stay in Spanish on any host.

## Roadmap

- [x] **Sprint 1:** domain model, multi-tenant JWT auth, products, ATP inventory, order lifecycle, role-based authorization, demo seeding
- [x] **Sprint 2:**
  - React 19 frontend with Redux Toolkit, RTK Query and MUI;
  - dashboard read model and reorder points;
  - .NET 10 upgrade;
  - domain and integration tests with Testcontainers.
- [x] **Sprint 3:**
  - inventory ledger;
  - SQL Server reporting warehouse with row-level security;
  - incremental, idempotent sync;
  - analytics endpoints and an analytics page with MUI X Charts.
- [ ] **Sprint 4:** Docker images, AWS deployment (ECR, ECS Fargate, RDS, S3 + CloudFront), infrastructure as code and GitHub Actions CI/CD
