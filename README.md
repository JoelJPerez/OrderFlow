# OrderFlow

![OrderFlow demo: dashboard, creating and shipping an order, stock after the shipment, analytics and a second tenant that sees only its own data](docs/media/demo.gif)

▶ **[Watch the full demo (MP4, 1:41)](https://github.com/user-attachments/assets/d1f94197-03b0-40e8-89f2-4f6f5b2d9e65)**: sign in, search products and adjust stock, create an order with two lines, confirm and ship it, then see the stock change and the analytics, and sign in to another tenant that sees only its own data.

[![CI](https://github.com/JoelJPerez/OrderFlow/actions/workflows/ci.yml/badge.svg)](https://github.com/JoelJPerez/OrderFlow/actions/workflows/ci.yml)

Multi-tenant B2B order management SaaS: a .NET 10 API built with Clean Architecture and CQRS, and a React 19 single-page app. Companies (tenants) manage their catalog, inventory, orders and users, and their data stays isolated from other companies by construction.

> **Status:** Sprint 4, part A is complete: production Docker images, a production-style Compose stack, GitHub Actions CI, health checks, migrations as a deployment step, and the AWS infrastructure in Terraform. The Terraform is validated but **not applied**, to avoid AWS costs. See [Deployment](#deployment) and the [roadmap](#roadmap).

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
- **43 integration tests:** the real API (`WebApplicationFactory<Program>`) on a throwaway PostgreSQL and SQL Server started in parallel by Testcontainers, with the real migrations. They cover:
  - tenant isolation, including the dashboard view, every report and row-level security on hand-written SQL;
  - the sync: first copy, idempotent re-runs, later changes, a late commit inside the lookback, soft deletes and concurrent runs;
  - every report against hand-computed numbers (fixed dates are set in PostgreSQL), and sales matching the dashboard;
  - no oversell with 20 concurrent orders;
  - gapless numbering when concurrent orders fail;
  - roles;
  - the error contract;
  - the dashboard aggregates;
  - health checks (including a degraded reporting database) and CORS by configuration.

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
HTTP → forwarded headers (behind a proxy) → exception middleware → CORS (only with configured origins) → JWT authentication → authorization policy → controller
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
- **Delivery:** Docker (multi-stage images, Ubuntu chiseled runtime, nginx), Docker Compose, GitHub Actions, Terraform for AWS (ECR, ECS Fargate, ALB, RDS, S3, CloudFront, Secrets Manager).

## Getting started

### Run everything with Docker

Docker is the only requirement. This starts the production images: nginx with the SPA, the API, the migrations step, PostgreSQL and SQL Server.

```bash
git clone https://github.com/JoelJPerez/OrderFlow.git
cd OrderFlow
cp .env.example .env            # on Windows: copy .env.example .env
docker compose up -d --build --wait
```

Open <http://localhost:8080> and sign in with a [demo user](#demo-users). The first build takes a few minutes. SQL Server needs about 2 GB of memory for Docker.

- **Only the web container is published.** nginx serves the SPA and proxies `/api` and `/health` to the API, so the browser sees a single origin. The API and both databases stay on the internal network, so nothing clashes with local installs.
- **Migrations run before the API.** The `migrator` service runs the API image with `migrate --seed`. It applies both schemas, loads the demo data into an empty database and exits. The API starts only after it exits with code 0.
- **Checks:**
  - `curl http://localhost:8080/health/ready` reports both databases;
  - `docker compose ps -a` shows `migrator` as `Exited (0)`.
- **Reset:** `docker compose down -v` deletes the data.

### Local development

You need the .NET 10 SDK, Node.js 22.22 or newer (tested with Node 26 LTS) and Docker.

#### API

```bash
# PostgreSQL 16 on localhost:5434 and SQL Server 2022 on localhost:1435
docker compose -f docker-compose.dev.yml up -d --wait

# Local settings (on Windows use `copy` instead of `cp`)
cp backend/OrderFlow.API/appsettings.Development.json.example backend/OrderFlow.API/appsettings.Development.json

dotnet run --project backend/OrderFlow.API --launch-profile http
```

Open Swagger at <http://localhost:5188/swagger>. In Development the API applies pending migrations to both databases and loads demo data on startup, so there is no manual database step. The sync fills the reporting database within seconds of startup. To start over with fresh demo data, run `docker compose -f docker-compose.dev.yml down -v` and start the API again.

The compose file publishes PostgreSQL on port **5434** and SQL Server on port **1435**, so they don't clash with native installs on the default ports. SQL Server needs about 2 GB of memory for Docker. The sync is configured under `Reporting:Sync` (interval, lookback, batch size, `Enabled`).

`backend/OrderFlow.API/OrderFlow.API.http` has ready-to-run requests for Visual Studio, VS Code or Rider.

#### Frontend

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

#### Tests

```bash
dotnet test backend/OrderFlow.slnx
```

The integration tests start their own PostgreSQL and SQL Server containers, so Docker must be running. They never touch the development databases. The sync timer is off in tests: each test runs the sync explicitly and checks the result.

### Demo video

`tools/demo-video` records the demo against the Docker stack with Playwright, at 1440x900 with a visible cursor. ffmpeg (from the local install, or from Docker if there is none) converts it into the MP4 and the GIF in `docs/media/`. The script saves a timestamp for each scene, and the GIF is cut from those timestamps.

```bash
docker compose down -v && docker compose up -d --build --wait   # fresh demo data
cd tools/demo-video
npm install
npm run setup     # downloads Chromium for Playwright, once
npm run record    # about 100 s
npm run media     # docs/media/demo.mp4 and docs/media/demo.gif
```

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
  OrderFlow.API/             thin controllers, authorization policies, exception middleware,
                             Hosting/ (health checks, forwarded headers, CORS), Dockerfile
  tests/
    OrderFlow.Domain.Tests/        state machine and inventory invariants
    OrderFlow.IntegrationTests/    API + Testcontainers PostgreSQL and SQL Server
frontend/
  src/app/                   store, router (lazy routes and guards), theme
  src/api/                   RTK Query base API, ProblemDetails normalization
  src/features/<feature>/    endpoints, pages, dialogs and schemas per feature: auth, dashboard, analytics, products, orders, users
  src/components/            layout and shared UI (DataGrid wrapper, form fields, dialogs)
  nginx/                     nginx config for the production image (SPA fallback, /api proxy)
infra/terraform/             AWS infrastructure (see its README)
tools/demo-video/            Playwright recording of the demo and ffmpeg conversion to docs/media/
.github/workflows/           ci.yml (every push and PR), deploy.yml (manual)
docker-compose.yml           production-style stack built from the images
docker-compose.dev.yml       local PostgreSQL and SQL Server for development
```

## Deployment

> The AWS infrastructure is defined in Terraform and validated in CI (`terraform fmt -check` and `terraform validate`), but it has **not been applied**, to avoid AWS costs. Everything else in this section runs locally and in CI.

```mermaid
flowchart LR
    USER(["Browser"]) -->|HTTPS| CF["CloudFront<br/>one origin for SPA and API"]
    CF -->|"default · OAC"| S3[("S3<br/>SPA build")]
    CF -->|"/api/* · /health/*<br/>X-Origin-Verify header"| ALB["Application Load Balancer<br/>CloudFront prefix list only"]
    ALB -->|"/health/ready"| API["ECS Fargate<br/>API service"]
    MIG["ECS one-off task<br/>migrate"] --> PG
    MIG --> MS
    API --> PG[("RDS PostgreSQL 16")]
    API --> MS[("RDS SQL Server Express<br/>reporting")]
    SM["Secrets Manager<br/>connection strings · JWT key"] -.->|"injected at task start"| API
    SM -.-> MIG
    ECR["ECR<br/>API image"] -.-> API
    GH["GitHub Actions<br/>OIDC role"] -->|"push image · run migrate · update service · sync SPA"| ECR
```

### Containers

- **API image.** It builds with the .NET 10 SDK and runs on `aspnet:10.0-noble-chiseled-extra`: no shell, no package manager, a non-root user and a read-only root filesystem. The `extra` variant includes ICU, which the API needs because validation messages are forced to `CultureInfo("es")`. Invariant globalization mode would break them.
- **Frontend image.** It builds with Node 26 and runs on unprivileged nginx. Hashed assets are cached for a year, `index.html` is never cached, and unknown paths fall back to `index.html` for React Router. The SPA calls `/api` on its own origin.
- **One image, two roles.** `dotnet OrderFlow.API.dll migrate [--seed]` applies the PostgreSQL and SQL Server migrations and exits, without starting Kestrel or the sync. It is the `migrator` service in Compose and a one-off ECS task in AWS. Outside Development the API never migrates on startup.

### Production concerns in the API

| Concern | How |
| --- | --- |
| Health checks | `/health/live` checks only the process. `/health/ready` checks PostgreSQL (failure means Unhealthy) and SQL Server (failure means Degraded, which still returns 200, so a reporting outage keeps the API in the load balancer). The JSON response has no exception messages. |
| Forwarded headers | `ForwardedHeaders:Enabled` turns on `X-Forwarded-For` and `X-Forwarded-Proto`, so logs see the client IP. `ForwardLimit` is 2 behind CloudFront and the ALB. |
| CORS | Configured in every environment from `Cors:AllowedOrigins`. In production the list is empty because the SPA and the API share an origin. If the frontend moves to another domain, add it to the list. |
| Secrets | Connection strings and the JWT key come from environment variables, which ECS fills from Secrets Manager. The API refuses to start without a JWT key of at least 32 characters. |

### CI/CD

- **`ci.yml`** runs on every push and pull request, in five parallel jobs:
  - backend build and all tests, including the Testcontainers integration tests on the runner's Docker;
  - frontend lint and build;
  - both images built and the Compose stack started, with a smoke test through nginx (health, SPA routes, login, migrator exit code);
  - `terraform fmt -check` and `terraform validate`, with no backend and no credentials;
  - `actionlint` on the workflows.
- **`deploy.yml`** only runs by hand. It assumes an AWS role through GitHub OIDC, so there are no stored access keys. It then:
  1. pushes the image to ECR, tagged with the commit SHA;
  2. runs the migrations as a one-off task and stops if they fail;
  3. rolls out the service, with a circuit breaker that rolls back;
  4. syncs the SPA to S3 and invalidates `index.html`.

See [infra/terraform/README.md](infra/terraform/README.md) for the resources and how to apply them.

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
- **Migrations are a deployment step, not a startup task.** With several instances, each one would try to migrate on startup, and a failed migration would leave the service crash-looping. A one-off task that must exit 0 before the rollout keeps schema changes ordered and visible in the pipeline. Development keeps migrating on startup for a clone-and-run experience.
- **One origin in production.** CloudFront serves the SPA from S3 and routes `/api/*` to the ALB, so there are no CORS preflights and no CORS policy to get wrong. The SPA fallback is a CloudFront Function rather than custom error responses, which would also turn the API's 404 problem details into `index.html`.
- **A chiseled runtime image.** No shell and no package manager means less to patch and less to exploit. The `extra` variant keeps ICU for the Spanish messages. The cost is no `curl` for container health checks, so the load balancer checks `/health/ready` over HTTP.
- **Reporting outages degrade the API without taking it down.** The SQL Server check reports Degraded, so orders keep flowing while analytics are unavailable.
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
- [x] **Sprint 4, part A:**
  - multi-stage Docker images and a production-style Compose stack;
  - health checks, forwarded headers, CORS by configuration and migrations as a deployment step;
  - GitHub Actions CI and a manual deploy workflow;
  - Terraform for AWS, validated but not applied.
- [ ] **Sprint 4, part B:** apply the Terraform, a custom domain with ACM, and separate SQL Server logins for the API (read-only) and the sync.
