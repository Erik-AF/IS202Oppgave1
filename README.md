# Koordinert — Group 7

Koordinert is an ASP.NET Core MVC web application developed by **Group 7** at the University of Agder. It supports coordination between public actors and resource providers during crises by showing needs, available resources and geographical locations.

## Group 7 — Team Members

| Name | GitHub |
|---|---|
| Erik Forberg | Erik-AF|
| Emma Opoku | emma-opoku|
| Sarah Brooks | BrooksSarah|
| Sindre Solberg | sindrejsolberg |
| Marius Solberg | Marius-solberg|
| Vetle Hvål-Jenssen | VetleUIA |



## Project Goal

The goal is to make crisis coordination easier by allowing public actors to register needs, resource providers to register available resources, and users to view relevant locations on a map. The project uses ASP.NET Core MVC, MariaDB and Docker. It can be started using Docker Compose or .NET Aspire.

## Project Requirements

The application is developed according to the requirements of the assignment.

- ASP.NET Core MVC
- Controller, ViewModel, and View
- Responsive web pages
- Dynamic content retrieved from the web server
- GET and POST requests
- Forms for receiving user input
- Displaying submitted data on another web page
- A map that allows geographical data to be selected and displayed on another web page
- Docker
- GitHub documentation
- Code documentation

## Prerequisites & Getting Started

### Prerequisites

- Git
- Docker Desktop (Linux containers and Docker Compose)
- .NET 10 SDK (required for .NET Aspire)

### Clone the repository

```bash
git clone https://github.com/Erik-AF/IS202Oppgave1
cd IS202Oppgave1
```

### Running the application

| Operating system | Recommended startup method |
|---|---|
| Windows | Docker Compose |
| macOS | .NET Aspire (Docker Compose is also an option) |

#### Option 1 — Docker Compose (recommended for Windows)

During development, Windows Smart App Control (SAC) blocked locally compiled .NET assemblies on some Windows machines. Docker Compose builds and runs the application inside Linux containers, avoiding the need to run these assemblies directly on Windows. Disabling Smart App Control is not required.

1. Start Docker Desktop.
2. Open a terminal in the repository root, where `compose.yaml` is located.
3. Run:

   ```bash
   docker compose up --build
   ```

   To run in the background instead:

   ```bash
   docker compose up -d --build
   ```

4. Wait for MariaDB and the web application to start, then open [http://localhost:5027](http://localhost:5027).

Docker Compose builds the MVC application using the existing Dockerfile, waits for MariaDB to become healthy, and initializes file ownership for the Data Protection volume. EF Core applies database migrations at application startup.

Check container status or application logs:

```bash
docker compose ps
docker compose logs oppgave202
```

Stop the application:

```bash
docker compose down
```

**Important:** Do not use `docker compose down -v` unless you intentionally want to delete the database, uploaded images and Data Protection keys.

#### Option 2 — .NET Aspire (recommended for macOS)

1. Start Docker Desktop.
2. Open a terminal in the repository root and run:

   ```bash
   dotnet run --project IS202Oppgave11.AppHost
   ```

   Alternatively, open the solution in Rider and run `IS202Oppgave11.AppHost`.
3. Open [http://localhost:5027](http://localhost:5027), or click the endpoint for `Oppgave202` in the Aspire dashboard.

Windows users who do not experience Smart App Control issues may also use this method.

### Important notes

- Both methods use the same application code, database engine and database schema.
- Docker Compose and Aspire may use separate Docker volumes, so existing data is not necessarily shared between the two methods.
- Do not run both methods simultaneously because they use the same application port (5027).

## Default / Example Users

The following demo accounts are intended for local development and manual testing only. Do **not** reuse these passwords in production or commit real passwords or secrets.

| User type | Example use | User Name | Password |
|---|---|---|---|
| Public actor | Register a crisis-related need | publicactor@example.com |!RedSideraptors1|
| Resource provider | Register an available resource | provider@example.com | !RiverScuttle1 |
| Admin | Manage users and coordinate resources and needs | admin@example.com |!blueSideGromp1 |

The startup code currently seeds these demo accounts without an environment check. The checked-in database credentials are also intended for local development. Do not expose this prototype to production environments without changing the credential and seeding configuration.

### Two-factor authentication (2FA)

Authenticator-based two-factor authentication is mandatory for `Admin` and `PublicActor` and optional for `ResourceProvider`. On first login, users with mandatory 2FA who have not enrolled are redirected to security settings to set up an authenticator app. Once enrolled, sign-in supports authenticator codes, recovery codes and remembering a device for eight hours. Mandatory 2FA cannot be disabled through security settings.

## Test Data — Available Resources

A proposed sample dataset is provided in [Testdata — Available Resources](Testscenarioer.md) for development and manual testing. These are **example records**, not confirmed preloaded resources in the running application.

## System Architecture

The application is a single **ASP.NET Core MVC application (.NET 10)** with server-rendered Razor views. Controllers use repositories and **Entity Framework Core 9 / Pomelo** to store resources, needs, categories, allocations and resource images in **MariaDB 11**. **ASP.NET Core Identity** stores accounts and roles in the same database and provides cookie authentication.

```text
Browser (Razor HTML, CSS, JavaScript and Leaflet)
    -> routing -> authentication -> MFA middleware -> authorization
    -> MVC controllers -> repositories / Identity / services
    -> ApplicationDbContext -> MariaDB
```

Both **Docker Compose** and **.NET Aspire AppHost** start the web application and MariaDB in Docker using the existing Dockerfile. EF Core migrations are applied when the application starts.

### Persistent Storage

| Docker Compose volume | Purpose |
|---|---|
| `mariadb-data` | Database records, user accounts and new resource images |
| `ressursbilder` | Legacy filesystem-based resource photos |
| `dataprotection-keys` | ASP.NET Core Data Protection keys used for authentication cookies and security tokens |

Docker Compose uses a MariaDB health check and a lightweight Alpine Linux initialization container (`init-permissions`) to set file ownership for the Data Protection volume before the MVC application starts. This avoids manual permission changes on newly created volumes.

Both Docker Compose and Aspire explicitly mount `mariadb-data` at `/var/lib/mysql` and `ressursbilder` at `/app/wwwroot/uploads`. Aspire additionally uses `ContainerLifetime.Persistent` for MariaDB, but does not explicitly mount a Data Protection keys volume or configure a database-readiness dependency.

New resource images are stored as binary data in MariaDB using the `ResourceImage` entity. `ImagePath` points to `/Resource/Image/{id}`, where `id` is the resource ID. The upload volume remains for compatibility with older filesystem-based images.

The system supports direct allocation and provider offers that must be approved by the need's authorized owner or an admin. The main map reads persisted resources and needs through JSON endpoints. All resource and need locations are stored in MariaDB. The main map retrieves persisted geographical data through `/Resource/Geo` and `/Need/Geo`. Resource geographic data is role-protected, while need geographic data is publicly accessible. Administrators have a dedicated dashboard and user management; ownership restrictions still apply to certain operations.

See [System Architecture](SystemArchitecture.md) for the component diagram, data relationships, access control, request flows and current storage limitations.

## Project Structure

```text
IS202Oppgave1/
├── .github/workflows/              # Build, test and database migration CI
├── 202Oppgave/                      # ASP.NET Core MVC web application
│   ├── Controllers/
│   ├── DataAccess/Repositories/
│   ├── Middleware/
│   ├── Migrations/
│   ├── Models/
│   │   ├── Authorization/
│   │   └── Entities/
│   ├── Services/
│   ├── ViewComponents/
│   ├── ViewModels/
│   ├── Views/
│   ├── wwwroot/
│   ├── Program.cs
│   ├── appsettings.json
│   ├── 202Oppgave.csproj
│   └── Dockerfile
├── CrisisSystem.Tests/             # Automated tests
├── IS202Oppgave11.AppHost/          # .NET Aspire orchestration
├── IS202Oppgave11.ServiceDefaults/  # Shared configuration (currently not enabled)
├── IS202Oppgave1.slnx
├── compose.yaml
├── README.md
├── SystemArchitecture.md
└── Testscenarioer.md
```

## Automated Tests and Continuous Integration

`CrisisSystem.Tests` targets .NET 10 and uses xUnit and Moq. Tests cover controllers, form validation, ownership, login/2FA form validation, nearby resource suggestions, provider offers, map functionality and user deletion.

With the .NET 10 SDK installed, run from the repository root:

```bash
dotnet test CrisisSystem.Tests/CrisisSystem.Tests.csproj
```

Manual test scenarios are documented in [Testscenarioer.md](Testscenarioer.md).

GitHub Actions provides two workflows:

- [.NET CI](.github/workflows/dotnet-desktop.yml) restores and builds the solution in Release mode and runs the automated tests on pushes and pull requests targeting `main`, and on manual dispatch.
- [Database CI](.github/workflows/database.yml) checks for pending EF Core model changes and applies migrations to an empty MariaDB 11 database on relevant pushes and pull requests targeting `main`, and on manual dispatch.

## Code Documentation

Code should be documented where necessary to explain functionality that is not immediately clear from the code itself.

Comments should explain **why** something is done rather than unnecessarily describing obvious code.

Example:

```csharp
// Validate the selected coordinates before creating the resource.
if (model.Latitude == null || model.Longitude == null)
{
    // ...
}
```

## GitHub Rules

<details>
<summary>Show Git workflow, branch naming and commit/PR conventions</summary>

Development should be performed on separate branches rather than directly on `main`.

The general workflow is:

```text
Create branch
     ↓
Make changes
     ↓
Commit changes
     ↓
Push branch
     ↓
Create Pull Request
     ↓
Review
     ↓
Merge into main
```

### Branch Naming Convention

Branch names should:

- Use one of the prefixes listed below.
- Use `_` between the prefix and branch name.
- Use lowercase letters.
- Use `-` to separate words.
- Be short and descriptive.

Example:

```text
feat_login-page
```

or:

```text
refactor_login-page-refactor
```

---

## Commit Messages & Pull Request Names

Commit messages and Pull Request names should use the following prefixes.

| Prefix | Usage |
|---|---|
| `feat:` | A new feature |
| `visual:` | Changes that only affect frontend visuals or text (HTML, CSS) |
| `fix:` | A bug fix |
| `docs:` | Documentation-only changes |
| `style:` | Changes that do not affect the meaning of the code, such as formatting or whitespace |
| `refactor:` | A code change that neither fixes a bug nor adds a feature |
| `perf:` | A code change that improves performance |
| `test:` | Adding missing tests or correcting existing tests |
| `build:` | Changes affecting the build system or external dependencies, such as Docker or libraries |
| `chore:` | Other changes that do not modify source or test files |
| `database:` | Changes to data transfer objects, repository, and SQL |
| `revert:` | Reverts a previous commit |
| `security:` | Changes related to application security |

### Examples

```text
feat: added login page
```

```text
visual: improved resource form layout
```

```text
fix: fixed resource form validation
```

```text
docs: updated docker instructions
```

```text
build: added docker configuration
```

</details>

## AI Usage

<details>
<summary>Show AI tools, usage and example prompts</summary>

In this project we have used the language models Claude and ChatGPT as support during development. We used them to get explanations of concepts in ASP.NET Core MVC, HTML and CSS. The usage of AI also contributed with navigating Rider and VS Code, for troubleshooting, and to get suggestions for code and text. All suggestions were reviewed, adapted and tested by the group before being used. 

### Example Prompts

The prompts were originally written in Norwegian and are translated to English here.

**Emma**
- "Explain the code line by line so I can write it myself and understand it"
- "Can I write this code using the C# syntax I learned in IS-110?"
- "What is usually on an about page on a website?"
- "Why is InformationController.cs showing red?"
- "When I press send on the contact form I get no confirmation, what is wrong with KontaktBekreftelse.cshtml?"

**Sarah**
- We are working on a project for Kartverket and Heimevernet as part of the IT and Information Systems programme this year. Help me and explain each step, including possible solution approaches where relevant. I will paste the assignment description, the project case description, and the division of responsibilities. Wait until I write “ready” before responding.
- Provide a specific breakdown of the proposed code solution.
- Chat has refactored the plan. How should areas 4 and 5 be divided between Sarah and Emma without using partial/shared ownership?


**Erik**
- "How does the AppHost.cs builder work and give insight to how i would use a docker container as a builder?"


**Sindre**
- "Explain Vetle's code step by step so I understand how it works in depth."
- "Check my code for mistakes and duplicate sections."
- "Help me troubleshoot why the application will not start."
- "Explain how i can adapt the NEED code to the group's existing solution better."
- "Explain what changes i can make to the need registration page so its consistent with the resource page."

**Marius**
- "Help me identify why the map is not appearing by reviewing my code and screenshots"
- "Help me move the 'back' button below the map on the resource details page"
- "Explain how to commit, push, and merge my changes into main using Rider and Github"
- "Help me add my existing Leaflet map to the resource registration form"

**Vetle**
- "help me understand my part of the assignment by seperating everything into spesific tasks"
- "Which classes should I create for the Resource module"
- "Which methods should I use to register a resource"
- "What's the difference between a controller and a view model, and which one should my form data go through"
- "Why am I getting 'Cannot resolve symbol' for ResourceViewModel in ResourceController.cs"
- "How do I resolve a merge conflict in _Layout.cshtml between my branch and main"

</details>
