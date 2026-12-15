# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

CalendarApp is a personal calendar management system and a graded school project (ASP.NET Core MVC, EF Core code-first, ASP.NET Core Identity, Razor views + Bootstrap 5). Users own multiple calendars with (recurring) events, color-coded categories, share calendars with other users, invite users to events, and get in-app notifications. UI texts are in Slovak.

This file is the source of truth for the assignment requirements and their compliance status. `plan.md` is the design document to hand in (functional requirements, architecture, entities, ER diagram, database design); it describes the implemented system, so update it when the model or architecture changes. Where the two disagree, this file and the code win. Every change must keep the **Assignment requirements** below satisfied; check the **Compliance status** table before and after implementing a feature and update it.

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

## Compliance status (as of 2026-12-15, after #9–#13, #21, #14)

| # | Requirement | Status |
|---|-------------|--------|
| 1 | Design doc | ✅ `plan.md` (up to date, ER diagram in Mermaid); export it to Word/PDF for the hand-in. |
| 2 | ASP.NET Core 10.x | ✅ All projects target `net10.0` with 10.0.x packages; `global.json` pins SDK 10.0.x; CI uses `10.0.x`. |
| 3 | No SQL | ✅ |
| 4 | 4 layers | ✅ |
| 5 | Everything via services | ✅ Services for calendars, events, categories, shares, invitations, notifications, dashboard, users and accounts (`Application/Services`). User-facing controllers exist for calendars, events, shares, invitations and notifications (#9–#13); Admin Area services/controllers exist for calendars, events, categories, notifications, statistics, shares, invitations and users (#14). |
| 6/7 | No Infrastructure in Presentation/controllers | ✅ `AccountController` and `_LoginPartial` use only `IAccountService`/`IUserService`; `Program.cs` is the only Web file referencing Infrastructure. |
| 8 | Code-First + migrations | ✅ `InitialCreate` (SQL Server). |
| 9 | Repository pattern | ✅ Interfaces in Domain, implementations in Infrastructure. |
| 10 | ≥5 entities/VMs, FK | ✅ 6 entities + 4 lookup entities, 17 ViewModels + 2 DTOs, multiple FKs. |
| 11 | Admin Area with edit | ✅ Admin Area with dashboard statistics and full CRUD (search, pagination) for categories, calendars, events, notifications, shares, invitations and users. User editing never exposes or changes the password hash (initial password only when creating). |
| 12 | Validation + custom attribute | ✅ Data annotations on all ViewModels; custom `DateAfterAttribute` (server + client adapter `wwwroot/js/validation/dateafter.js`); services repeat business rules. |
| 13 | Identity, roles | ✅ Register/login via Identity; roles Admin/Manager/User and demo accounts seeded at startup; fallback policy requires sign-in everywhere except `[AllowAnonymous]`; Admin Area requires Admin or Manager (users management will be Admin-only); users see only their own and shared data (service checks). |
| 14 | Responsive UI | ⚠️ Theme foundation (#40: `vicecity.css` tokens, Bootstrap 5.3 dark-mode mapping, self-hosted fonts and Bootstrap Icons) and layout/scenery (#41: sunset sky, own SVG palms, glass navbar with offcanvas menu, footer); base components and auth/home/error pages (#42: gradient/outline buttons, glass cards, dark forms with cyan focus and pink validation, `_EmptyState` partial); month view (#43: glass grid, today pulse, weekend tint, category chips, `+N` popover, empty-cell click creates an event, agenda below `md`); week/day views (#44: `Events/Week`, `Events/Day`, Month/Week/Day segmented switcher, `TimelineViewModel` lays events out by minutes with overlap columns and the orange now line, week falls back to one day below `md`) and the calendar sidebar (checkbox filter kept in localStorage, `site.js` recomputes the month `+N`); feature pages (#45: event detail meta with `bi-clock`/`bi-geo-alt`, `_StatusPill` for invitation status, notification unread dot and relative time via `RelativeTimeExtensions`, glass share modal with the `_AccessLevelPicker` segmented radios, `Shares/Create` kept as no-JS fallback); Admin Area theme (#46: `vc-admin` main class, glass tables with Anton cyan headers, striped rows and pink hover, gradient active page in the pager, neon stat tiles on the dashboard) and the final polish (#47) follow. Bootstrap is the local 5.3.3 copy (the template's 5.1 has no `--bs-*` theming). Spec in `design/DESIGN.md`. |
| 15 | Topic coverage | ✅ Calendar and event CRUD (month list), calendar sharing with accept/decline and access levels, event invitations with answers, notification bell and page, event reminders. Plain Bootstrap; the themed look and the month grid come with the frontend issues. |
| B1 | Upload | ✅ Profile page (`/Profile`) uploads, replaces and removes the profile image (`ProfileImageService`, `LocalFileStorage`); default avatar placeholder with initials (`_Avatar`). |
| B2 | Controller unit tests | ✅ `EventsControllerTests` (the complex one: recurrence, access levels, validation, forbid/not-found paths), `CalendarsControllerTests`, `SharesControllerTests`, `InvitationsControllerTests` and `NotificationsControllerTests` (incl. the bell) run through the real services and Unit of Work over SQLite, next to `CategoriesControllerTests` and the Admin controller tests (`Controllers/Admin`). Shared setup in `TestHelpers/ControllerTestHelper`. |
| B3 | Logging package | ✅ Serilog (`Serilog.AspNetCore`, console + daily rolling file `logs/`), request logging; `AccountController`, all user-facing controllers (calendars, events, shares, invitations, notifications) and the Admin controllers log. New controllers must log too. |
| B4 | Unit of Work | ✅ `IUnitOfWork` (Domain), generic `UnitOfWork<TContext>` + `ApplicationUnitOfWork` (Infrastructure); repositories no longer save. |

## Architecture

- **Domain** (no dependencies): POCO entities, enums, repository interfaces (`IRepository<T>` + one per entity). Must not reference Identity or EF.
- **Application** (→ Domain): service interfaces + implementations, DTOs, ViewModels, validation attributes, entity ↔ VM mapping.
- **Infrastructure** (→ Domain): `ApplicationDbContext`, Fluent API configurations, repositories, migrations, `ApplicationUser`, `DbInitializer`, `UnitOfWork`, Identity-backed services (`AccountService`, `UserService`, `AdminUserService`, `ApiAuthService`), JWT (`Authentication/`). To implement Application-defined interfaces that need Identity or the file system (e.g. `IAccountService`, `IUserService`), Infrastructure must also reference Application. That is allowed; Application must never reference Infrastructure.
- **Web** (→ Application, Infrastructure only for DI in `Program.cs`): MVC controllers, Admin Area, Web API controllers (`Controllers/Api`), Razor views, `wwwroot`.

Patterns that span files:

- **Identity is kept out of Domain.** `ApplicationUser` lives in `Infrastructure/Identity`. Domain entities reference users only through plain `string` FKs (`Calendar.OwnerId`, `CalendarShare.SharedWithUserId`, `Invitation.InvitedUserId`/`InvitedByUserId`, `Notification.UserId`) with no navigation property. Configurations wire them up with `builder.HasOne<ApplicationUser>().WithMany(u => u.X)`.
- **Enums are backed by lookup tables.** Each enum (`RecurrenceType`, `ShareAccessLevel`, `InvitationStatus`, `NotificationType`) has a `*Lookup` entity whose `Id` is the enum (`ValueGeneratedNever`), seeded in `ApplicationDbContext.OnModelCreating` via `HasData` from `Enum.GetValues<T>()`. Entity configs add a restrict-delete FK from the enum property to the lookup. Adding or renaming an enum value requires a new migration.
- **Entity configuration**: one `IEntityTypeConfiguration<T>` per entity in `Infrastructure/Data/Configurations`, auto-applied via `ApplyConfigurationsFromAssembly`.
- **Repositories and Unit of Work**: `Repository<T>` takes any `DbContext` and exposes `protected _context`/`_dbSet`; specific repositories inherit it and add queries. Repositories only stage changes; **only `IUnitOfWork.SaveChangesAsync` (or `CommitTransactionAsync`) persists them**, so one service call commits all its changes atomically (e.g. a share plus its notification). `IUnitOfWork` exposes every repository plus `Repository<T>()`. `UnitOfWork<TContext>` is generic: a second database gets its own DbContext, a subclass `UnitOfWork<OtherContext>` and its own interface.
- **Dependency injection**: `AddInfrastructure(configuration)` (DbContext, Identity incl. password policy, `AddPersistence()` = UoW + repositories, `IUserService`, `IAccountService`) and `AddApplicationServices()` (all Application services, `TimeProvider`). `Program.cs` only calls these, sets the cookie paths, Serilog and the validation adapter provider. Register every new repository/service in the matching extension method.
- **Services**: take the current `userId` as a parameter (controllers read it from `ClaimTypes.NameIdentifier`), return ViewModels and `ServiceResult`/`ServiceResult<T>` (`Success`, `NotFound`, `Forbidden`, `Invalid` with field-level `ServiceError`s for `ModelState`), never entities. Calendar access is resolved by `CalendarAccessResolver` into `CalendarAccess` (None < Read < Write < Manage < Owner) from ownership and accepted shares (`ReadOnly`→Read, `ReadWrite`→Write, `Manage`→Manage). Granting or changing the `Manage` level is owner-only. Invitees may read an event's detail. Mapping is hand-written in `Application/Mapping/EntityMappings.cs`. Time comes from the injected `TimeProvider`: `CreatedAt`/`SentAt`/`ReadAt` are UTC, event dates are wall-clock (local) times.
- **Notifications**: created by the services that trigger them (calendar shared, invitation sent, invitation answered, event reminder). The navbar bell is the `NotificationBell` view component (unread count + the 5 newest); every item posts to `Notifications/Open`, which marks it read and redirects to its event, the calendar list or the notification list. A reminder is a `Notification` of type `EventReminder` with `RemindAt`, created per user from `EventCreateViewModel.ReminderMinutes` (create/edit form) for the event's first occurrence; `NotificationService` hides it until `RemindAt` is reached, so no background job is needed. Edit moves, updates or removes the user's own reminder; deleting the event removes it (cascade).
- **Recurrence**: `IEventService.GetOccurrencesAsync` expands recurring events (`RecurrenceExpander`, offsets always from the original start) into `EventOccurrenceViewModel`s; `RecurrenceEndDate` is inclusive by day.
- **Cascade paths (SQL Server)**: SQL Server rejects a table with two cascade paths from one table (error 1785), and SQLite in the tests does not notice. User → Calendar → Event/Share and Event → Notification/Invitation already cascade, so the **direct** FKs `CalendarShare.SharedWithUserId`, `Invitation.InvitedUserId` and `Notification.UserId` to the user are `Restrict`; `AdminUserService.DeleteAsync` removes those rows explicitly in a transaction. Keep that in mind for every new FK to `AspNetUsers`, and verify migrations on a real SQL Server before merging (see Database).
- **Database**: SQL Server LocalDB (`DefaultConnection` in `src/CalendarApp.Web/appsettings.json`). LocalDB is Windows-only; on macOS run a Docker SQL Server (`docker run -d --name calendar-sql --platform linux/amd64 -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=<password>' -p 14330:1433 mcr.microsoft.com/mssql/server:2022-latest`) and override the connection string with the environment variable `ConnectionStrings__DefaultConnection` (do not commit credentials). `ApplicationDbContextFactory` is the design-time factory for `dotnet ef` and searches several paths for `appsettings.json`, so migrations work from the repo root or the project folders.
- **Auth**: Identity cookie auth. The password policy is set in `AddInfrastructure`, the cookie paths in `Program.cs`. Role names are constants in `Application/Common/Roles.cs` (`Roles.AdminOrManager` for attributes). `Program.cs` sets a **fallback policy requiring an authenticated user**, so every new controller is protected by default; public endpoints say `[AllowAnonymous]` (`HomeController`, Login, Register, AccessDenied). Role rules live in attributes, ownership/share rules in services.
- **Controllers**: user-facing MVC controllers (`Calendars`, `Events`, `Shares`, `Invitations`, `Notifications`) inherit `AppControllerBase` (`SetSuccessMessage` → `TempData["Success"]`), have no `[Authorize]` of their own (fallback policy) and pass `User.GetUserId()` to the services, which decide access. `EventsController.Index` fetches the occurrences of the whole month grid (`MonthGridViewModel.RangeFor`: Monday before the 1st to the Sunday after the last day) into `EventListViewModel.GridOccurrences`; `Grid` (built by `MonthGridViewModel.Build`, pure and unit-tested) places multi-day events on every covered day, `Occurrences` is the month-only subset. Views: `Events/_MonthGrid` (7-column grid from `md`, agenda list below), `_EventChip` (text color from `ColorContrast.TextColorFor`), `+N` popover and color hex readout in `site.js`. `Week`/`Day` actions build an `EventTimelinePageViewModel` (`CalendarHeaderViewModel` gives title and previous/next/today for all three views). Enum labels for the views are in `Web/Extensions/EnumLabelExtensions`. Pure state-changing actions (accept, revoke, respond, mark as read) are POST + redirect; `Invitations/Respond` only follows a `returnUrl` that passes `Url.IsLocalUrl`.
- **Admin Area**: every controller in `Areas/Admin/Controllers` inherits `AdminControllerBase` (an `AppControllerBase`; `[Area("Admin")]`, `[Authorize(Roles = Roles.AdminOrManager)]`, `SetSuccessMessage` → `TempData["Success"]` shown by `_StatusMessage`). Controllers for critical settings (users, roles) add `[Authorize(Roles = Roles.Admin)]`; `UsersController` does, and its `IAdminUserService` is implemented in Infrastructure (`AdminUserService` over `UserManager`): roles are limited to `Roles.All`, you cannot delete yourself, remove your own Admin role or demote/delete the last Admin. `Web/AuthorizationTests` fails when an Admin controller does not inherit the base or allows anonymous access. Admin views reuse the main `_Layout`. Admin services (`IAdminCalendarService`, `IAdminEventService`, `IAdminNotificationService`, `IAdminShareService`, `IAdminInvitationService`, `IAdminStatisticsService`) do no ownership checks: access is decided by the role attributes alone. Lists use `IRepository<T>.GetPagedAsync` (filter expression, ordering, includes, 1-based page, returns `PagedResult<T>`; page size 15 in `AdminPaging`) and `CountAsync`, take an `AdminListQuery` bound from the query string (search, page, filters) and render with the shared `_SearchBar` and `_Pager` partials. Searching uses `ToLower().Contains`, which lowers only ASCII on SQLite (tests) but all letters on SQL Server. Names of users in lists come from `IUserService.GetUserSummariesAsync`; owners and recipients are entered by e-mail in the forms. Event rules shared by the user and Admin event services are in `EventRules`.
- **Web API** (#16, `Web/Controllers/Api`, routes under `/api`): `/api/auth` (login, register, refresh), `/api/calendars`, `/api/events` (`GET ?from&to&calendarIds` returns occurrences, max 366 days), `/api/categories` (read-only), `/api/notifications` (`POST /{id}/read`, `/read-all`, `/unread-count`), `/api/calendars/{id}/shares`, `/api/shares/{id}` (+ `/accept`, `/decline`, `/pending`), `/api/invitations` (`PUT /{id}/respond`), `/api/events/{id}/invitations`. Rules: controllers inherit `ApiControllerBase` (`[ApiController]`, `[Authorize(AuthenticationSchemes = ApiAuth.Scheme)]`) and only pass `User.GetUserId()` to the same Application services as the MVC controllers (requirements #5/#7); only `AuthApiController` is `[AllowAnonymous]`. **JWT bearer** is registered in `AddInfrastructure` next to the Identity cookie, which stays the default scheme: the API never accepts the cookie (no CSRF) and answers 401 instead of redirecting. Errors are problem details; `ApiControllerBase.Failure` maps the `ServiceResult` (404/403/validation 400) because `Forbid()` would go through the cookie scheme. `AuthTokensDto` = access token (`Jwt:AccessTokenMinutes`, claims use `ClaimTypes.*`, `MapInboundClaims = false`) + one-time refresh token `{userId}.{random}` of which only the SHA-256 hash is stored in Identity's user tokens (one per user: a new login or a refresh replaces it). The `Jwt` section of `appsettings.json` holds a development key only; set `Jwt__Key` (at least 32 bytes, checked at startup) elsewhere. DTOs: `CalendarApiDto`, `EventApiDto` (request and response, enums as names), request DTOs in `ApiRequestDtos.cs`; mapping in `Application/Mapping/ApiMappings.cs`. Dates are wall-clock times without a zone. New API controllers must log and extend `AuthorizationTests`.
- **Controller helpers** (`Web/Extensions`): `User.GetUserId()`, `result.AddToModelState(ModelState)` (field errors from `ServiceError.Field`), `result.ToFailureResult(this)` (NotFound → 404, Forbidden → `Forbid()`, Invalid → 400). Controllers log create/edit/delete and failures with `ILogger<T>`.
- **Startup database initialization**: `DbInitializer.InitializeAsync` applies migrations, creates roles and seeds demo data, controlled by the `Database` section of `appsettings.json` (`ApplyMigrations`, `SeedDemoData`). Every step is idempotent: categories only into an empty table, demo users only when their e-mail is missing, demo content (`Data/Seeding/DemoData.cs`) only when no calendar exists. A failure (e.g. no database) is logged and the app still starts.
- **Demo accounts**: `admin@calendar.app`/`Admin123!` (Admin), `manager@calendar.app`/`Manager123!` (Manager), `user@calendar.app`/`User123!` (User). The user has calendars Osobný and Práca, the manager Tím (shared with the user, ReadWrite, accepted) and Firemné akcie (ReadOnly, pending), plus a pending invitation and notifications. Event dates are relative to the seeding day. Default categories (Slovak names): Stretnutie, Prednáška, Šport, Narodeniny, Dovolenka, Iné.
- **Profile image upload (B1)**: `ProfileController` → `IProfileImageService` (Application: allowed `.jpg/.jpeg/.png/.gif`, max 2 MB, content must match the extension's magic bytes, file named `uploads/profiles/{userId}.{ext}`, previous image replaced) → `IFileStorage` (Application interface, `LocalFileStorage` in Infrastructure under the web root, registered from `Program.cs` with `AddFileStorage(WebRootPath)`; refuses paths outside the root) and `IUserService.SetProfileImagePathAsync` (`ApplicationUser.ProfileImagePath`). `wwwroot/uploads/` is git-ignored. The `_Avatar` partial shows the image or a placeholder; `UserSummaryDto.ProfileImagePath` feeds the navbar.
- **All-day events**: `StartDate` is midnight of the first day, `EndDate` midnight after the last day (exclusive end).

## Planned design (not yet implemented)

- **Validation UI**: jQuery Unobtrusive Validation with Bootstrap validation styles (`DateAfter` client rule already wired through `_ValidationScriptsPartial`).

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

`tests/CalendarApp.Tests` (xUnit, references all four projects) is organized by layer (`Domain`, `Application`, `Infrastructure`, `Services`, `Controllers`, `Web`). Tests use **SQLite in-memory** (`SqliteConnection("DataSource=:memory:")` + `EnsureCreated()`), not SQL Server, so model changes must stay SQLite-compatible. `TestHelpers/` has `TestDatabase` (in-memory DB with users Alice/Bob/Carol), `ServiceTestBase` (real services over the real `ApplicationUnitOfWork`, each act/assert in a fresh context), `FakeUserService` and `FixedTimeProvider`. Controller tests (B2) build the controller with real services over `ServiceTestBase`, set `ControllerContext` with a `ClaimsPrincipal` and `TempData`, and assert on the `IActionResult` and the database (see `Controllers/Admin/CategoriesControllerTests`). `DbInitializerTests` run the seeding with `AddIdentityCore` over SQLite (`ApplyMigrations = false`).
