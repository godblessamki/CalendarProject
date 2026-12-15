# Vice City Calendar — Design Document

> **Project**: Personal calendar management system (school project)
> **Technology**: ASP.NET Core 10 MVC, Entity Framework Core (Code-First, SQL Server), ASP.NET Core Identity, Razor views + Bootstrap 5, JWT-secured Web API
> **Author**: Samuel Kouřil
> **Status**: describes the implemented system. The assignment requirements and their compliance status are tracked in [CLAUDE.md](CLAUDE.md); the visual design in [design/DESIGN.md](design/DESIGN.md).

## Contents

1. [Functional requirements](#1-functional-requirements)
2. [Solution architecture](#2-solution-architecture)
3. [Domain model](#3-domain-model)
4. [Database design](#4-database-design)
5. [Application layer](#5-application-layer)
6. [Roles and authorization](#6-roles-and-authorization)
7. [Admin Area](#7-admin-area)
8. [Web API](#8-web-api)
9. [Validation](#9-validation)
10. [Notifications](#10-notifications)
11. [Profile image upload](#11-profile-image-upload)
12. [Startup, migrations and demo data](#12-startup-migrations-and-demo-data)
13. [Testing and logging](#13-testing-and-logging)
14. [Technology stack](#14-technology-stack)

---

## 1. Functional requirements

A registered user can:

| # | Requirement |
|---|-------------|
| F1 | Register, sign in and out, edit their profile (name) and upload a profile image. |
| F2 | Own any number of **calendars** (name, description, colour) and create, edit and delete them. |
| F3 | Create **events** in a calendar: title, description, location, start and end, all-day flag, a category, and a **recurrence** (none, daily, weekly, monthly, yearly, optionally until a date). Recurring events are expanded into occurrences for a requested period. |
| F4 | Classify events with colour-coded **categories** (Meeting, Heist, Street Race, Party, Lay Low, Other). |
| F5 | **Share** a calendar with another user by e-mail with an access level (read-only, read-write, manage). The recipient accepts or declines; the owner or a manager can change or revoke the share. |
| F6 | **Invite** other users to an event; the invitee answers (accept, decline, maybe) and the inviter is notified. |
| F7 | Receive **in-app notifications** (calendar shared, invitation received or answered, event reminder) in a navbar bell and a notification page; mark them as read or delete them. |
| F8 | Set a **reminder** (minutes before the first occurrence) on an event. |
| F9 | See only their own calendars and the calendars shared with them. |
| F10 | Use the same functions through a **Web API** with JWT authentication. |

Administrators and managers additionally have an **Admin Area** (section 7) with statistics and create, read, update and delete for every kind of data. Only administrators manage users and roles.

Non-functional requirements: server-side validation of every input (client-side where possible), responsive Bootstrap UI in English, no SQL in the code base (EF Core only), logging of important actions, automated tests.

## 2. Solution architecture

Four layers, one project each, plus a test project.

```
CalendarApp.Web  ─────────►  CalendarApp.Application  ─────────►  CalendarApp.Domain
       │ (only Program.cs, for DI)          ▲                              ▲
       └──────────────►  CalendarApp.Infrastructure  ───────────────────────┘
                                   └──────────────►  CalendarApp.Application
```

| Project | Contents | References |
|---------|----------|------------|
| **Domain** | Entities, enums, lookup entities, repository and `IUnitOfWork` interfaces. No Identity or EF types. | – |
| **Application** | Service interfaces and implementations, ViewModels, DTOs, mapping, validation attributes, `ServiceResult`. | Domain |
| **Infrastructure** | `ApplicationDbContext`, Fluent API configurations, migrations, repositories, `UnitOfWork`, `ApplicationUser`, Identity-backed services (`AccountService`, `UserService`, `AdminUserService`, `ApiAuthService`), JWT, file storage, seeding. | Domain, Application |
| **Web** | MVC controllers, Admin Area, API controllers, Razor views, `wwwroot`, `Program.cs`. | Application; Infrastructure **only** in `Program.cs` for DI |
| **Tests** | xUnit tests per layer. | all |

Infrastructure references Application because it implements Application-defined interfaces that need Identity or the file system. Application never references Infrastructure.

Rules that follow from the assignment:

* All functionality goes through Application **services**; controllers only pass the current user id and the posted model to a service and turn the `ServiceResult` into an HTTP result. No `DbContext`, repository or Identity type appears in a controller.
* The **repository pattern** is used in the correct layer: interfaces in Domain, implementations in Infrastructure. Repositories only stage changes; the **Unit of Work** (`IUnitOfWork`, generic `UnitOfWork<TContext>`) is the only thing that saves, so one service call commits atomically (for example a share plus its notification).
* There is **no SQL** anywhere; queries are LINQ over EF Core.

## 3. Domain model

Entities (Domain):

| Entity | Purpose | Main properties |
|--------|---------|-----------------|
| `Calendar` | A user's calendar | `Name`, `Description`, `Color`, `CreatedAt`, `UpdatedAt`, `OwnerId` |
| `Event` | An event of a calendar | `Title`, `Description`, `Location`, `StartDate`, `EndDate`, `IsAllDay`, `Recurrence`, `RecurrenceEndDate`, `CalendarId`, `CategoryId?` |
| `Category` | Colour-coded event category | `Name`, `Color`, `Icon` |
| `CalendarShare` | A calendar shared with a user | `CalendarId`, `SharedWithUserId`, `AccessLevel`, `IsAccepted`, `SharedAt` |
| `Invitation` | An invitation of a user to an event | `EventId`, `InvitedUserId`, `InvitedByUserId`, `Status`, `Message`, `SentAt`, `RespondedAt` |
| `Notification` | An in-app notification | `UserId`, `Type`, `Message`, `IsRead`, `ReadAt`, `RemindAt`, `EventId?`, `CreatedAt` |

`ApplicationUser` (Identity user with `FirstName`, `LastName`, `ProfileImagePath`, `CreatedAt`) lives in **Infrastructure**. Domain entities refer to users only by a plain `string` id (`OwnerId`, `SharedWithUserId`, `InvitedUserId`, `InvitedByUserId`, `UserId`) without a navigation property, which keeps Identity out of Domain.

Enums: `RecurrenceType` (None, Daily, Weekly, Monthly, Yearly), `ShareAccessLevel` (ReadOnly, ReadWrite, Manage), `InvitationStatus` (Pending, Accepted, Declined, Tentative), `NotificationType` (EventReminder, EventInvitation, InvitationResponse, CalendarShared, System).

Each enum is backed by a **lookup table** (`RecurrenceTypeLookup`, `ShareAccessLevelLookup`, `InvitationStatusLookup`, `NotificationTypeLookup`) whose id is the enum value, seeded from the enum; the entity's enum column has a foreign key to it. Adding an enum value therefore needs a migration.

Conventions: `CreatedAt`, `SentAt` and `ReadAt` are UTC; event dates are wall-clock (local) times. An all-day event starts at midnight of its first day and ends at midnight after its last day.

### ViewModels and DTOs

User-facing ViewModels (calendars, events, shares, invitations, notifications, login, registration, profile), Admin ViewModels (`AdminCalendarFormViewModel`, `AdminNotificationViewModel`, `AdminShareViewModel`, `AdminInvitationFormViewModel`, `AdminUserFormViewModel`, `AdminDashboardViewModel`, …), the generic `PagedViewModel<T>` with `AdminListQuery`, and DTOs (`UserSummaryDto`, `LookupItemDto`, `CalendarApiDto`, `EventApiDto`, `AuthTokensDto`, request DTOs of the API). Mapping between entities and ViewModels is hand-written in `Application/Mapping`.

## 4. Database design

### 4.1 ER diagram

```mermaid
erDiagram
    ApplicationUser ||--o{ Calendar : "owns (OwnerId)"
    ApplicationUser ||--o{ CalendarShare : "receives (SharedWithUserId)"
    ApplicationUser ||--o{ Invitation : "is invited (InvitedUserId)"
    ApplicationUser ||--o{ Notification : "gets (UserId)"
    Calendar ||--o{ Event : contains
    Calendar ||--o{ CalendarShare : "is shared by"
    Category |o--o{ Event : classifies
    Event ||--o{ Invitation : has
    Event |o--o{ Notification : "relates to"

    ApplicationUser {
        string Id PK
        string Email
        string FirstName
        string LastName
        string ProfileImagePath
        datetime CreatedAt
    }
    Calendar {
        int Id PK
        string Name
        string Description
        string Color
        string OwnerId FK
    }
    Event {
        int Id PK
        string Title
        datetime StartDate
        datetime EndDate
        bool IsAllDay
        int Recurrence FK
        datetime RecurrenceEndDate
        int CalendarId FK
        int CategoryId FK
    }
    Category {
        int Id PK
        string Name
        string Color
        string Icon
    }
    CalendarShare {
        int Id PK
        int CalendarId FK
        string SharedWithUserId FK
        int AccessLevel FK
        bool IsAccepted
    }
    Invitation {
        int Id PK
        int EventId FK
        string InvitedUserId FK
        string InvitedByUserId
        int Status FK
        string Message
    }
    Notification {
        int Id PK
        string UserId FK
        int EventId FK
        int Type FK
        string Message
        bool IsRead
        datetime RemindAt
    }
```

The four lookup tables (`RecurrenceTypeLookup`, `ShareAccessLevelLookup`, `InvitationStatusLookup`, `NotificationTypeLookup`) are referenced by the `Recurrence`, `AccessLevel`, `Status` and `Type` columns and are left out of the diagram. `Invitation.InvitedByUserId` is a plain column without a foreign key.

### 4.2 Relationships and delete behaviour

| Relationship | Delete |
|--------------|--------|
| `Calendar.OwnerId` → user | cascade |
| `Event.CalendarId` → `Calendar` | cascade |
| `Event.CategoryId` → `Category` | set null |
| `CalendarShare.CalendarId` → `Calendar` | cascade |
| `Invitation.EventId` → `Event` | cascade |
| `Notification.EventId` → `Event` | cascade |
| `CalendarShare.SharedWithUserId`, `Invitation.InvitedUserId`, `Notification.UserId` → user | **restrict** |
| enum column → lookup table | restrict |

SQL Server allows only one cascade path to a table, and user → calendar → event/share and event → notification/invitation are already cascading. The direct user foreign keys of the last three tables are therefore `Restrict`, and deleting a user (`AdminUserService`) removes those rows explicitly in one transaction. Unique indexes: one share per (calendar, user) and one invitation per (event, user).

### 4.3 Provider and migrations

SQL Server (LocalDB on Windows, Docker SQL Server elsewhere; connection string `DefaultConnection`). The schema is created **Code-First** with EF Core migrations (`InitialCreate`), one `IEntityTypeConfiguration<T>` per entity. The tests use SQLite in memory, so the model must stay SQLite-compatible; migrations are verified on a real SQL Server.

## 5. Application layer

Services (interface + implementation):

| Area | Services |
|------|----------|
| User-facing | `ICalendarService`, `IEventService` (incl. recurrence expansion), `ICategoryService`, `ICalendarShareService`, `IInvitationService`, `INotificationService`, `IDashboardService`, `IProfileImageService` |
| Admin | `IAdminCalendarService`, `IAdminEventService`, `IAdminNotificationService`, `IAdminShareService`, `IAdminInvitationService`, `IAdminStatisticsService`, `IAdminUserService` |
| Identity-backed (implemented in Infrastructure) | `IAccountService` (cookie sign-in), `IApiAuthService` (JWT), `IUserService`, `IAdminUserService`, `IFileStorage` |

Services take the current `userId`, return ViewModels and `ServiceResult` / `ServiceResult<T>` (`Success`, `NotFound`, `Forbidden`, `Invalid` with field-level errors that controllers copy to `ModelState`) and never expose entities. Calendar access is resolved by `CalendarAccessResolver` into `None < Read < Write < Manage < Owner` from ownership and accepted shares; granting the `Manage` level is owner-only. Time comes from an injected `TimeProvider`.

## 6. Roles and authorization

| Role | Rights |
|------|--------|
| **Admin** | Everything, including users and roles. |
| **Manager** | Admin Area for the client-facing data (calendars, events, categories, shares, invitations, notifications), but not users, roles or settings. |
| **User** | Their own calendars and events and what is shared with them. |

Registration and sign-in use ASP.NET Core Identity (cookies). The three roles and demo accounts are seeded at startup. A **fallback authorization policy** requires a signed-in user for every endpoint; public pages say `[AllowAnonymous]`. Role rules are attributes (`[Authorize(Roles = Roles.AdminOrManager)]` on `AdminControllerBase`, `Roles.Admin` on `UsersController`); ownership and share rules are checked in the services. `AuthorizationTests` fail when an Admin controller forgets the base class or allows anonymous access.

## 7. Admin Area

`Areas/Admin` with a dashboard (counts, upcoming events, latest events) and a controller with list (search, filters, paging of 15), details, create, edit and delete for: **Calendars, Events, Categories, Notifications, Shares, Invitations** (Admin and Manager) and **Users** (Admin only).

* Admin services do no ownership checks; access is decided by the role attributes alone.
* Owners, recipients and invitees are entered by e-mail.
* The user form can edit e-mail, name and roles. There is **no password hash** in any user ViewModel and no way to change an existing password; an initial password is only accepted when a user is created. An administrator cannot delete themselves, remove their own Admin role, or remove or delete the last administrator.

## 8. Web API

`Controllers/Api`, routes under `/api`, JSON, JWT bearer authentication (the cookie is never accepted by the API).

| Endpoint | Description |
|----------|-------------|
| `POST /api/auth/login`, `/register`, `/refresh` | Access token (30 min) and a one-time refresh token (14 days); only the refresh token's hash is stored. |
| `/api/calendars` | CRUD of the user's calendars. |
| `/api/events` | `GET ?from&to&calendarIds` returns occurrences; CRUD of events. |
| `/api/categories` | Read-only. |
| `/api/notifications` | List, `unread-count`, `POST {id}/read`, `read-all`, delete. |
| `/api/calendars/{id}/shares`, `/api/shares/{id}` | Share, list, accept, decline, change level, revoke. |
| `/api/invitations`, `/api/events/{id}/invitations` | List, invite, `PUT {id}/respond`, cancel. |

Errors are RFC 9457 problem details (400 with field errors, 401, 403, 404). The JWT key is configured in the `Jwt` section (development key in `appsettings.json`; override with `Jwt__Key`).

## 9. Validation

* **Server-side**: data annotations on every ViewModel and DTO (`[Required]`, `[StringLength]`, `[Range]`, `[RegularExpression]`, `[EmailAddress]`, `[Compare]`), checked with `ModelState` (MVC) or automatically (`[ApiController]`); services repeat the business rules (access, duplicates, existence).
* **Custom attribute**: `DateAfterAttribute` (Application/Validation) requires a date to be later than another property (event end after start, recurrence end after start). It also provides the client-side rule through `wwwroot/js/validation/dateafter.js` and an adapter registered in `Program.cs`.
* **Client-side**: jQuery Unobtrusive Validation with Bootstrap styles.

## 10. Notifications

Created by the services that cause them: calendar shared, invitation sent, invitation answered, event reminder. The navbar bell (a view component) shows the unread count and the five newest; every item posts to `Notifications/Open`, which marks it read and redirects to the event or list. A reminder is a notification of type `EventReminder` with `RemindAt`; it exists from the start but is hidden until `RemindAt`, so no background job is needed.

## 11. Profile image upload

`/Profile` lets a user change their name and upload, replace or remove the profile image: `.jpg`, `.jpeg`, `.png`, `.gif`, at most 2 MB, and the content must really be that image type (signature check). The file is stored as `wwwroot/uploads/profiles/{userId}.{ext}` through `IFileStorage` (`LocalFileStorage` refuses paths outside the web root) and the path is saved in `ApplicationUser.ProfileImagePath`. Without an image an avatar with the user's initials is shown.

## 12. Startup, migrations and demo data

`DbInitializer` (called from `Program.cs`, configured by the `Database` section) applies migrations, creates the roles and seeds demo data. Every step is idempotent; a failure (for example no database) is logged and the application still starts.

| Account | Password | Role |
|---------|----------|------|
| `admin@calendar.app` | `Admin123!` | Admin |
| `manager@calendar.app` | `Manager123!` | Manager |
| `user@calendar.app` | `User123!` | User |

Demo content: GTA-flavoured calendars of the user (Heists, Hideout) and the manager's calendars (Crew shared with the user, Mansion Parties pending), events with dates relative to the seeding day, a pending invitation and notifications; default categories.

## 13. Testing and logging

* **Unit tests** (`tests/CalendarApp.Tests`, xUnit) are organised by layer. Controller tests run the real controller over the real services, Unit of Work and an in-memory SQLite database (events, calendars, shares, invitations, notifications, profile, API and all Admin controllers). Further tests cover the repositories, services, recurrence, validation, seeding, Identity-backed services, JWT tokens and the authorization setup.
* **Logging**: Serilog (console and daily rolling file in `logs/`) with request logging; every controller logs creates, updates, deletes and failures with `ILogger<T>`.
* **CI**: GitHub Actions restores, builds in Release and runs the tests on every push and pull request.

## 14. Technology stack

| Component | Technology |
|-----------|-----------|
| Framework | ASP.NET Core 10 MVC (.NET 10 SDK) |
| ORM | Entity Framework Core 10 (Code-First, migrations) |
| Database | SQL Server (tests: SQLite in memory) |
| Authentication | ASP.NET Core Identity (cookies), JWT bearer for the API |
| UI | Razor views, Bootstrap 5, jQuery Unobtrusive Validation; themed design in `design/DESIGN.md` |
| Logging | Serilog |
| Testing | xUnit |
