# Hospital Management System (HMS)

A Windows Forms desktop application for managing patients, doctors, departments,
appointments, admissions, billing/payments, reports and user accounts — built
with C# (.NET 8), SQL Server and Entity Framework Core.

## Features (9 modules)

| Module | What it does | Key rules |
|--------|--------------|-----------|
| **Login** | Username/password sign-in | PBKDF2-SHA256 hashed passwords (100k iterations), disabled accounts cannot sign in, failed attempts are logged |
| **Dashboard** | KPI cards + recent appointments/payments | Read-only overview |
| **Patients** | Register, search, edit, delete | Deletes only by Admin and only when no appointment/admission/billing history exists |
| **Doctors** | Full CRUD + search | Master data: create/edit/delete is **Admin only** |
| **Departments** | Full CRUD + search, doctor counts | Master data: **Admin only**; unique department names |
| **Appointments** | Book, reschedule, change status | **30-minute rule**: a doctor can never have two `Scheduled` appointments closer than 30 minutes (exactly 30 min apart = allowed); only `Scheduled` slots block; enforced on create *and* reschedule; cancelled slots never block |
| **Admissions** | Admit, edit, discharge | **One active admission per patient** (`DischargeDate IS NULL`); discharge can never precede admission; discharged stays are read-only history |
| **Billing & Payments** | Create bills, record payments | Bill status is **derived**, never typed: `paid ≥ total → Paid`, `0 < paid < total → Partial`, `0 → Unpaid`; a payment can never exceed the outstanding balance; bills with payment history cannot be deleted |
| **Reports** | Status/workload/department/revenue reports | Read-only SQL aggregates, inclusive date range, KPI cards, CSV export |
| **Users** *(Admin)* | Create, disable, reset passwords | Accounts are **disabled, never deleted**; last active admin can never be demoted/disabled; nobody can change their own role/status; password policy 8+ chars with a letter and a digit |

**Roles:** `Admin` = everything. `Staff` = daily front-desk work (patients,
appointments, admissions, billing, reports, own password) but read-only on
doctors/departments, no patient deletion, no user management. Rules are
enforced **inside the services**, not just hidden in the UI.

## Technology Stack

| Item         | Technology                          |
|--------------|-------------------------------------|
| Language     | C# (nullable enabled)               |
| UI Framework | Windows Forms (.NET 8)              |
| Database     | SQL Server 2022 (Docker)            |
| ORM          | Entity Framework Core 8.0.11        |
| IDE          | Visual Studio Code                  |
| Versioning   | Git                                 |

## Project Structure

```text
hospital-managment-system/
├── HospitalManagementSystem.slnx        # Solution file
├── docker-compose.yml                   # SQL Server 2022 (Linux dev)
├── dotnet-tools.json                    # dotnet-ef local tool
├── docs/InitialCreate.sql               # Generated schema script
├── .gitignore
├── src/
│   ├── HospitalManagementSystem.Core/   # Class library (net8.0) — no UI
│   │   ├── appsettings.json             # Connection string + hospital settings
│   │   ├── Models/                      # 8 entities (User, Patient, Doctor,
│   │   │                                #   Department, Appointment, Admission,
│   │   │                                #   Bill, Payment)
│   │   ├── Data/                        # HmsDbContext (Fluent API: CHECKs,
│   │   │                                #   unique indexes, Restrict FKs),
│   │   │                                #   HmsDbContextFactory, DbInitializer
│   │   ├── Migrations/                  # EF Core migrations
│   │   ├── Repositories/                # Data access (order-before-projection)
│   │   ├── Services/                    # Business logic + validation + roles
│   │   └── Utilities/                   # PasswordHasher, SessionManager,
│   │                                    #   Permissions, AppLogger, helpers
│   └── HospitalManagementSystem/        # Windows Forms app (net8.0-windows)
│       ├── Program.cs                   # DI, global exception handlers, login loop
│       └── Forms/                       # 11 forms (Login, Dashboard, Patient,
│                                        #   Doctor, Department, Appointment,
│                                        #   Admission, Billing, Reports, Users,
│                                        #   ChangePassword)
└── tests/
    └── HospitalManagementSystem.Tests/  # 380-check verification suite (console)
```

> **Why two projects?** The EF Core CLI cannot run against a WinForms project on
> Linux (WinForms needs the Windows-only `Microsoft.WindowsDesktop.App` runtime).
> Keeping all non-UI code in a plain `net8.0` class library lets migrations run
> anywhere, while the UI stays 100% Windows Forms.

## Quick Start

### 1. Start SQL Server (Linux / Docker)

```bash
docker compose up -d
```

SQL Server 2022 on `localhost,1433` — database `HospitalManagementDb`,
user `sa`, password `HmsStrong@2026`.

> If Docker refuses with *permission denied*: `sudo usermod -aG docker $USER`
> (then log out and back in).

### 2. Build

```bash
dotnet build        # 0 warnings, 0 errors
```

The project targets `net8.0-windows` but compiles on Linux thanks to
`<EnableWindowsTargeting>true</EnableWindowsTargeting>` in the `.csproj`.

### 3. Create / update the database

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet dotnet-ef database update \
  --project src/HospitalManagementSystem.Core \
  --startup-project src/HospitalManagementSystem.Core
```

> Only the .NET 10 runtime is installed on this machine, while `dotnet-ef 8.0.11`
> targets .NET 8 — hence the `DOTNET_ROLL_FORWARD` prefix.

Seeding (8 patients, 6 doctors, 5 departments, 8 appointments, 2 admissions,
4 bills, 3 payments, 2 users) runs automatically the first time the
application or the test suite starts.

### 4. Run the GUI

Windows Forms can only *run* on Windows:

1. **Windows PC / VM (recommended):** copy the repo (or run
   `dotnet publish -r win-x64`) and execute
   `src/HospitalManagementSystem/bin/Debug/net8.0-windows/HospitalManagementSystem.exe`.
2. **Wine (optional):** install `wine` plus the Windows .NET 8 Desktop Runtime.

### Default logins (seeded)

| Username | Password  | Role  |
|----------|-----------|-------|
| admin    | Admin@123 | Admin |
| staff    | Staff@123 | Staff |

## Testing

The repository includes a 380-check verification suite (sections **A–N**)
covering the database/seed, authentication, dashboard, every module's
business rules, role authorization, user management and logging:

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet run --project tests/HospitalManagementSystem.Tests
```

- Ends with `ALL TESTS PASSED` (or lists the failing checks).
- **Re-runnable:** each section restores the exact seed state first, so the
  suite can run any number of times against the same database.
- Requires SQL Server to be running (`docker compose up -d`).

Sections: A Database+seed · B Authentication · C Dashboard · D Patients ·
E DB constraints · F Doctors · G Departments · H Appointments · I Admissions ·
J Billing & payments · K Reports · L Role authorization · M User management &
passwords · N Logging & hardening.

## Configuration

`src/HospitalManagementSystem.Core/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=HospitalManagementDb;User Id=sa;Password=HmsStrong@2026;TrustServerCertificate=True;Encrypt=False;"
  },
  "HospitalSettings": {
    "HospitalName": "City General Hospital",
    "AppointmentConflictMinutes": 30
  }
}
```

### Windows (SQL Server Express) instead of Docker

Replace `ConnectionStrings:DefaultConnection` with:

```json
"DefaultConnection": "Server=.\\SQLEXPRESS;Database=HospitalManagementDb;Trusted_Connection=True;TrustServerCertificate=True;"
```

## Logging

- Daily file log: `logs/hms-yyyyMMdd.log` next to the executable.
- Records: failed login attempts (username only), disabled-account attempts,
  successful logins, database errors with full detail, and any unexpected UI
  error — so problems survive after an error dialog is dismissed.
- **Passwords are never written anywhere.**
- The logger never throws and is thread-safe; log files are git-ignored.

## Troubleshooting

| Problem | Fix |
|---------|-----|
| *"Cannot reach the database server"* dialog | `sudo docker compose up -d`, then check `docker ps` |
| Docker *permission denied* | `sudo usermod -aG docker $USER` (re-login) |
| Want a completely fresh database | `sudo docker exec hms-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P 'HmsStrong@2026' -C -Q "ALTER DATABASE HospitalManagementDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE HospitalManagementDb;"` then re-run `database update` (seed re-creates on next start) |
| `dotnet-ef` runtime error | Prefix commands with `DOTNET_ROLL_FORWARD=LatestMajor` |
| GUI won't start on Linux | Expected — WinForms runs on Windows only (see *Run the GUI*) |
| Running under Wine: *"Host not found"* on login | Wine cannot resolve `localhost` — use `Server=127.0.0.1,1433` in the connection string |

## EF Core Commands

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet dotnet-ef migrations add <MigrationName> \
  --project src/HospitalManagementSystem.Core --startup-project src/HospitalManagementSystem.Core

DOTNET_ROLL_FORWARD=LatestMajor dotnet dotnet-ef database update \
  --project src/HospitalManagementSystem.Core --startup-project src/HospitalManagementSystem.Core
```

The initial migration is `20261213090749_InitialCreate`; its generated SQL is
in `docs/InitialCreate.sql`.
