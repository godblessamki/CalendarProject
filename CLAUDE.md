# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

CalendarApp is a personal calendar management system and a graded school project (ASP.NET Core MVC, EF Core code-first, ASP.NET Core Identity, Razor views + Bootstrap 5). Users own multiple calendars with (recurring) events, color-coded categories, share calendars with other users, invite users to events, and get in-app notifications. UI texts are in Slovak.

This file is the source of truth for the assignment requirements and their compliance status. `plan.md` is the original design document (ER diagram, full entity definitions, project tree, milestones); it is partly out of date (it still says SQLite, and its milestone checkboxes are not maintained). Where the two disagree, this file and the code win. Every change must keep the **Assignment requirements** below satisfied; check the **Compliance status** table before and after implementing a feature and update it.

## Commands

```bash
dotnet build CalendarApp.sln
dotnet run --project src/CalendarApp.Web
dotnet test                                                    # all tests
dotnet test --filter "FullyQualifiedName~RepositoryTests"      # one class
dotnet test --filter "FullyQualifiedName~RepositoryTests.GenericRepository_CrudOperations_ShouldWorkCorrectly"  # one test

# EF Core migrations (dotnet-ef is a pinned local tool: `dotnet tool restore` first)
dotnet ef migrations add <Name> --project src/CalendarApp.Infrastructure --startup-project src/CalendarApp.Web
dotnet ef database update --project src/CalendarApp.Infrastructure --startup-project src/CalendarApp.Web
```

Requires the .NET 10 SDK (`global.json`). On this Mac the Homebrew `dotnet@8` at `/opt/homebrew/bin/dotnet` shadows the official install in `/usr/local/share/dotnet` (SDK 10.x); if `dotnet --version` shows 8.x, put `/usr/local/share/dotnet` first in `PATH`.

CI (`.github/workflows/build.yml`) runs restore → Release build → `dotnet test` on pushes/PRs to `main` (it installs the SDK version set there; keep it in sync with the target framework).

## Assignment requirements

Mandatory (failing any of these fails the week-7 checkpoint and the defense):

1. Design document: functional requirements and entity/class/database design.
2. ASP.NET Core MVC, **version 10.x or newer**.
3. MVC, multi-layer architecture, OOP. **Not a single line of SQL** in the project (calling a stored procedure is the only exception).
4. At least the layers Presentation, Application, Infrastructure, Domain.
5. **All functionality goes through services** (Application layer).
6. Presentation must not use the Infrastructure layer directly, except for configuration (`Program.cs` DI).
7. Controllers contain no lower-layer logic (no `DbContext`, no repositories, no Identity/EF types).
8. Code-First database with migrations, accessed via EF Core.
9. Repository pattern in the correct layer with the correct interfaces.
10. At least 5 own entities and/or ViewModels/DTOs (EF Core, Identity entities and `ErrorViewModel` do not count); at least one foreign-key relationship.
11. **Admin Area** with controllers and views managing *all* database items, **including editing**. Admin can edit user data but must **not** be able to change the password hash.
12. Server-side validation (client-side preferably too), including **one custom validation attribute** written by us.
13. Registration and login via Identity, at least 2 roles. Admin = all rights. Manager = manages the client-facing parts (here: calendars, events, categories, shares, invitations) but not critical settings (users, roles, permissions, app settings). User/client = uses the system for its purpose and sees only their own data.
14. Responsive UI (Bootstrap or other).
15. The solution must cover the topic sufficiently.

Optional bonus points:

- B1 File/image upload.
- B2 Unit tests (separate project) for the methods of at least one sufficiently complex controller; the tested methods must interact with the repository/database **through a service**.
- B3 Logging: a NuGet logging package (e.g. Serilog), registered, and used in controller methods.
- B4 Unit of Work, ideally supporting multiple DbContexts.

## Compliance status (as of 2026-12-03)

| # | Requirement | Status |
|---|-------------|--------|
| 1 | Design doc | ⚠️ Design lives in this file; the assignment expects a document (e.g. Word) to hand in. |
| 2 | ASP.NET Core 10.x | ✅ All projects target `net10.0` with 10.0.x packages; `global.json` pins SDK 10.0.x; CI uses `10.0.x`. |
| 3 | No SQL | ✅ |
| 4 | 4 layers | ✅ |
| 5 | Everything via services | ❌ No services exist yet (`Application/Services` is empty). |
| 6/7 | No Infrastructure in Presentation/controllers | ❌ `AccountController` uses `ApplicationUser`, `UserManager`, `SignInManager`, `RoleManager` directly and creates roles. Move into an Application `IAccountService` implemented in Infrastructure. |
| 8 | Code-First + migrations | ✅ `InitialCreate` (SQL Server). |
| 9 | Repository pattern | ✅ Interfaces in Domain, implementations in Infrastructure. |
| 10 | ≥5 entities/VMs, FK | ✅ 6 entities + 4 lookup entities, 2 ViewModels, multiple FKs. |
| 11 | Admin Area with edit | ❌ `Areas/Admin` is empty. |
| 12 | Validation + custom attribute | ⚠️ Data annotations on Login/Register VMs and client-side scripts exist; `DateAfterAttribute` not implemented. |
| 13 | Identity, roles | ⚠️ Register/login work and assign role `User`; roles `Admin`/`Manager` are never created, no seeding, no `[Authorize(Roles=…)]` anywhere. |
| 14 | Responsive UI | ⚠️ Only the default Bootstrap template. Target design specified in `design/DESIGN.md`, not implemented. |
| 15 | Topic coverage | ❌ No calendar/event/share/invitation/notification UI yet. |
| B1 | Upload | ❌ `ProfileImagePath` column exists, no upload. |
| B2 | Controller unit tests | ❌ Only Domain/repository/DbContext tests; no Moq, no controller tests. |
| B3 | Logging package | ❌ Only built-in `ILogger` injected in `HomeController`, unused. |
| B4 | Unit of Work | ❌ Each repository calls `SaveChangesAsync` itself. |

## Architecture

- **Domain** (no dependencies): POCO entities, enums, repository interfaces (`IRepository<T>` + one per entity). Must not reference Identity or EF.
- **Application** (→ Domain): service interfaces + implementations, DTOs, ViewModels, validation attributes, entity ↔ VM mapping.
- **Infrastructure** (→ Domain): `ApplicationDbContext`, Fluent API configurations, repositories, migrations, `ApplicationUser`, (planned) `DbInitializer`. To implement Application-defined interfaces that need Identity or the file system (e.g. `IAccountService`, `IUserService`), Infrastructure must also reference Application. That is allowed; Application must never reference Infrastructure.
- **Web** (→ Application, Infrastructure only for DI in `Program.cs`): MVC controllers, Admin Area, (planned) API controllers, Razor views, `wwwroot`.

Patterns that span files:

- **Identity is kept out of Domain.** `ApplicationUser` lives in `Infrastructure/Identity`. Domain entities reference users only through plain `string` FKs (`Calendar.OwnerId`, `CalendarShare.SharedWithUserId`, `Invitation.InvitedUserId`/`InvitedByUserId`, `Notification.UserId`) with no navigation property. Configurations wire them up with `builder.HasOne<ApplicationUser>().WithMany(u => u.X)`.
- **Enums are backed by lookup tables.** Each enum (`RecurrenceType`, `ShareAccessLevel`, `InvitationStatus`, `NotificationType`) has a `*Lookup` entity whose `Id` is the enum (`ValueGeneratedNever`), seeded in `ApplicationDbContext.OnModelCreating` via `HasData` from `Enum.GetValues<T>()`. Entity configs add a restrict-delete FK from the enum property to the lookup. Adding or renaming an enum value requires a new migration.
- **Entity configuration**: one `IEntityTypeConfiguration<T>` per entity in `Infrastructure/Data/Configurations`, auto-applied via `ApplyConfigurationsFromAssembly`.
- **Repositories**: `Repository<T>` exposes `protected _context`/`_dbSet`; specific repositories inherit it and add queries. `SaveChangesAsync` is explicit. Every repository (and every new service) must be registered in `Program.cs`.
- **Database**: SQL Server LocalDB (`DefaultConnection` in `src/CalendarApp.Web/appsettings.json`). LocalDB is Windows-only; on macOS point the connection string at a Docker SQL Server. `ApplicationDbContextFactory` is the design-time factory for `dotnet ef` and searches several paths for `appsettings.json`, so migrations work from the repo root or the project folders.
- **Auth**: Identity cookie auth. The password policy and cookie paths are set in `Program.cs`.

## Planned design (not yet implemented)

- **Services** (`Application/Services/{Interfaces,Implementations}`): `EventService`, `CalendarService`, `CategoryService`, `NotificationService`, `CalendarShareService`, `InvitationService`, `FileUploadService`, plus an account/user service for Identity. Ownership and share-based access checks belong in services (resource-based authorization).
- **ViewModels/DTOs**: `EventCreateViewModel`, `EventEditViewModel`, `CalendarDetailViewModel`, `DashboardViewModel`, `NotificationViewModel`, `UserProfileViewModel`, `ShareCalendarViewModel`, `InvitationViewModel`, `EventApiDto`, `CalendarApiDto`.
- **Custom validation**: `Application/Validation/DateAfterAttribute`, a `ValidationAttribute` taking the name of another `DateTime` property, failing when value ≤ that property. Usage: `[DateAfter(nameof(StartDate))]` on `EndDate` (and on `RecurrenceEndDate`).
- **Authorization**: `[Authorize(Roles = "Admin")]` on the Admin Area; `[Authorize(Roles = "Admin,Manager")]` on management features; `[Authorize]` elsewhere.
- **Admin Area** (`Areas/Admin`): `DashboardController` (statistics) plus CRUD controllers and views for Users (password hash excluded from the edit form), Calendars, Events, Categories, Notifications, CalendarShares, Invitations. All list views have server-side pagination and search/filter.
- **Notifications**: a bell in the navbar with an unread-count badge (`ViewComponent` or `_NotificationBell.cshtml` partial), a dropdown of recent items, and a full page with mark-as-read. They are created by the services that trigger them: invitation sent, invitation answered, calendar shared, and event reminder via `Notification.RemindAt`.
- **Profile image upload** (B1): stored as `wwwroot/uploads/profiles/{userId}.{ext}`; `.jpg/.jpeg/.png/.gif`; max 2 MB; path in `ApplicationUser.ProfileImagePath`; default avatar placeholder.
- **Seeding** (`DbInitializer`, on an empty DB): roles Admin/Manager/User; `admin@calendar.app`/`Admin123!`, `manager@calendar.app`/`Manager123!`, `user@calendar.app`/`User123!` (with Personal and Work calendars and sample events); default categories Meeting, Lecture, Sport, Birthday, Holiday, Other (`Category.Icon` holds a Bootstrap icon class).
- **Web API** (optional extension, `Controllers/Api`, JWT bearer next to cookies): `/api/auth` (login, register, refresh), `/api/calendars`, `/api/events`, `/api/categories`, `/api/notifications` (`POST /{id}/read`, `/read-all`), `/api/calendars/{id}/shares`, `/api/invitations` (`PUT /{id}/respond`).
- **Validation UI**: jQuery Unobtrusive Validation with Bootstrap validation styles.

## Frontend design

The full spec is in `design/DESIGN.md`; read it before building or restyling any view. Key rules:

- Theme "Vice City at golden hour": a fixed pastel sunset sky with SVG palm silhouettes behind everything, content on dark glass panels, neon pink and cyan accents (glow only on brand, headings, today, primary hover).
- Colors come only from the `--vc-*` CSS tokens in `wwwroot/css/vicecity.css` (Bootstrap `--bs-*` variables are mapped onto them); never hard-code colors except user data (`Calendar.Color`, `Category.Color`).
- Fonts, self-hosted in `wwwroot/fonts/` (SIL OFL): Yellowtail for brand/titles, Anton for calendar headings, nav and buttons (uppercase), Inter for body text.
- Inspired by the GTA Vice City look, never copied: no Rockstar/GTA logos, assets or names in the UI. `design/wallpaperflare.com_wallpaper.jpg` is a mood reference only and must not be shipped in `wwwroot`.
- Text always sits on glass panels, never directly on the sky; respect `prefers-reduced-motion`.
- The month view is a 7-column glass grid with category-colored event chips; below `md` it collapses into an agenda list.

## Git workflow

- **Never add Claude as a co-author or add any Claude/AI attribution** (no `Co-Authored-By: Claude …` trailer, no "Generated with Claude Code" line) in commits or pull requests.
- One branch per issue: `feature/<issue#>-<short-slug>`; conventional commit messages with the issue number, e.g. `feat(auth): set up ASP.NET Core Identity (#6)`; merge into `main` via pull request.

## Tests

`tests/CalendarApp.Tests` (xUnit) is organized by layer (`Domain`, `Infrastructure`, plus placeholders for `Services` and `Controllers`). Repository/DbContext tests use **SQLite in-memory** (`SqliteConnection("DataSource=:memory:")` + `EnsureCreated()`), not SQL Server, so model changes must stay SQLite-compatible. For B2, add a Web project reference and test controller actions backed by real services over SQLite in-memory repositories (or Moq, which is not yet referenced).
