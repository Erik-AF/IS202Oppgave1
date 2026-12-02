# System Architecture – CrisisSystem / Ko/ordinert

## Scope and overview

This document describes the implementation in this checkout, reviewed on 2 December 2026. The application is branded **Ko/ordinert** in the interface; the project and solution still use the CrisisSystem/IS202Oppgave1 names.

The system is a single **ASP.NET Core MVC application targeting .NET 10**, with server-rendered Razor views and JavaScript for maps and interface interactions. It uses **Entity Framework Core 9**, the **Pomelo MySQL provider**, **ASP.NET Core Identity** and **MariaDB 11**. It is not a set of separate business microservices: the controllers, repositories, authentication and views run in the same web application.

## Runtime architecture

```mermaid
flowchart TD
    Browser["Browser: HTML, CSS, JavaScript and Leaflet"]
    Host[".NET Aspire AppHost"]
    Compose["Docker Compose"]
    Web["Oppgave202: ASP.NET Core MVC Docker container"]
    Db["MariaDB 11 Docker container: resourcesdb"]
    Files["Docker volume: ressursbilder (legacy images)"]
    DbVolume["Docker volume: mariadb-data"]
    Keys["Docker volume: dataprotection-keys (Compose only)"]
    Tiles["External map tile providers"]
    Addresses["Kartverket address API"]
    Host -->|"Builds and starts"| Web
    Host -->|"Starts"| Db
    Compose -->|"Builds and starts"| Web
    Compose -->|"Starts and health-checks"| Db
    Browser -->|"HTTP GET/POST and JSON fetch"| Web
    Web -->|"EF Core / Pomelo, SQL on port 3306"| Db
    Db -->|"Persistent database storage"| DbVolume
    Web -.->|"Legacy image files"| Files
    Web -.->|"Data Protection keys (Compose)"| Keys
    Browser -->|"Map tiles"| Tiles
    Web -->|"Reverse geocoding"| Addresses
```

[AppHost.cs](IS202Oppgave11.AppHost/AppHost.cs) defines the MariaDB container and builds the web container from [202Oppgave/Dockerfile](202Oppgave/Dockerfile). The web endpoint is exposed at `http://localhost:5027` with container target port `8080`. The Dockerfile uses separate build, publish and runtime stages and runs the application as a non-root user.

The web application reads `ConnectionStrings:DefaultConnection` from its configuration. The checked-in configuration targets database `resourcesdb` at `mariadb:3306`. AppHost currently does not inject this connection string through an Aspire database reference and does not declare a database-readiness dependency. The application needs a reachable database during startup.

[compose.yaml](compose.yaml) is the alternative orchestration method. It uses the same Dockerfile, explicitly sets the Development environment and connection string, and waits for a healthy MariaDB instance and successful completion of the `init-permissions` container before starting the web application.

| Runtime configuration | Docker Compose | Aspire AppHost |
|---|---|---|
| Web endpoint | `localhost:5027` → `8080` | `localhost:5027` → `8080` |
| MariaDB image | `mariadb:11` | `mariadb:11` |
| Named database and legacy image volumes | Yes | Yes |
| Explicit Data Protection volume | Yes | No |
| Explicit database health check and readiness dependency | Yes | No |
| Data Protection permissions initializer | Yes | No |

These are alternative startup methods, not two services that need to run together. The actual Docker volumes may differ between orchestrators.

## Application layers

```mermaid
flowchart LR
    Request["HTTP request"] --> Routing["Routing"]
    Routing --> Auth["Cookie authentication"]
    Auth --> MFA["RequireMfaMiddleware"]
    MFA --> Authorization["Authorization"]
    Authorization --> Controller["MVC controller: validation and access checks"]
    Controller --> Repository["Resource, Need or Allocation repository"]
    Repository --> Context["ApplicationDbContext"]
    Context --> Database["MariaDB"]
    Controller --> Services["Application services"]
    Services --> Context
    Controller --> Identity["UserManager / SignInManager"]
    Identity --> Context
    Controller --> Presentation["Models / ViewModels"]
    Presentation --> View["Razor view / partial / ViewComponent"]
    View --> Response["HTML response"]
    Controller --> Json["JSON response for maps"]
```

| Part | Current responsibility |
|---|---|
| `Controllers/` | Receive requests, validate forms, check access, coordinate persistence and return views, redirects, files or JSON. |
| `Models/Entities/` | Database entities: `Resource`, `Need`, `Category`, `Allocation` and `ResourceImage`. |
| `ApplicationUser` | Identity user extended with application-specific profile data. |
| `Models/` and `ViewModels/` | Presentation data and form data, including validation attributes. These are distinct from the database entities. |
| `DataAccess/Repositories/` | EF Core queries and updates for resources, needs and allocations. Interfaces are registered as scoped dependencies in `Program.cs`. |
| `ApplicationDbContext` | Shared EF Core context for domain tables and Identity tables, including relationships and delete behavior. |
| `Services/` | Nearby resource suggestions, Excel export, Identity seeding, development email logging and transactional user deletion. |
| `Middleware/` | Enforces mandatory MFA after authentication and before authorization. |
| `Models/Authorization/` | Defines role names and role-based MFA requirements. |
| `Views/` and `ViewComponents/` | Server-rendered pages and reusable UI. `AllocatedResourcesViewComponent` loads allocations for a need. Some views also inject the allocation repository directly. |
| `wwwroot/` | Styles, scripts, images and legacy filesystem-based resource photos. Leaflet and Leaflet.draw provide map display and drawing. |

The interface uses custom CSS, responsive layouts, Razor Tag Helpers and client-side validation. It is not a separate frontend application or a general-purpose REST API.

### Controllers

| Controller | Responsibility |
|---|---|
| `HomeController` | Landing page, database-derived need summary, privacy and error pages. |
| `ResourceController` | Resource registration, details, editing, deletion, filtering, Excel export, image uploads and geographic JSON. |
| `NeedController` | Need registration, list, details/confirmation, editing, deletion and geographic JSON. |
| `AllocationController` | Direct allocation, nearby suggestions, provider offers, approval and removal. |
| `AccountController` | Registration, cookie login/logout, authenticator and recovery-code sign-in, self-service account deletion, access-denied page and password reset. |
| `ResourceProviderController` | The provider's overview, own resources and profile settings. |
| `PublicActorController` | The public actor's overview, own needs and profile settings. In this checkout the controller is restricted to the PublicActor role. |
| `AdminController` | Administrator dashboard, user deletion and administrator profile settings. |
| `SecurityController` | Authenticator enrollment, password confirmation, recovery-code generation and 2FA management. |
| `KartController` | Map overview and reverse geocoding. |
| `InformationController` | About, help and contact pages. The contact form returns a confirmation view; it does not store or email submissions. |

## Database and file storage

[ApplicationDbContext.cs](202Oppgave/DataAccess/ApplicationDbContext.cs) inherits from `IdentityDbContext<ApplicationUser, IdentityRole, string>`. Identity accounts and the application's domain data therefore use the same database.

| Relationship | Implementation |
|---|---|
| User → resources | `Resource.UserId` identifies the creator. Nullable for older records; deleting a referenced user is restricted. |
| User → needs | `Need.UserId` identifies the creator. Nullable for older records; deleting a referenced user is restricted. |
| Category → resources | Optional `Resource.CategoryId`. Deleting a category sets the reference to null. Eleven categories are seeded through EF Core. |
| Need → allocations | One-to-many: each need can have multiple allocations. Each allocation references exactly one need through `NeedId`. |
| Resource → allocations | One-to-many: each resource can have multiple allocations. Each allocation references exactly one resource through `ResourceId` and stores state, date and an optional note. There is no direct foreign key between Need and Resource. |
| Resource → resource image | One-to-zero-or-one: `ResourceImage.ResourceId` is unique; deleting a resource cascades to its image. The image stores binary data and content type. |
| Resource/need → allocations | Deleting a resource or need cascades to its allocation rows. Normal need deletion through `NeedRepository` also releases resources that are not attached to another need. Bulk user deletion follows a different path (see below). |

Resources and needs store latitude, longitude and optional `GeometryJson` for drawn geometry. New resource images are stored as binary data (`longblob`) in the `ResourceImages` table, introduced by the `AddResourceImages` migration dated 25 November 2026. Each resource can have at most one associated database image. `Resource.ImagePath` points to `/Resource/Image/{id}`, where `id` is the resource ID. Legacy filesystem paths remain supported through static files.

```mermaid
erDiagram
    ApplicationUser o|--o{ Resource : owns
    ApplicationUser o|--o{ Need : owns
    Category o|--o{ Resource : categorizes
    Need ||--o{ Allocation : has
    Resource ||--o{ Allocation : has
    Resource ||--o| ResourceImage : has
```

The diagram omits internal Identity tables.

Schema changes are versioned in `202Oppgave/Migrations/`. The model snapshot is EF Core's reference for generating later migrations; it does not create tables by itself. At startup, `Program.cs` calls `Database.Migrate()` to apply migrations, then seeds roles and example users. Startup fails if migration/database access fails. `ApplicationDbContextFactory` supplies the context to EF tooling at design time.

### Storage lifetime

- **Database records:** resources, needs, categories, allocations, resource images and Identity data are stored in MariaDB, not in application-memory lists.
- **Database persistence:** both startup methods explicitly mount `mariadb-data` at `/var/lib/mysql`. Aspire also uses `ContainerLifetime.Persistent`. Removing the database volume destroys its stored data.
- **Resource images:** new images are stored in MariaDB. Both startup methods retain `ressursbilder` at `/app/wwwroot/uploads` for older images under `uploads/ressurser`.
- **Data Protection:** Compose mounts `dataprotection-keys` at `/home/app/.aspnet/DataProtection-Keys` and uses an Alpine initialization container to set ownership to UID/GID 1654. Aspire does not explicitly configure an equivalent volume, so cookie/key persistence across web-container replacement is not assured.
- **Map data:** All resource and need locations are stored in MariaDB through the existing repositories. The map retrieves persisted data through `/Resource/Geo` and `/Need/Geo`. No separate map-point table is required.
## Identity and access control

ASP.NET Core Identity stores users, password hashes, roles and related Identity data in MariaDB. Authentication uses cookies through `SignInManager`; this is not JWT authentication.

- Self-registration allows `ResourceProvider` and `PublicActor`. It does not allow users to select `Admin`.
- Resource creation is restricted to providers and admins; need creation to public actors and admins.
- Controllers perform role and/or ownership checks for protected operations. Rules differ by action: for example, `NeedController` editing/deletion requires the actual creator, while allocation approval/removal allows the need's creator in the PublicActor role or an admin.
- Providers can offer only resources they own. Ownership is checked again on submission, rather than trusting hidden resource IDs.
- Form validation uses model validation. State-changing resource, need and allocation forms use POST and antiforgery validation.
- Login enables lockout after five failed attempts for five minutes. Email confirmation is not required in the current configuration.
- Password-reset emails use `ConsoleEmailSender`, which writes the message to application logs. No external email delivery service is configured.

### Multi-factor authentication and security

`MfaRequirements` requires MFA for `Admin` and `PublicActor`; enrollment is optional for `ResourceProvider`. `RequireMfaMiddleware` runs after cookie authentication and before authorization. Mandatory users without 2FA enabled may access enrollment actions and logout; other GET requests redirect to `/Security/Index`, while other non-GET requests return HTTP 403. Once enrolled, the middleware requires an `amr=mfa` claim or a remembered two-factor client, except for logout. Otherwise it signs the user out and redirects to login.

`SecurityController` supports authenticator setup with QR codes, password confirmation and recovery codes. Mandatory users cannot disable 2FA through security settings. `AccountController` supports authenticator and recovery-code login. The temporary two-factor cookie expires after five minutes; the remembered-client cookie expires after eight hours without sliding expiration. Security stamp validation is configured at one-minute intervals.

`Program.cs` configures HttpOnly cookies, SameSite Lax for the application and remembered-client cookies, and secure cookies outside Development. Global `AutoValidateAntiforgeryTokenAttribute` protects unsafe HTTP methods. Responses include `X-Frame-Options: SAMEORIGIN`, `X-Content-Type-Options: nosniff` and `Referrer-Policy: strict-origin-when-cross-origin`; HSTS is enabled outside Development. HTTPS redirection middleware is configured, but the documented local container endpoint is HTTP, not a production TLS deployment.

### Administration and account deletion

The administrator dashboard provides user management and needs overview. Admins can delete other users, while their own account must be deleted via the profile/account flow. `UserDeletionService` starts a database transaction, deletes resources and needs owned by the user, and then deletes the Identity user. If Identity deletion fails, the transaction is rolled back; otherwise it is committed. Foreign-key cascades remove associated allocations and database images.

### Current access boundaries and limitations

- `NeedController.Index`, `Confirmation` and `Geo` do not require authentication. Need geographic JSON includes descriptions, coordinates and geometry. Creation and modification have separate access checks.
- `/Resource/Image/{id}` requires authentication but has no additional role or ownership check in the action. Legacy static files are served before authentication middleware.
- Demo accounts are seeded without an environment guard, and local database credentials are checked into the repository. These are prototype settings, not a production security configuration.
- Bulk user deletion bypasses `NeedRepository`'s resource-release logic. A resource owned by another user may retain its reserved/unavailable status after a related need and allocation are removed. This is a potential consistency issue, not a verified runtime failure. Bulk deletion also does not explicitly clean up legacy image files.

## Main request flows

### Registration and editing

1. A GET request renders a form with a ViewModel.
2. The browser submits fields and map coordinates/geometry in a POST.
3. The controller validates the model and checks the user's access. Invalid data returns the form with errors.
4. Valid input is mapped to an entity and saved through a repository and `ApplicationDbContext`.
5. The controller redirects to the details/confirmation page, which reloads the saved data.

New image uploads are read into memory by `ResourceController`, saved through `ResourceRepository` as binary data and served through `/Resource/Image/{id}` using the stored content type. The resource stores the endpoint path. Replacing or deleting a resource also attempts to remove its older filesystem image if applicable.

### Allocation and provider offers

**Direct allocation:** PublicActor/Admin selects available resources and a need. `AllocateAsync` creates `Bekreftet` allocations and sets the resources to `Utilgjengelig`. The need-based suggestion page searches available resources within 5 km using Haversine distance, applies search/category filters and shows at most the three nearest matches.

**Provider offer:**

1. “Tilby ressurs” opens `/Allocation/Create` with the selected resource.
2. “Send til godkjenning” creates a `Forespurt` allocation and sets the resource to `Reservert`.
3. The offer appears under the need as awaiting approval.
4. The need's authorized owner or admin can approve it: state becomes `Bekreftet`, resource status becomes `Utilgjengelig`.
5. Removing the offer/allocation releases the resource if no other allocation references it.

Offer reservation and approval use database transactions and conditional updates to avoid processing the same offer/reservation twice. The existing allocation state is reused; there is no separate offer table.

### Map display

The main overview at `/Kart/Oversikt` fetches JSON from `/Resource/Geo` and `/Need/Geo`. Those endpoints read repository data and expose coordinates/geometry for Leaflet. Resource geographic data is role-protected; provider-only users receive their own resources. Need geographic data is not authentication-protected.

Map backgrounds are loaded directly by the browser: OpenStreetMap standard tiles, OpenTopoMap topographic tiles and Esri World Imagery satellite tiles. `wwwroot/js/map-layers.js` supplies the shared layer selector. Changing the background does not change the stored markers or drawings.

Address suggestions for selected coordinates go through `/Kart/ReverseGeocode`, which calls Kartverket's address API from the web application. Failed lookups return an error response so the user can enter the location manually.

These are HTTP request/response flows. There is no SignalR hub, message queue or background notification worker in this checkout.

## Startup and observability

`Program.cs` registers MVC, repositories, EF Core and Identity, applies migrations and seeds Identity data. It then configures static files, routing, authentication, mandatory MFA middleware, authorization and the default `{controller=Home}/{action=Index}/{id?}` route.

`IS202Oppgave11.ServiceDefaults` contains reusable configuration for service discovery, HTTP client resilience, health checks and OpenTelemetry. Its OTLP export is conditional on `OTEL_EXPORTER_OTLP_ENDPOINT`, and its default endpoints are designed to be mapped only in Development. However, `AddServiceDefaults()` and `MapDefaultEndpoints()` are commented out in the current MVC `Program.cs`. The ServiceDefaults-based telemetry and `/health` and `/alive` endpoints are therefore not active in this checkout. The Compose MariaDB health check is separate and remains configured. The Aspire dashboard shows orchestration state, endpoints and container output.

## Testing and continuous integration

The [CrisisSystem.Tests](CrisisSystem.Tests) project targets .NET 10 and uses xUnit and Moq for automated tests covering controllers, ViewModels, ownership, allocation and offers, map behavior and user deletion. The [.NET CI workflow](.github/workflows/dotnet-desktop.yml) restores and builds the solution and runs the tests. The [Database CI workflow](.github/workflows/database.yml) checks for pending model changes and applies all migrations against a fresh MariaDB 11 service. Manual scenarios are in [Testscenarioer.md](Testscenarioer.md). The presence of these workflows does not establish that a particular CI run has passed.

## Architecture source files

- [Application startup](202Oppgave/Program.cs)
- [Docker Compose orchestration](compose.yaml)
- [MFA middleware](202Oppgave/Middleware/RequireMfaMiddleware.cs)
- [MFA role requirements](202Oppgave/Models/Authorization/MfaRequirements.cs)
- [Security controller](202Oppgave/Controllers/SecurityController.cs)
- [User deletion service](202Oppgave/Services/UserDeletionService.cs)
- [Resource image migration](202Oppgave/Migrations/20261125120606_AddResourceImages.cs)
- [Aspire orchestration](IS202Oppgave11.AppHost/AppHost.cs)
- [Container build](202Oppgave/Dockerfile)
- [Database mapping](202Oppgave/DataAccess/ApplicationDbContext.cs)
- [Repositories](202Oppgave/DataAccess/Repositories)
- [Schema migrations](202Oppgave/Migrations)
- [Shared service configuration](IS202Oppgave11.ServiceDefaults/Extensions.cs)
- [Automated test project](CrisisSystem.Tests/CrisisSystem.Tests.csproj)

[Back to README](README.md)
