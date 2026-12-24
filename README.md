# Hospital Management System (HMS)

A Windows Forms desktop application for managing hospital operations — patients, doctors, departments, appointments, inpatient admissions, billing & payments, analytical reports, and role-based user accounts — built with **C# (.NET 8)**, **Entity Framework Core 8**, and **SQL Server**.

---

## Table of Contents

1. [What It Does (Modules & Capabilities)](#what-it-does-modules--capabilities)
2. [How It Works (Architecture & Internals)](#how-it-works-architecture--internals)
   - [Solution & Layering](#solution--layering)
   - [Application Startup & Session Lifecycle](#application-startup--session-lifecycle)
   - [Single-Window UI Shell & Scoped DI](#single-window-ui-shell--scoped-di)
   - [Data Access & Transaction Model](#data-access--transaction-model)
   - [Database Schema, Constraints & Seeding](#database-schema-constraints--seeding)
   - [Security, Authentication & Role Enforcement](#security-authentication--role-enforcement)
   - [Core Business Rules by Module](#core-business-rules-by-module)
   - [Logging, Audit Trail & Error Handling](#logging-audit-trail--error-handling)
3. [Project Structure](#project-structure)
4. [Quick Start](#quick-start)
5. [Configuration](#configuration)
6. [Testing & Verification](#testing--verification)
7. [EF Core & Troubleshooting](#ef-core--troubleshooting)

---

## What It Does (Modules & Capabilities)

HMS covers 9 functional workspace modules (plus Login and Change Password dialogs) inside a single-window desktop shell:

| Module | What it does | Who can modify |
|--------|--------------|----------------|
| **Login** | Username/password authentication into an active session (`LoginForm`) | All active users |
| **Dashboard** | 6 live KPI cards, quick-action shortcuts (`+ Register Patient`, `+ Book Appointment`, `+ Admit Patient`, `+ Create Bill`), today/recent appointments, and recent payments | Read-only (all roles) |
| **Patients** | Register, search (by ID, name, or phone), edit, delete, and inspect a full **Patient Summary** page (demographics, KPIs, and tabbed appointment/admission/billing history with quick-action buttons) | Create/Edit: `Admin`, `Staff` · Delete: `Admin` only |
| **Doctors** | View, search, create, edit, and delete doctor profiles linked to departments | Read: all · Create/Edit/Delete: `Admin` only |
| **Departments** | View, search, create, edit, and delete hospital departments with assigned doctor counts | Read: all · Create/Edit/Delete: `Admin` only |
| **Appointments** | Book, reschedule, search, filter (by doctor, status, date), view a doctor's daily schedule inside the modal, and mark appointments `Completed` or `Cancelled` | `Admin`, `Staff` |
| **Admissions** | Admit patients to a ward/room, search/filter stays, edit active stays, and record discharges | `Admin`, `Staff` |
| **Billing & Payments** | Create/edit/delete unpaid bills, record partial or full payments (`Cash`, `Card`, `BankTransfer`), void payments, and export printable HTML receipts | Bills & Payments: `Admin`, `Staff` · Void Payment: `Admin` only |
| **Reports** | Generate 6 analytical reports with inclusive date-range presets, 6 summary KPIs, a live horizontal bar chart, and formula-safe CSV export | Read-only (all roles) |
| **Users** | Create accounts, edit roles/active status, and reset user passwords (plus self-service `Change Password` from the sidebar) | `Admin` only (own password: all roles) |

---

## How It Works (Architecture & Internals)

### Solution & Layering

The codebase is split into two source projects in `HospitalManagementSystem.slnx`:

1. **`src/HospitalManagementSystem.Core` (`net8.0` class library)** — Contains all domain models, EF Core `DbContext`, migrations, repositories, services, DTOs, configuration, and security/logging utilities, with **zero WinForms UI references**.
   - *Why separate projects?* The `dotnet-ef` CLI cannot execute design-time commands against a `net8.0-windows` WinForms assembly on Linux. Isolating non-UI logic in a standard `net8.0` library allows EF Core migrations and automated tests to run on both Linux and Windows.
2. **`src/HospitalManagementSystem` (`net8.0-windows` WinForms app)** — Compiles on Linux via `<EnableWindowsTargeting>true</EnableWindowsTargeting>` and runs on Windows (or Wine). Contains `Program.cs`, forms, module views, modals, and UI helpers.

```text
┌──────────────────────────────────────────────────────────────────────┐
│ WinForms UI (HospitalManagementSystem)                               │
│  Program.cs ─▶ LoginForm ─▶ DashboardForm (Shell)                    │
│                                └─▶ BaseModuleView + Modal Forms      │
└───────────────────────────────┬──────────────────────────────────────┘
                                │ calls service interfaces (DTOs/Models)
                                ▼
┌──────────────────────────────────────────────────────────────────────┐
│ Business Layer (HospitalManagementSystem.Core / Services)            │
│  Permissions · ValidationHelper · Business Invariants · AppLogger    │
│  Returns ServiceResult / ServiceResult<T> (no raw exceptions to UI)  │
└───────────────────────────────┬──────────────────────────────────────┘
                                │ calls repository interfaces
                                ▼
┌──────────────────────────────────────────────────────────────────────┐
│ Data Access Layer (Core / Repositories + Data)                       │
│  BaseRepository<T> · Entity Repositories · HmsDbContext (EF Core 8)  │
│  AsNoTracking() reads · Order-before-projection · RepeatableRead TX  │
└───────────────────────────────┬──────────────────────────────────────┘
                                │ SQL Server TDS
                                ▼
┌──────────────────────────────────────────────────────────────────────┐
│ SQL Server 2022 (HospitalManagementDb)                               │
│  8 Tables · CHECK Constraints · Unique Indexes · Restrict FKs        │
└──────────────────────────────────────────────────────────────────────┘
```

### Application Startup & Session Lifecycle

In `src/HospitalManagementSystem/Program.cs`:

1. **Wine Compatibility Check**: Detects `wine_get_version` in `ntdll.dll`; if running under Wine, enables `Switch.Microsoft.Data.SqlClient.UseManagedNetworkingOnWindows` so SqlClient uses managed TCP networking instead of native SNI.
2. **Global Exception Safety Net**: Registers `Application.ThreadException` and `AppDomain.CurrentDomain.UnhandledException` so unhandled errors are logged to disk via `AppLogger.LogError` and displayed cleanly rather than crashing silently.
3. **Dependency Injection**: Registers `HmsDbContext` (`AddHmsDatabase()`) and all repositories/services as scoped dependencies in `Microsoft.Extensions.DependencyInjection`.
4. **Database Migration & Seeding**: `TryInitializeDatabase` opens a scope and runs `DbInitializer.InitializeAsync(db)`, which applies pending EF Core migrations (`MigrateAsync()`) and seeds initial data if `Users` is empty. If SQL Server is unreachable, an error dialog is shown and the application exits.
5. **Login → Shell → Logout Loop**:
   - Opens `LoginForm`. Cancelling exits the process; successful login populates `SessionManager` and returns `DialogResult.OK`.
   - Opens `DashboardForm`. Logging out clears `SessionManager` and returns `DialogResult.OK`, looping back to `LoginForm`. Closing the main window exits the process.

### Single-Window UI Shell & Scoped DI

`DashboardForm` acts as a unified single-window shell:

- **Persistent Navigation**: A left sidebar holds navigation buttons for all modules (hiding `Users` when `Permissions.CanManageUsers` is `false`), plus `Change Password` and `Logout` actions at the bottom.
- **Per-View DI Scopes**: Navigating to an `AppSection` checks `HasUnsavedChanges` on the active `BaseModuleView`, disposes the previous view and its `IServiceScope`, creates a fresh `IServiceScope` (giving the new view a clean `HmsDbContext`), mounts the view into `_viewHost`, and invokes `OnActivatedAsync(NavigationRequest?)`.
- **Cross-Module Navigation**: Views can emit `NavigationRequest(Section, PatientId, PrefillDescription, OpenCreateModal)` via `NavigateTo(...)` — for example, clicking `+ Book Appointment`, `+ Admit Patient`, or `+ Create Bill` from `DashboardView` or a patient's detail page, or creating a bill directly from a completed appointment or discharged admission.
- **Keyboard Shortcuts**: `DashboardForm.ProcessCmdKey` forwards `Ctrl+F` (focus search), `Ctrl+N` (new record), `Ctrl+S`, `F5` (refresh), and `Esc` to the active module view's `HandleShortcut`.

### Data Access & Transaction Model

- **Uniform Result Pattern**: Services never throw validation errors to the UI; every mutation returns `ServiceResult` or `ServiceResult<T>` (`Success`, `ErrorMessage`, optional `Data`). Database and connection errors (`DbUpdateException`, `DbException`) are translated through `DbErrorHelper` into user-safe messages while full stack traces go to the log.
- **Read Performance & EF Core Rules**:
  - Read queries use `AsNoTracking()` and project directly into flat DTO records (`AppointmentListItem`, `AdmissionListItem`, `BillListItem`, etc.) to avoid materializing full entity graphs.
  - Repositories apply `OrderBy` / `OrderByDescending` **before** `.Select(Project)` because EF Core cannot translate ordering over a DTO constructor expression.
  - `DashboardService` awaits queries sequentially because a single EF Core `DbContext` instance does not support concurrent operations.
- **Atomic Transactions**: `BillService.AddPaymentAsync` and `BillService.VoidPaymentAsync` wrap payment sum reads, payment insert/delete, and bill status recalculation inside `IsolationLevel.RepeatableRead` transactions via `IRepository.BeginTransactionAsync`.

### Database Schema, Constraints & Seeding

`HmsDbContext` maps 8 entities (`Users`, `Departments`, `Doctors`, `Patients`, `Appointments`, `Admissions`, `Bills`, `Payments`) with `DeleteBehavior.Restrict` on all foreign keys so historical medical and billing records cannot be cascaded away.

- **Database `CHECK` Constraints**:
  - `Users`: `[Role] IN ('Admin', 'Staff')`
  - `Patients`: `[Gender] IN ('Male', 'Female', 'Other')`
  - `Appointments`: `[Status] IN ('Scheduled', 'Completed', 'Cancelled')`
  - `Admissions`: `[DischargeDate] IS NULL OR [DischargeDate] >= [AdmissionDate]`
  - `Bills`: `[TotalAmount] >= 0` and `[Status] IN ('Unpaid', 'Partial', 'Paid')`
  - `Payments`: `[AmountPaid] > 0` and `[PaymentMethod] IN ('Cash', 'Card', 'BankTransfer')`
- **Indexes**: Unique indexes on `Users.Username`, `Departments.Name`, and `Doctors.Email`; composite index on `Appointments (DoctorId, AppointmentDateTime)` for conflict lookups; indexes on `Patients.PhoneNumber`, `Doctors.DepartmentId`, `Admissions.PatientId`, `Bills.PatientId`, and `Payments.BillId`.
- **Automatic First-Run Seeding** (`DbInitializer`): When `Users` is empty, seeds 2 users (`admin`, `staff`), 5 departments, 6 doctors, 8 patients, 8 appointments, 2 admissions (1 active, 1 discharged), 4 bills, and 3 payments. Seeding is idempotent.

### Security, Authentication & Role Enforcement

- **Password Hashing (`PasswordHasher`)**:
  - Uses PBKDF2-HMAC-SHA256 (`100,000` iterations, `16`-byte random salt, `32`-byte derived key), stored as `{iterations}.{saltBase64}.{hashBase64}`.
  - Implemented via a cross-platform `HMACSHA256` RFC 8018 loop rather than `Rfc2898DeriveBytes.Pbkdf2` (which calls Windows CNG `BCryptDeriveKeyPBKDF2`, unimplemented in Wine), verified byte-identical to standard PBKDF2 vectors, and checked in constant time using `CryptographicOperations.FixedTimeEquals`.
- **Authentication (`AuthService`)**:
  - Missing/wrong username and wrong password return the identical `"Invalid username or password."` error to prevent username enumeration.
  - Disabled accounts (`IsActive == false`) are rejected with `"This account is disabled. Contact the administrator."`
- **Defense-in-Depth Authorization (`Permissions`)**:
  - The UI hides/disables restricted controls for `Staff`, **and** services enforce `Permissions.CanManageMasterData`, `Permissions.CanDeletePatients`, `Permissions.CanManageUsers`, and `Permissions.CanVoidPayments` so rules hold regardless of caller.

### Core Business Rules by Module

- **Patients (`PatientService`)**:
  - Validates name (`<= 100`), gender (`Male`/`Female`/`Other`), DOB (`1900-01-01` to today), address (`<= 250`), and phone (`7–15` digits via `ValidationHelper.IsValidPhone`).
  - `PatientModalForm` runs `FindPotentialDuplicatesAsync` (matching phone number, or matching name + DOB) before creating a new patient and warns the user.
  - Deletion is `Admin`-only and blocked if the patient has any appointments, admissions, or bills.
- **Doctors & Departments (`DoctorService`, `DepartmentService`)**:
  - `Admin`-only create/edit/delete.
  - Doctors require a valid existing department, valid phone, and a unique email (case-insensitive pre-check + DB unique index); doctors with appointment history cannot be deleted.
  - Departments require a unique name; departments with assigned doctors cannot be deleted.
- **Appointments (`AppointmentService`)**:
  - **Conflict buffer (`AppointmentConflictMinutes`, default 30)**: On both create and reschedule, a doctor cannot have two `Scheduled` appointments strictly inside `(dateTime - 30m, dateTime + 30m)`. Exact 30-minute back-to-back slots are allowed; `Completed` and `Cancelled` appointments never block.
  - `AppointmentModalForm` previews the selected doctor's schedule for the chosen date with live slot availability, and warns if the *patient* has an overlapping `Scheduled` appointment in the same window.
  - New appointments start as `Scheduled`. Only `Scheduled` appointments can be edited or transitioned to `Completed` or `Cancelled`; historical records are read-only.
- **Admissions (`AdmissionService`)**:
  - **One active admission per patient**: A patient cannot have two active stays (`DischargeDate IS NULL`) at the same time (checked on create and on patient reassignment during edit).
  - **Room occupancy guard**: Two active admissions cannot occupy the same `Ward` + `RoomNumber` (case-insensitive).
  - **Discharge invariants**: `DischargeDate` can only be set via `DischargeAsync` and cannot precede `AdmissionDate` (same-day discharges clamp timestamps to `>= AdmissionDate`). Discharged stays are immutable.
- **Billing & Payments (`BillService`, `ReceiptBuilder`)**:
  - **Derived Bill Status**: Computed solely by `BillService.ComputeStatus(total, paid)`: `paid >= total → Paid`, `0 < paid < total → Partial`, `0 → Unpaid`.
  - Payments must be `> 0` and cannot exceed `TotalAmount - PaidAmount`.
  - Editing a bill cannot set `TotalAmount` below already-paid amounts or change `PatientId` once payments exist. Bills with payment history cannot be deleted.
  - `VoidPaymentAsync` (`Admin`-only) deletes the payment and recalculates the bill's status inside a transaction.
  - `ReceiptBuilder.BuildHtml` exports a self-contained, print-ready HTML receipt with hospital branding, bill metadata, itemized payments, and balance summary.
- **Reports (`ReportService`, `ReportsView`, `CsvHelper`)**:
  - Computes 6 SQL-backed reports (`Appointments by Status`, `Doctor Workload`, `Department Summary`, `Billing & Revenue`, `Admissions & Ward Occupancy`, `Outstanding Balances`) over an inclusive date window `[from 00:00, to + 1 day 00:00)`.
  - Renders a live GDI+ horizontal bar chart alongside the data grid and exports grids to CSV with `CsvHelper.EscapeCell` formula-injection protection (prefixes `'`, quotes commas/quotes/newlines when cells begin with `=`, `+`, `-`, `@`, `\t`, or `\r`).
- **Users & Passwords (`UserService`)**:
  - Accounts are **disabled (`IsActive = false`), never deleted**.
  - **Self-lockout guard**: Users cannot change their own role or active status.
  - **Last-admin guard**: The final active `Admin` cannot be demoted or disabled.
  - **Password policy**: `8–100` characters, at least one letter and one digit; `ChangeOwnPasswordAsync` verifies the current password and requires the new password to differ.

### Logging, Audit Trail & Error Handling

- Daily append-only log file at `logs/hms-yyyyMMdd.log` next to the executable (thread-safe, best-effort/never-throws, git-ignored).
- Records:
  - `INFO` / `WARN`: Successful logins, failed login attempts, and disabled-account login attempts (usernames only — **passwords are never logged**).
  - `AUDIT`: Operational trail via `AppLogger.Audit` (`actor`, `action`, entity IDs/details) on create/update/delete/status/discharge/payment/void/password events.
  - `ERROR` / `FATAL`: Full exception stack traces from database calls (`DbErrorHelper`) and global UI/AppDomain handlers.

---

## Project Structure

```text
hospital-management-system/
├── HospitalManagementSystem.slnx            # Solution file (src/ Core + WinForms)
├── docker-compose.yml                       # SQL Server 2022 Express container
├── dotnet-tools.json                        # Local dotnet-ef tool (8.0.11)
├── docs/
│   ├── InitialCreate.sql                    # Generated SQL script for InitialCreate
│   ├── system-diagrams.md                   # Use-case diagram + system flowchart
│   └── diagrams/                            # PNG exports for reports
│       ├── use-case-diagram.png
│       └── system-flowchart.png
├── src/
│   ├── HospitalManagementSystem.Core/       # Class library (net8.0) — no UI
│   │   ├── appsettings.json                 # Connection string + HospitalSettings
│   │   ├── Models/                          # 8 EF entities
│   │   ├── Data/                            # HmsDbContext, Factory, DbInitializer, DI
│   │   ├── Migrations/                      # 20261213090749_InitialCreate + Snapshot
│   │   ├── Repositories/                    # BaseRepository, 8 repositories + Interfaces/
│   │   ├── Services/                        # 10 services, Interfaces/, Dtos/
│   │   └── Utilities/                       # PasswordHasher, Permissions, SessionManager,
│   │                                        #   AppConfig, AppLogger, AppTheme, Helpers
│   └── HospitalManagementSystem/            # Windows Forms app (net8.0-windows)
│       ├── Program.cs                       # Entry point, Wine check, DI, login loop
│       ├── Ui/                              # BaseModuleView, BaseModalForm, UiHelper,
│       │                                    #   NavigationContracts, ReceiptBuilder
│       ├── Views/                           # 9 module views (Dashboard, Patients, Doctors,
│       │                                    #   Departments, Appointments, Admissions,
│       │                                    #   Billing, Reports, Users)
│       └── Forms/                           # LoginForm, DashboardForm, ChangePasswordForm
│           └── Modals/                      # 10 modal dialogs (Patient, Doctor, Dept,
│                                            #   Appointment, Admission, Discharge, Bill,
│                                            #   Payment, User, ResetPassword)
└── tests/
    └── HospitalManagementSystem.Tests/      # Verification console app
        ├── Program.cs                       # 385 SQL-backed checks (Sections A–N)
        └── OfflineUnitTests.cs              # 22 pure in-memory unit checks (--unit)
```

**System diagrams:** use-case and system flowchart (Mermaid sources + PNG exports) are in
[`docs/system-diagrams.md`](docs/system-diagrams.md).

---

## Quick Start

### 1. Start SQL Server (Docker)

```bash
docker compose up -d
```

Starts SQL Server 2022 Express (`hms-sqlserver`) on port `1433` — database `HospitalManagementDb`, user `sa`, password `HmsStrong@2026`.

> If Docker reports *permission denied*, run `sudo usermod -aG docker $USER`, then log out and back in.

### 2. Build

```bash
dotnet build
```

Both projects compile on Linux and Windows (`<EnableWindowsTargeting>true</EnableWindowsTargeting>`).

### 3. Apply Migrations

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet dotnet-ef database update \
  --project src/HospitalManagementSystem.Core \
  --startup-project src/HospitalManagementSystem.Core
```

> `DOTNET_ROLL_FORWARD=LatestMajor` allows `dotnet-ef` 8.0.11 (`rollForward: false` in `dotnet-tools.json`) to run when only a newer .NET runtime (e.g., .NET 10) is installed.

Seed data is inserted automatically the first time the application or the integration test suite starts.

### 4. Run the GUI

Windows Forms requires Windows (or Wine) to execute:

1. **Windows PC / VM (recommended):** Build or publish (`dotnet publish src/HospitalManagementSystem -r win-x64`) and run `HospitalManagementSystem.exe`.
2. **Wine on Linux (optional):** Install `wine` with the Windows .NET 8 Desktop Runtime and run the built `.exe` (managed SqlClient networking activates automatically).

### Default Seeded Accounts

| Username | Password  | Role    |
|----------|-----------|---------|
| `admin`  | `Admin@123` | `Admin` |
| `staff`  | `Staff@123` | `Staff` |

---

## Configuration

Shared configuration lives in `src/HospitalManagementSystem.Core/appsettings.json` (linked and copied to the output directory of both projects):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=127.0.0.1,1433;Database=HospitalManagementDb;User Id=sa;Password=HmsStrong@2026;TrustServerCertificate=True;Encrypt=False;"
  },
  "HospitalSettings": {
    "HospitalName": "City General Hospital",
    "AppointmentConflictMinutes": 30
  }
}
```

- `HospitalSettings:AppointmentConflictMinutes`: Controls the doctor scheduling buffer (defaults to `30` if missing or `<= 0`).
- `HospitalSettings:ShowDemoHint`: Optional boolean (defaults to `false`) that shows the demo login hint on `LoginForm`.
- **Windows SQL Server Express:** Replace `DefaultConnection` with:
  ```json
  "DefaultConnection": "Server=.\\SQLEXPRESS;Database=HospitalManagementDb;Trusted_Connection=True;TrustServerCertificate=True;"
  ```

---

## Testing & Verification

The test project (`tests/HospitalManagementSystem.Tests`) provides two verification modes:

### 1. Offline Unit Tests (no database required)

Runs **22 in-memory checks** (`OfflineUnitTests.cs`) covering `CsvHelper` formula escaping, `PasswordHasher`, `ValidationHelper`, `DoctorService` duplicate-email pre-checks, `AdmissionService` room-occupancy conflicts, `BillService` patient-change lock / payment voiding / derived status, and `AppLogger.Audit` using fake repositories:

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet run --project tests/HospitalManagementSystem.Tests -- --unit
```

### 2. Full Integration Suite (requires SQL Server)

Runs **385 checks** across sections **A–N** (`Program.cs`) against `HospitalManagementDb` (each section restores the exact seed state so the suite is repeatable):

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet run --project tests/HospitalManagementSystem.Tests
```

| Section | Coverage |
|---------|----------|
| **A** | Database migration & idempotent seeding |
| **B** | Authentication, disabled accounts, PBKDF2 RFC vectors & round-trip |
| **C** | Dashboard stats & recent activity queries |
| **D** | Patient CRUD, search, duplicate checks & summary |
| **E** | Database `CHECK`, `UNIQUE`, and `Restrict` FK constraints |
| **F** | Doctor CRUD & appointment-history delete guard |
| **G** | Department CRUD, unique names & assigned-doctor delete guard |
| **H** | Appointments & 30-minute conflict window rules |
| **I** | Admissions, single-active-stay, room occupancy & discharge guards |
| **J** | Billing, derived status, atomic payments, voiding & receipts |
| **K** | SQL aggregate reports & inclusive date ranges |
| **L** | `Admin` vs `Staff` service-level authorization |
| **M** | User management, password policy, self-lockout & last-admin guards |
| **N** | File logging, audit trail & password redaction |

---

## EF Core & Troubleshooting

### Common EF Core Commands

```bash
# Add a migration
DOTNET_ROLL_FORWARD=LatestMajor dotnet dotnet-ef migrations add <MigrationName> \
  --project src/HospitalManagementSystem.Core \
  --startup-project src/HospitalManagementSystem.Core

# Apply migrations
DOTNET_ROLL_FORWARD=LatestMajor dotnet dotnet-ef database update \
  --project src/HospitalManagementSystem.Core \
  --startup-project src/HospitalManagementSystem.Core
```

### Troubleshooting

| Problem | Fix |
|---------|-----|
| *"Cannot reach the database server"* | Run `docker compose up -d` and verify `docker ps` shows `hms-sqlserver` running on port `1433` |
| Docker *permission denied* | Run `sudo usermod -aG docker $USER` and re-login |
| Need a clean database reset | Drop `HospitalManagementDb` via `sqlcmd`, then re-run `dotnet-ef database update` (seed recreates on next start) |
| `dotnet-ef` complains about missing .NET 8 runtime | Prefix the command with `DOTNET_ROLL_FORWARD=LatestMajor` |
| WinForms GUI does not launch natively on Linux | Expected — WinForms requires Windows or Wine (`net8.0-windows`) |
| Wine login fails with *"Host not found"* | Ensure `ConnectionStrings:DefaultConnection` uses `127.0.0.1,1433` instead of `localhost,1433` |
