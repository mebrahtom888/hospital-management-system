# HMS — System Diagrams

Simple visual documentation for the Hospital Management System:

1. [Use-Case Diagram](#1-use-case-diagram) — who can do what
2. [System Flowchart](#2-system-flowchart) — how the app runs from startup to logout

Full-resolution PNG exports are stored in `docs/diagrams/`.

---

## 1. Use-Case Diagram

![HMS Use-Case Diagram](diagrams/use-case-diagram.png)

### Roles and permissions

| Use case | Admin | Staff |
| :--- | :---: | :---: |
| Login / Logout | ✓ | ✓ |
| View Dashboard | ✓ | ✓ |
| Change Own Password | ✓ | ✓ |
| Register / Edit Patient | ✓ | ✓ |
| Manage Appointments | ✓ | ✓ |
| Manage Admissions | ✓ | ✓ |
| Billing & Payments | ✓ | ✓ |
| View Reports & Export CSV | ✓ | ✓ |
| View Doctors / Departments | ✓ (full) | ✓ (read-only) |
| Delete Patient | ✓ | ✗ |
| Manage Doctors & Departments | ✓ | ✗ |
| Void Payment | ✓ | ✗ |
| Manage Users | ✓ | ✗ |

**Color legend** (also shown at the bottom of the PNG):

- **Blue** — available to both Admin and Staff
- **Red** — Admin only
- **Green** — Staff only (read-only)
- Admin can perform every use case available to Staff, plus all Admin-only use cases.

### Mermaid source (editable)

```mermaid
flowchart LR
    Admin(["Admin"])
    Staff(["Staff"])

    subgraph HMS["Hospital Management System"]
        direction TB
        UC1(["Login / Logout"])
        UC2(["View Dashboard"])
        UC3(["Change Own Password"])
        UC4(["Register / Edit Patient"])
        UC5(["Manage Appointments"])
        UC6(["Manage Admissions"])
        UC7(["Billing & Payments"])
        UC8(["View Reports & Export CSV"])
        UC9(["Delete Patient"])
        UC10(["Manage Doctors & Departments"])
        UC11(["Void Payment"])
        UC12(["Manage Users"])
        UC13(["View Doctors / Departments (read-only)"])
    end

    Admin --- UC1 & UC2 & UC3 & UC4 & UC5 & UC6 & UC7 & UC8 & UC9 & UC10 & UC11 & UC12
    Staff --- UC1 & UC2 & UC3 & UC4 & UC5 & UC6 & UC7 & UC8 & UC13

    classDef actor fill:#17202a,stroke:#17202a,color:#ffffff;
    classDef adminOnly fill:#fdecea,stroke:#c0392b,color:#7b241c;
    classDef common fill:#eaf2fb,stroke:#1f618d,color:#154360;
    classDef staffOnly fill:#e8f8f5,stroke:#117864,color:#0e6655;
    class Admin,Staff actor;
    class UC9,UC10,UC11,UC12 adminOnly;
    class UC1,UC2,UC3,UC4,UC5,UC6,UC7,UC8 common;
    class UC13 staffOnly;
```

---

## 2. System Flowchart

![HMS System Flowchart](diagrams/system-flowchart.png)

### Flow summary

1. **Startup** — launch `HospitalManagementSystem.exe`; if SQL Server is unreachable,
   show the connection error dialog and exit.
2. **Database preparation** — apply pending migrations and seed sample data on the first run.
3. **Authentication** — `LoginForm` checks the username/password and active flag; failed
   attempts are logged and the user returns to the login screen.
4. **Dashboard shell** — `DashboardForm` shows the sidebar according to the role.
5. **Module action** — the user opens a module (Patients, Appointments, Admissions,
   Billing, Reports, etc.). Actions not permitted for the current role are hidden/denied
   in the UI and blocked in the services.
6. **Business-rule validation** — each service validates the module's rules (30-minute
   appointment buffer, one active admission/room occupancy, derived bill status/payment
   cap, user/password rules, etc.). Validation errors return a friendly message without
   changing the database.
7. **Save** — valid changes are written to SQL Server and recorded in the audit log;
   the view/dashboard refreshes.
8. **Session end** — logout clears the session and returns to the login screen;
   closing the window exits the application.

### Mermaid source (editable)

```mermaid
flowchart TD
    S([Start]) --> A[Launch HospitalManagementSystem.exe]
    A --> B{SQL Server reachable?}
    B -- No --> B1[Show Database Connection Error] --> X([Exit])
    B -- Yes --> C[Apply migrations; seed data on first run]
    C --> D[/Login screen/]
    D --> E{Valid credentials and active account?}
    E -- No --> E1[Show error; log failed attempt] --> D
    E -- Yes --> F[Dashboard shell - sidebar by role]
    F --> G[Choose a module]
    G --> H{Allowed for current role?}
    H -- No --> H1[Hide control / deny action] --> G
    H -- Yes --> I[Perform action: view / add / edit / discharge / cancel / pay / report]
    I --> J{Business rules valid?}
    J -- No --> J1[Show validation message] --> I
    J -- Yes --> K[Save to SQL Server + write audit log]
    K --> L[Refresh view / dashboard]
    L --> M{Logout?}
    M -- No --> G
    M -- Yes --> N[Clear session] --> D
    D -.->|Cancel / close| X

    classDef startEnd fill:#17202a,stroke:#17202a,color:#ffffff;
    classDef decision fill:#fef9e7,stroke:#b7950b,color:#7d6608;
    classDef error fill:#fdecea,stroke:#c0392b,color:#7b241c;
    classDef process fill:#eaf2fb,stroke:#1f618d,color:#154360;
    class S startEnd;
    class B,E,H,J,M decision;
    class B1,E1,H1,J1 error;
    class A,C,D,F,G,I,K,L,N process;
```
