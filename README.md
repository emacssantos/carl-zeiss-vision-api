# Carl Zeiss Vision API

REST API for managing products, stock, product types, and authentication. Built with .NET 10, ASP.NET Core, Entity Framework Core 10, SQL Server, JWT authentication, FluentValidation, HybridCache, Serilog, OpenTelemetry, and Swagger.

## Architecture

The solution uses a layered architecture. Dependencies point inward toward the domain model; HTTP concerns stay in SL, business rules in BL, and persistence in DL.

| Layer | Folder | Responsibility |
| --- | --- | --- |
| DM | `src/CarlZeiss.Vision.Api/DM` | Domain entities (`Product`, `ProductInventory`, `ProductType`, `User`) and EF Core entity configurations, including the SQL sequence used for six-digit product IDs. |
| DL | `src/CarlZeiss.Vision.Api/DL` | `AppDbContext`, generic and specialized repositories, Unit of Work, EF migrations, database seeding, and startup migration/seeding hosted service. |
| BL | `src/CarlZeiss.Vision.Api/BL` | Commands, FluentValidation validators, business services (`ProductService`, `AuthService`), and `Result<T>` error handling. Product types are read through HybridCache as lightweight snapshots; stock is never cached. |
| SL | `src/CarlZeiss.Vision.Api/SL` | API-versioned controllers, request/response DTOs, middleware, and problem-details mapping. |
| Common | `src/CarlZeiss.Vision.Api/Common` | Shared error codes, password hashing (PBKDF2 + per-user salt + pepper), JWT token generation, and health checks. |

More detail on the important trade-offs and assumptions is recorded in [DECISIONS.md](DECISIONS.md).

## Prerequisites

- .NET 10 SDK
- Docker (for SQL Server and for the integration tests, which use Testcontainers)

## Quick start with Docker Compose (recommended)

```bash
docker compose up --build
```

This starts:

- SQL Server 2022 on `localhost:1433` (database `CarlZeissVisionDb`, user `sa`, password `YourStrong!Passw0rd`)
- The API on `http://localhost:8080`

On startup the API applies EF Core migrations and seeds product types, users, and sample products when those tables are empty.

- Swagger UI: `http://localhost:8080/swagger`
- OpenAPI JSON: `http://localhost:8080/swagger/v1/swagger.json`
- Health check: `http://localhost:8080/health`
- Root info: `http://localhost:8080/`

Stop the stack with `docker compose down`. Add `-v` to also delete the database volume and start again from an empty database.

## Local development without Docker for the API

1. Start only SQL Server:

   ```bash
   docker compose up -d sqlserver
   ```

2. Run the API:

   ```bash
   dotnet run --project src/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj
   ```

   By default this uses `http://localhost:5xxx` from launch settings, or set `ASPNETCORE_URLS=http://localhost:8080` to use port 8080.

3. Open Swagger at `/swagger` or call `/health` to verify the API and database connection.

The default connection string in `appsettings.json` points to `localhost,1433`. Override it with the `ConnectionStrings__DefaultConnection` environment variable when needed.

## Seeded users (assessment only)

| Username | Password | Role |
| --- | --- | --- |
| `admin` | `Password123!` | Admin |
| `user` | `Password123!` | User |
| `clinician` | `Password123!` | User |

Passwords are stored as PBKDF2 hashes. Each user row has a distinct random salt, so identical passwords still produce different hashes; a global pepper from configuration is also mixed into every hash. Change these credentials and secrets before any non-local use.

## Authentication

All product and product-type endpoints require a JWT bearer token. Log in first:

```bash
curl -X POST http://localhost:8080/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"userName":"admin","password":"Password123!"}'
```

Use the returned `accessToken` as `Authorization: Bearer {token}` for the calls below.

## Endpoints (v1)

Base path: `/api/v1`. All endpoints below except login require authentication.

| Method | Route | Description |
| --- | --- | --- |
| POST | `/auth/login` | Log in and receive a JWT. |
| GET | `/products` | List active products with current stock. |
| GET | `/products/{id}` | Get one product by its six-digit ID, including stock. |
| POST | `/products` | Create a product. The ID comes from the `dbo.ProductIdSequence` SQL sequence (100000–999999). |
| PUT | `/products/{id}` | Update product name, description, price, and type. |
| DELETE | `/products/{id}` | Deactivate a product (soft delete). |
| POST | `/products/{id}/decrement-stock/{quantity}` | Decrement available stock. Fails when stock is insufficient. |
| POST | `/products/{id}/add-to-stock/{quantity}` | Increment available stock. |
| GET | `/products/search?name={text}` | Search active products by partial name. |
| GET | `/products/stock-level?min={n}&max={m}` | List active products whose available stock is within the inclusive range. |
| GET | `/product-types` | List product types (served through HybridCache). |
| GET | `/health` | Health check, including database connectivity. |

Example — create a product:

```bash
curl -X POST http://localhost:8080/api/v1/products \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{"name":"ZEISS Example Lens","description":"Example","price":199.90,"productTypeId":1,"initialStock":25}'
```

Example — decrement stock:

```bash
curl -X POST http://localhost:8080/api/v1/products/100000/decrement-stock/2 \
  -H "Authorization: Bearer {token}"
```

Errors use RFC 7807 problem details (`application/problem+json`) with a stable numeric `code` and string `errorCode` extension, for example `PRODUCT_NOT_FOUND` (404), `PRODUCT_ALREADY_EXISTS` (409), `STOCK_INSUFFICIENT` (400), `VALIDATION_FAILED` (400), and `INVALID_CREDENTIALS` (401).

## Configuration

Configuration is read from `appsettings.json` and can be overridden with environment variables (`Section__Key`).

| Key | Purpose |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | SQL Server connection string. |
| `JwtSettings__Issuer`, `JwtSettings__Audience`, `JwtSettings__SigningKey`, `JwtSettings__AccessTokenMinutes` | JWT validation and token lifetime. |
| `SecuritySettings__PasswordPepper`, `SecuritySettings__PasswordIterations` | Password hashing pepper and PBKDF2 iterations. |
| `DatabaseSettings__AutoMigrate`, `DatabaseSettings__AutoSeed` | Apply migrations on startup and seed when tables are empty. |

Treat the committed local-development secrets as placeholders. In a real deployment, supply them through environment variables or a secret manager.

## Tests

```bash
# Unit tests (TL/UnitTests): domain rules, validators, password hashing, ProductService/AuthService with mocks
dotnet test tests/CarlZeiss.Vision.Api.UnitTests/CarlZeiss.Vision.Api.UnitTests.csproj

# Integration tests (TL/IntegrationTests): real SQL Server via Testcontainers + WebApplicationFactory
dotnet test tests/CarlZeiss.Vision.Api.IntegrationTests/CarlZeiss.Vision.Api.IntegrationTests.csproj
```

Integration tests need Docker running. They start one SQL Server container for the whole test class, let the API migrate and seed it, log in as the seeded admin, and exercise health, authentication, CRUD, stock operations, search, and stock-range endpoints over HTTP.

## EF Core migrations

The EF tools are pinned in the local tool manifest (`dotnet-tools.json`):

```bash
dotnet tool restore

dotnet ef migrations add <MigrationName> --project src/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj --startup-project src/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj

dotnet ef database update --project src/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj --startup-project src/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj
```

Migrations live in `src/CarlZeiss.Vision.Api/DL/Migrations`. A design-time factory (`AppDbContextFactory`) lets EF tools build the model without starting the web host.

## Observability

- **Logging:** Serilog structured logging to the console, including ASP.NET Core request logging.
- **Tracing/metrics:** OpenTelemetry ASP.NET Core instrumentation with console exporters. Point the exporters at your collector (for example OTLP) in production.
- **Health:** `GET /health` runs a database connectivity check.
- **Caching:** HybridCache is used only for product-type reference data (30-minute entries, stored as lightweight snapshots). Stock quantities and product data are always read from the database.

## Project structure

```text
src/CarlZeiss.Vision.Api/
  BL/            business logic: commands, validators, services
  Common/        errors, security (password hashing, JWT), observability
  DL/            data layer: context, repositories, migrations, seeding
  DM/            domain model: entities and configurations
  SL/            service layer: controllers, DTOs, middleware
tests/
  CarlZeiss.Vision.Api.UnitTests/          TL/UnitTests
  CarlZeiss.Vision.Api.IntegrationTests/   TL/IntegrationTests
Dockerfile
docker-compose.yml
DECISIONS.md
```

## Notes and assumptions

- DELETE deactivates a product instead of physically removing the row, preserving history and referential integrity.
- Full user CRUD is deferred to a future iteration by design; this iteration implements login for seeded users only. See DECISIONS.md.
- Product IDs are allocated by a SQL Server sequence capped at 999999. If the sequence is exhausted, creation fails until the range is intentionally expanded.
