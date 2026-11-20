# OrderFlow

Multi-tenant B2B order management API built with .NET 8, Clean Architecture and CQRS. Companies (tenants) manage their catalog, inventory, orders and users, and their data stays isolated from other companies by construction.

> **Status:** Sprint 1 (backend core) is complete. Next: React + Redux Toolkit frontend, a SQL Server reporting module and AWS deployment. See the [roadmap](#roadmap).

## Highlights

- **Tenant isolation by construction.** Every tenant-scoped entity gets an EF Core global query filter, applied by reflection, and `SaveChanges` stamps the tenant on inserts. Handlers never filter by `TenantId`. A resource from another tenant simply does not exist: the API answers 404 and never confirms the id is valid.
- **CQRS with MediatR.** Commands and queries live in feature folders. The read side projects straight to DTOs with `AsNoTracking`.
- **Pipeline behaviors.** FluentValidation runs before every handler, and commands marked `ITransactionalRequest` run inside a database transaction.
- **Inventory that cannot be oversold.** It uses an available-to-promise model: on hand, reserved and available. Adding an order line reserves stock, shipping commits the reservation and cancelling releases it.
- **Order state machine.** An explicit transition table lives in the domain. The API returns `allowedTransitions`, so clients never duplicate the rules.
- **Gapless per-tenant order numbers** (`ORD-000001`). An atomic `UPDATE` on the tenant row inside the order transaction serializes concurrent orders of the same tenant. A rolled-back order leaves no hole in the numbering.
- **Optimistic concurrency.** Inventory rows use PostgreSQL's `xmin` system column as row version, with no extra column. A conflicting write gets a 409 instead of silently overwriting another one.
- **Role-based authorization.** Capability policies (`ManageCatalog`, `ManageInventory`, `ManageOrders`, `ManageUsers`) are mapped to the Admin, Operator and Viewer roles.
- **Consistent errors.** Every error is an RFC 7807 problem details response: 400 validation, 401/403 auth, 404 not found, 409 conflict, 422 business rule.
- **Soft delete with filtered unique indexes.** A deleted product never blocks reusing its SKU, and a deleted user never blocks reusing their email.

## Architecture

```mermaid
flowchart LR
    API["OrderFlow.API<br/>controllers · policies · error middleware"] --> APP["OrderFlow.Application<br/>commands · queries · behaviors"]
    API --> INF["OrderFlow.Infrastructure<br/>EF Core · JWT · tenant provider · seeding"]
    INF --> APP
    APP --> DOM["OrderFlow.Domain<br/>entities · business rules"]
    INF --> PG[("PostgreSQL 16")]
```

A request flows through these steps:

```text
HTTP → exception middleware → JWT authentication → authorization policy → controller
     → MediatR → ValidationBehavior → TransactionBehavior (opt-in) → handler
     → AppDbContext (tenant + soft-delete query filters) → PostgreSQL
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

.NET 8 · ASP.NET Core · MediatR 12 · FluentValidation 11 · EF Core 8 with Npgsql · PostgreSQL 16 · JWT bearer authentication · BCrypt · Swagger / OpenAPI · Docker Compose

## Getting started

You need the .NET 8 SDK (or newer) and Docker.

```bash
git clone https://github.com/JoelJPerez/OrderFlow.git
cd OrderFlow

# PostgreSQL 16 on localhost:5434
docker compose -f docker-compose.dev.yml up -d

# Local settings (on Windows use `copy` instead of `cp`)
cp backend/OrderFlow.API/appsettings.Development.json.example backend/OrderFlow.API/appsettings.Development.json

dotnet run --project backend/OrderFlow.API --launch-profile http
```

Open Swagger at <http://localhost:5188/swagger>. In Development the API applies pending migrations and loads demo data on startup, so there is no manual database step. To start over with fresh demo data, run `docker compose -f docker-compose.dev.yml down -v` and start the API again.

The compose file publishes PostgreSQL on port **5434** so it doesn't clash with a native PostgreSQL install on 5432/5433.

`backend/OrderFlow.API/OrderFlow.API.http` has ready-to-run requests for Visual Studio, VS Code or Rider.

### Demo users

All demo users have the password `Password123!`.

| Email | Tenant | Role |
| --- | --- | --- |
| `admin@acme.com` | Acme Corp | Admin |
| `operator@acme.com` | Acme Corp | Operator |
| `viewer@acme.com` | Acme Corp | Viewer |
| `admin@globex.com` | Globex Inc | Admin |
| `operator@globex.com` | Globex Inc | Operator |

The seed adds 15 products and about 50 orders from the last 60 days, in every status. The orders are built with the domain methods, so the seeded inventory is consistent with reservations and shipments.

## API overview

| Method | Route | Allowed for |
| --- | --- | --- |
| `POST` | `/api/auth/register-tenant` | anonymous |
| `POST` | `/api/auth/login` | anonymous |
| `GET` | `/api/auth/me` | any authenticated user |
| `GET` | `/api/products`, `/api/products/{id}` | any authenticated user |
| `POST` `PUT` `DELETE` | `/api/products`, `/api/products/{id}` | Admin |
| `POST` | `/api/products/{id}/stock-adjustments` | Admin, Operator |
| `GET` | `/api/orders` (filters: `status`, `search`, `from`, `to`, `page`, `pageSize`), `/api/orders/{id}` | any authenticated user |
| `POST` | `/api/orders` | Admin, Operator |
| `POST` | `/api/orders/{id}/confirm` · `ship` · `deliver` · `cancel` | Admin, Operator |
| `GET` `POST` | `/api/users` | Admin |

## Project structure

```text
backend/
  OrderFlow.Domain/          entities, business rules, DomainException
  OrderFlow.Application/     Features/<Feature>/<UseCase>/ (command or query, validator, handler),
                             pipeline behaviors, interfaces implemented by Infrastructure
  OrderFlow.Infrastructure/  AppDbContext, migrations, JWT, tenant provider, demo seeder
  OrderFlow.API/             thin controllers, authorization policies, exception middleware
docker-compose.dev.yml       local PostgreSQL
```

## Design decisions

- **Application-level isolation instead of PostgreSQL row-level security.** Query filters are easier to debug and to test. RLS remains a possible second layer of defense.
- **`IAppDbContext` exposes `DbSet`s instead of a repository layer.** EF Core already implements the unit of work and repository patterns, so a generic repository would only add indirection.
- **Gapless numbering serializes order creation within a tenant.** That's fine for B2B volumes. A high-volume tenant could switch to a PostgreSQL sequence and accept gaps.
- **Emails are unique across tenants.** Login identifies users by email alone, without a tenant picker, so the same email in two tenants would make it ambiguous.
- **Migrations run at startup only in Development.** With several instances in production they should run as a deployment step.

## Roadmap

- [x] **Sprint 1:** domain model, multi-tenant JWT auth, products, ATP inventory, order lifecycle, role-based authorization, demo seeding
- [ ] **Sprint 2:** React 18 + TypeScript + Redux Toolkit + RTK Query frontend, and automated tests (domain unit tests, integration tests with Testcontainers)
- [ ] **Sprint 3:** reporting module on SQL Server fed from the operational data, plus an analytics dashboard
- [ ] **Sprint 4:** Docker images, AWS deployment (ECR, ECS Fargate, RDS, S3 + CloudFront), infrastructure as code and GitHub Actions CI/CD
