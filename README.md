# Hospital Management System (HMS)

A Windows Forms desktop application for managing patients, doctors, departments,
appointments, admissions, billing, and reports.

## Technology Stack

| Item         | Technology                          |
|--------------|-------------------------------------|
| Language     | C#                                  |
| UI Framework | Windows Forms (.NET 8)              |
| Database     | SQL Server 2022                     |
| ORM          | Entity Framework Core 8.0.11        |
| IDE          | Visual Studio Code                  |
| Versioning   | Git                                 |

## Project Structure

```text
HospitalManagementSystem/
├── HospitalManagementSystem.slnx        # Solution file
├── docker-compose.yml                   # SQL Server 2022 (Linux dev)
├── dotnet-tools.json                    # dotnet-ef local tool
├── docs/InitialCreate.sql               # Generated schema script
├── .gitignore
└── src/
    ├── HospitalManagementSystem.Core/   # Class library (net8.0) — no UI
    │   ├── HospitalManagementSystem.Core.csproj
    │   ├── appsettings.json             # Connection string + hospital settings
    │   ├── Models/                      # Entity models
    │   ├── Data/                        # HmsDbContext, factory, DbInitializer
    │   ├── Migrations/                  # EF Core migrations
    │   ├── Repositories/                # Data access layer
    │   ├── Services/                    # Business logic layer
    │   └── Utilities/                   # PasswordHasher, helpers
    └── HospitalManagementSystem/        # Windows Forms app (net8.0-windows)
        ├── HospitalManagementSystem.csproj  # references Core, EnableWindowsTargeting
        ├── Program.cs                   # Application entry point
        └── Forms/                       # WinForms UI
```

> **Why two projects?** The EF Core CLI cannot run against a WinForms project on
> Linux (WinForms needs the Windows-only `Microsoft.WindowsDesktop.App` runtime).
> Keeping all non-UI code in a plain `net8.0` class library lets migrations run
> anywhere, while the UI stays 100% Windows Forms.

## Building on Linux (this machine)

The project targets `net8.0-windows` but compiles on Linux thanks to
`<EnableWindowsTargeting>true</EnableWindowsTargeting>` in the `.csproj`.

```bash
dotnet build          # compiles with 0 errors
```

## Running the GUI

Windows Forms can only *run* on Windows. Options:

1. **Windows PC / VM (recommended):** copy the repo (or run `dotnet publish -r win-x64`)
   and execute `src/HospitalManagementSystem/bin/Debug/net8.0-windows/HospitalManagementSystem.exe`.
2. **Wine (optional):** install `wine` plus the Windows .NET 8 Desktop Runtime.

## Database Setup

### Linux (Docker)

```bash
docker compose up -d
```

Starts SQL Server 2022 on `localhost,1433` with:

- Database: `HospitalManagementDb`
- User: `sa`
- Password: `HmsStrong@2026`

> Note: your user may need Docker permissions:
> `sudo usermod -aG docker $USER` (then log out and back in).

### Windows (SQL Server Express / LocalDB)

Replace `ConnectionStrings:DefaultConnection` in `appsettings.json`:

```json
"DefaultConnection": "Server=.\\SQLEXPRESS;Database=HospitalManagementDb;Trusted_Connection=True;TrustServerCertificate=True;"
```

## EF Core Commands

> Only the .NET 10 runtime is installed on this machine, while `dotnet-ef 8.0.11`
> targets .NET 8 — prefix the commands with `DOTNET_ROLL_FORWARD=LatestMajor`.

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet dotnet-ef migrations add <MigrationName> \
  --project src/HospitalManagementSystem.Core --startup-project src/HospitalManagementSystem.Core

DOTNET_ROLL_FORWARD=LatestMajor dotnet dotnet-ef database update \
  --project src/HospitalManagementSystem.Core --startup-project src/HospitalManagementSystem.Core
```

The initial migration is `20261213090749_InitialCreate` and its generated SQL is
available at `docs/InitialCreate.sql`.

## Default Login (seeded)

| Username | Password  | Role  |
|----------|-----------|-------|
| admin    | Admin@123 | Admin |
