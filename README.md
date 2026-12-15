# Vice City Calendar

Personal Calendar Management System — a school project built with ASP.NET Core 10.0 MVC.

## Features

- **Multiple Calendars** — create and manage separate calendars (Work, Personal, School)
- **Event Management** — full CRUD with recurring events (daily, weekly, monthly, yearly)
- **Event Categories** — color-coded categories (Meeting, Lecture, Sport, etc.)
- **Calendar Sharing** — share calendars with other users (ReadOnly / ReadWrite / Manage), recipients accept or decline
- **Event Invitations** — invite users to events, accept / decline / maybe
- **In-App Notifications** — navbar bell, reminders and activity alerts
- **Admin Area** — statistics and full management (search, paging, edit) of all data; users and roles for administrators only
- **Web API** — REST endpoints under `/api` with JWT authentication and refresh tokens
- **Profile Image Upload** — user avatars (.jpg/.png/.gif, max 2 MB)

## Tech Stack

| Component | Technology |
|-----------|-----------|
| Backend | ASP.NET Core 10.0 MVC |
| ORM | Entity Framework Core (Code-First) |
| Database | SQL Server (tests: SQLite in memory) |
| Auth | ASP.NET Core Identity (cookies) + JWT bearer for the API |
| Frontend | Razor Views + Bootstrap 5 |
| Logging | Serilog |
| Testing | xUnit |

## Architecture

Multi-layered architecture with strict dependency flow:

```
CalendarApp.Web (Presentation)
    └── CalendarApp.Application (Business Logic, Services, DTOs)
            └── CalendarApp.Domain (Entities, Enums, Interfaces)
    └── CalendarApp.Infrastructure (EF Core, Repositories, Migrations)
            └── CalendarApp.Domain
            └── CalendarApp.Application
```

| Layer | Responsibility |
|-------|---------------|
| **Domain** | Entities, enums, repository interfaces |
| **Application** | Services, DTOs, ViewModels, validation |
| **Infrastructure** | DbContext, repository implementations, migrations, seeding |
| **Web** | MVC & API controllers, views, DI configuration |

## User Roles

| Role | Access |
|------|--------|
| **Admin** | Full system management (Admin Area) |
| **Manager** | Manages calendars, events, user interactions |
| **User** | Own calendars, events, sharing, invitations |

## Getting Started

### Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server: LocalDB on Windows (the default connection string), or a SQL Server in Docker on macOS/Linux:

```bash
docker run -d --name calendar-sql --platform linux/amd64 \
  -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=<strong password>' \
  -p 14330:1433 mcr.microsoft.com/mssql/server:2022-latest
export ConnectionStrings__DefaultConnection='Server=localhost,14330;Database=CalendarApp;User Id=sa;Password=<strong password>;TrustServerCertificate=True'
```

### Run

```bash
git clone https://github.com/godblessamki/CalendarProject.git
cd CalendarProject
dotnet build CalendarApp.sln
dotnet run --project src/CalendarApp.Web
```

On the first start the application applies the migrations, creates the roles and seeds demo data. Demo accounts:

| E-mail | Password | Role |
|--------|----------|------|
| `admin@calendar.app` | `Admin123!` | Admin |
| `manager@calendar.app` | `Manager123!` | Manager |
| `user@calendar.app` | `User123!` | User |

The Web API signs in with `POST /api/auth/login`; the JWT key in `appsettings.json` is for development only, set `Jwt__Key` (at least 32 bytes) in any other environment.

### Run Tests

```bash
dotnet test
```

## Project Structure

```
CalendarApp/
├── src/
│   ├── CalendarApp.Domain/           # Entities, Enums, Interfaces
│   ├── CalendarApp.Application/      # Services, DTOs, ViewModels, Validation
│   ├── CalendarApp.Infrastructure/   # EF Core, Repositories, Migrations
│   └── CalendarApp.Web/             # Controllers, Views, API, Admin Area
├── tests/
│   └── CalendarApp.Tests/           # Unit tests
├── design/                          # Frontend design specification
├── plan.md                          # Design document
└── CLAUDE.md                        # Assignment requirements and compliance status
```

## Documentation

See [plan.md](plan.md) for the design document (functional requirements, architecture, entities, ER diagram, database design), [design/DESIGN.md](design/DESIGN.md) for the visual design, and [CLAUDE.md](CLAUDE.md) for the assignment requirements and their current status.
