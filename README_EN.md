# LogiTrack — Order Management System

[Русская версия](README_RU.md)

LogiTrack is an educational ASP.NET Core Web API for managing inventory items and customer orders. Swagger UI provides an interactive HTTP client for local development.

**Project status.** All five phases are complete. The [solution](LogiTrack.slnx) contains five .NET 10 application projects and one xUnit.net test project. Registration and login are public. The seven inventory and order operations require JWT Bearer authentication. Three GET operations use an in-memory cache.

## Architecture

The project follows the layered structure of the VideogamesLibrary backend. In that application, controllers call application services through interfaces, and repositories access PostgreSQL through EF Core. LogiTrack uses the same separation between domain models, HTTP contracts and storage entities. The API connects the implementations at startup.

| Project | Responsibility in LogiTrack |
| --- | --- |
| [Core](LogiTrack.Core) | Domain models, the `OrderSummary` read model, service and repository interfaces. |
| [Application](LogiTrack.Application) | `InventoryService` and `OrdersService` implement Core interfaces and delegate operations to repositories. |
| [DataAccess](LogiTrack.DataAccess) | Repositories, storage entities, mappings and SQLite migrations. `LogiTrackDbContext` manages inventory, orders and the ASP.NET Core Identity store. |
| [Infrastructure](LogiTrack.Infrastructure) | JWT issuance and EF Core configurations for users and initial roles. |
| [API](LogiTrack.API) | Controllers, HTTP contracts, Swagger UI and dependency injection. Reads the database connection string from `ConnectionStrings:LogiTrack`. |

Inventory and order controllers receive application services through their constructors. The services call repositories backed by `LogiTrackDbContext`. Services, repositories and the context have scoped lifetimes. Controllers pass the request cancellation token through to EF Core.

`AuthController` uses `UserManager<ApplicationUser>`, `SignInManager<ApplicationUser>` and `IJwtProvider`. `AddLogiTrackIdentity()` registers Identity, its EF store and JWT Bearer authentication. At login, `JwtProvider` issues a token. On subsequent requests, `UseAuthentication()` validates the token before `UseAuthorization()` checks access to the operation. The Swagger `AllowAnonymousOperationFilter` clears the Bearer requirement for registration and login.

## Inventory and orders

SQLite generates integer `ItemId` and `OrderId` keys using `INTEGER PRIMARY KEY AUTOINCREMENT`. The `InitialCreate` migration inserts a `Pallet Jack` with quantity 12 in `Warehouse A`. Applying migrations again preserves a single seed record.

One order can contain several inventory items. The indexed foreign key `InventoryItems.OrderId` references `Orders.OrderId`. A null value denotes an available item. Deleting an order releases its items through `ON DELETE SET NULL`. The other columns in both business tables are required. The domain setter and a database `CHECK` constraint both reject negative stock quantities.

`Order.AddItem` returns the number of positions in the order. `RemoveItem` reports whether it found the requested item. An order references existing inventory items by unique IDs. Assigning a position to an order keeps its entire stock quantity together. Splitting that quantity between orders would require an order line with its own quantity.

Both repositories support asynchronous `CreateAsync`, `GetByIdAsync`, `GetAllAsync`, `UpdateAsync` and `DeleteAsync`. Creation returns the generated ID. A missing record yields `null` for a lookup and `false` for an update or deletion. Reads use `AsNoTracking`. Updating an order supplies its complete item list. Order fields and assignments are written in a single transaction. A missing item or an item assigned to another order rolls back the operation.

## Persistent state and read caching

SQLite stores committed inventory, orders, item assignments and Identity data. The API acknowledges a write after it has been saved. A restarted API process starts with an empty `IMemoryCache`. The first authorized GET loads the committed state through the service and repository, builds the response DTO and repopulates the cache. The order ID identifies the stored order. The client holds the JWT used for authorization.

The API registers `IMemoryCache` through `AddMemoryCache()`. Inventory and order lists have a **30-second absolute lifetime**. Details of a committed order have a **five-minute absolute lifetime** so repeated reads can reuse the assembled order and its items. Reads within the interval do not extend it. Empty lists are cached. A missing order returns `404` without creating an entry.

| Cached route | Successful writes that invalidate it |
| --- | --- |
| `GET /api/inventory` | Creating or deleting an inventory item |
| `GET /api/orders` | Creating or deleting an order |
| `GET /api/orders/{id}` | Deleting an order or inventory item invalidates the detail entries for all orders. Each order has its own read key containing its ID. |

Each cache key includes a version for its group. A successful write advances that version. A GET that overlaps the write can populate only the older key. Direct SQLite edits or writes from another application instance become visible to previously cached reads when their entries expire.

On an order-list cache miss, EF Core projects three columns from `Orders`. A detail read uses `Include` to fetch related items in one SQL query. Reads use `AsNoTracking`.

## Local setup

Install a .NET SDK that supports .NET 10 and `dotnet-ef` 10.0.14. Run these PowerShell commands from the repository root. The relative connection string `Data Source=logitrack.db` resolves against the process working directory, so run migrations and start the application from the API directory.

```powershell
dotnet restore LogiTrack.slnx
dotnet build LogiTrack.slnx --no-restore
Set-Location LogiTrack.API
dotnet ef database update --project ../LogiTrack.DataAccess --startup-project .
dotnet run --launch-profile http
```

The `http` profile selects Development. Open Swagger UI and select **Try it out** for an operation. The local database `LogiTrack.API/logitrack.db` is excluded from Git. [Swagger UI](http://localhost:5080/swagger/) · [OpenAPI document](http://localhost:5080/swagger/v1/swagger.json)

## HTTP API

| Method and route | Successful response | Request or resource errors |
| --- | --- | --- |
| `GET /api/inventory` | `200`, an array of items with `itemId`, `name`, `quantity`, `location` | |
| `POST /api/inventory` | `201`, the created item with its generated ID | `400` for invalid input |
| `DELETE /api/inventory/{id}` | `204`, empty body | `404` when absent |
| `GET /api/orders` | `200`, an array of `orderId`, `customerName`, `datePlaced` summaries | |
| `POST /api/orders` | `201`, the order summary and a `Location` header pointing to its details | `400` for invalid input, `404` for a missing item, `409` for an item assigned elsewhere |
| `GET /api/orders/{id}` | `200`, order fields and the `items` array | `404` when absent |
| `DELETE /api/orders/{id}` | `204`, empty body. Items remain in inventory | `404` when absent |

Example body for `POST /api/inventory`:

```json
{ "name": "Cart", "quantity": 2, "location": "Warehouse B" }
```

All three fields are required. Name and location must contain text. Zero is a valid quantity. Validation errors use `ValidationProblemDetails`.

To create an order, send a customer name, placement date and existing available inventory IDs to `POST /api/orders`. For example, when items 1 and 2 are available:

```json
{ "customerName": "Samir", "datePlaced": "2025-04-05", "itemIds": [1, 2] }
```

IDs must be positive and distinct. An empty array creates an empty order. The controller calls `IOrdersService.CreateAsync`. An unavailable item rolls back the order and its assignments. Use GET on the URL from `Location` to read the full order. Detail responses sort items by `itemId`. The order list selects three columns from the `Orders` table.

## Registration, login and access

1. Send `POST /api/auth/register` with `name`, `email` and `password`. A successful `201` response contains `id` (GUID), `name` and `email`. Registration creates a roleless account. Identity enforces the password policy. Validation errors return `400`. Registering the same email again, including a case variant, returns `409`.
2. Send `POST /api/auth/login` with `email` and `password`. A successful `200` response contains the JWT in `accessToken` and sends `Cache-Control: no-store`. An unknown email, incorrect password or temporary lockout returns the same `401` response.
3. Select **Authorize** in Swagger UI and paste the access token. Other HTTP clients should send `Authorization: Bearer <accessToken>`. Login does not issue a cookie.

| Operation | Anonymous | Signed in, no role | Manager | Admin |
| --- | --- | --- | --- | --- |
| Register and log in | Allowed | Allowed | Allowed | Allowed |
| List inventory | 401 | Allowed | Allowed | Allowed |
| Create inventory or access any order operation | 401 | 403 | Allowed | Allowed |
| Delete inventory | 401 | 403 | 403 | Allowed |

`DataAccess/Identity` defines `ApplicationUser : IdentityUser<Guid>`. The model adds `Name` and inherits `Id`, `Email` and `PasswordHash`. The built-in `UserManager<ApplicationUser>` registers accounts, normalizes email addresses, finds users and reads their roles. It uses the standard `PasswordHasher<ApplicationUser>` registered by `AddIdentity`. At login, `SignInManager<ApplicationUser>.CheckPasswordSignInAsync` checks the password and tracks failed attempts.

The EF configurations define the name rules, unique normalized email index and seed data for `Manager` and `Admin`. The API injects them into `LogiTrackDbContext`, which applies them after the base Identity model. The `AddIdentity` migration creates Identity tables and both roles. [Infrastructure configurations](LogiTrack.Infrastructure/Configurations)

**Assigning a role locally.** Roles are assigned manually in SQLite. Copy the GUID returned at registration and substitute it and the intended role in this SQL. It links a user to an existing role in `AspNetUserRoles`.

```sql
INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT u.Id, r.Id
FROM AspNetUsers AS u CROSS JOIN AspNetRoles AS r
WHERE u.Id = '<GUID from registration>' COLLATE NOCASE AND r.Name = 'Manager'
ON CONFLICT (UserId, RoleId) DO NOTHING;
```

Log in again after a role change. A JWT carries `userId` and the roles assigned at issuance. Previously issued tokens retain their role claims until expiry. Issuance and validation use the same `JwtOptions` section in `appsettings.json`. Defaults are `Issuer = LogiTrack`, `Audience = LogiTrack.API` and `ExpiryInMinutes = 600` (10 hours). Override issuer and audience through `JwtOptions__Issuer` and `JwtOptions__Audience`. Validation checks those values, the HS256 signature and the token lifetime. The published symmetric signing key is for local Development. In another environment supply a separate secret of at least 32 bytes through `JwtOptions__SecretKey` and send credentials and tokens over HTTPS.

## Verification results

**Phase 1.** The local database passed integrity and foreign-key checks and contained the seed item with `ItemId = 1`. Checks against an isolated database covered repeat migration application, CRUD for both models, exact display formats, negative stock rejection, rollback of conflicting assignments and retention of inventory after order deletion.

**Phase 2.** All four projects at that stage built in Release without warnings or errors. Two items and an order referencing both were created over HTTP in a temporary database migrated with `InitialCreate`. POST returned `201` with `Location`. GET returned both items with their saved fields. Tests covered empty orders, `400`, `404`, `409` and rollback. The new POST appeared in OpenAPI. The original phase checks also covered order summaries, order deletion, inventory operations and opening Swagger UI in Edge.

**Phase 3.** The Release build completed without warnings or errors. EF confirmed that the model matched the `AddIdentity` migration. Every field of three inventory items and two orders was compared before and after the local database upgrade. Tests on an isolated database verified email login, the 600-minute JWT lifetime and access to seven business operations for every access level. Three simultaneous attempts to register one email produced one `201` and two `409` responses. Production startup rejected the published Development key.

After the EF configurations moved, the model still matched the migration. A temporary account created by the preceding build could still sign in. With the previous settings the API accepted an existing JWT. Changing either issuer or audience allowed a newly issued token and returned `401` for the old one.

To repeat phase 3, run from the repository root with Python 3, the .NET SDK and `dotnet-ef`. The script migrates a temporary SQLite file, starts a separate loopback API process, grants roles only in the fixture and verifies registration, login, claims, role restrictions and the Swagger Bearer scheme.

```powershell
dotnet build LogiTrack.slnx -c Release
python tests/identity_smoke.py
```

**Phase 4.** Before and after caching, Release builds were measured through one authenticated local HTTP client. Each temporary database contained 250 inventory items and 100 orders. The measured order contained 25 items. Each route received 10 warm-up requests and 120 measured requests. `time.perf_counter_ns()` measured from sending GET to reading the complete response body.

| Route | Median before caching | Median with warm cache |
| --- | ---: | ---: |
| `GET /api/inventory` | 1.641 ms | 0.746 ms |
| `GET /api/orders` | 1.256 ms | 0.641 ms |
| `GET /api/orders/1` | 1.255 ms | 0.619 ms |

EF logged 360 SQL commands for the 360 measured GETs before the change and zero with a warm cache. These are local sequential-request results. Run the freshness check and benchmark against the current build with:

```powershell
dotnet build LogiTrack.slnx -c Release
python -B tests/cache_smoke.py
python -B tests/cache_smoke.py --benchmark
```

## Phase 5 verification

The final Release run passed all 14 xUnit.net tests and all three HTTP scenarios, including recovery across two restarts using the same SQLite file.

The xUnit.net tests cover business rules, request contracts, JWTs and controller caching. A controlled clock checks the exact five-minute expiry boundary. An overlapping read and deletion test checks that a late response cannot repopulate the current cache key with a deleted order. [Unit test instructions](tests/LogiTrack.UnitTests/README_unit_tests_EN.md)

Run the complete workflow from the repository root:

```powershell
dotnet test LogiTrack.slnx -c Release
python -B tests/identity_smoke.py
python -B tests/cache_smoke.py
python -B tests/state_smoke.py
```

HTTP checks use disposable SQLite databases. The state scenario creates an inventory item and a two-item order, checks invalid inputs and confirms rollback for an unavailable item. After the first restart it compares the recovered order and inventory with the original responses, then deletes records. After the second restart it checks the deletions and the surviving inventory item. All three API processes use the same test database and JWT signing configuration.

## Project phases

| Phase | Name | Verification |
| --- | --- | --- |
| 1 | Structuring Business Logic and Database Integration | Inventory and order business rules, migrations on an empty SQLite database, persisted reads. |
| 2 | Building RESTful API Endpoints | Requests through Swagger UI, including invalid input and absent resources. |
| 3 | Securing API with ASP.NET Identity | Identity integration and access to protected operations under the configured role rules. |
| 4 | Optimizing Performance with Caching | Repeated reads from memory and freshness after writes. |
| 5 | Integrating State Management and Finalizing the Project | Cache rehydration, two real API restarts, xUnit.net tests and an end-to-end HTTP workflow. |

Update both language editions when the architecture, API behavior or verification steps change.
