# Banaag Clinic Management (ASP.NET Core MVC)

This project is the web application for the Banaag clinic capstone. It is a new MVC implementation, not a copy of the WinForms project files.

## Run locally

1. Open `Banaag.slnx` or `Banaag.csproj` in Visual Studio and restore NuGet packages.
2. Run the `Banaag` web project.
3. On the first run, open the **one-time administrator setup** page shown by the app. Create a strong password (at least 12 characters with uppercase, lowercase, a number, and a symbol).
4. After the first account is created, setup closes and subsequent visits require staff sign-in. Failed sign-in attempts are rate-limited with temporary lockout.

The production default database is SQLite at `App_Data/banaag.db`; Development uses the separate `App_Data/banaag.development.db`. The directory and initial schema are created at startup. The connection string can be overridden with `ConnectionStrings__ClinicDatabase`. Startup also applies versioned, additive SQLite schema upgrades to preserve existing records while adding supported model changes. Back up the database before upgrading it, and use reviewed EF migrations for future production schema changes. In Development, an administrator can be seeded using the `DevelopmentTestAccount` settings stored in .NET user-secrets; this is disabled unless explicitly enabled and refuses to seed any database other than the isolated development database. Do not commit databases, secrets, or real patient information.

## Implemented modules

- Staff sign-in and first-run administrator provisioning (ASP.NET Core Identity password hashing, antiforgery, authentication-required fallback, secure production cookies).
- Dashboard with counts and recent activity.
- Student EHR create, search, update, archive, and detail views, including contact, health, smoking/alcohol, women's-health, medical/family, hospitalization, and operation history.
- Outpatient visit create, search/date filtering, update, and archive. A visit links only through an explicitly selected active student record; no numeric primary-key or fuzzy-name matching is used. Unlinked patients are supported.
- Emergency plans, one per student, searchable by exact student number. A barcode/RFID reader that operates as a keyboard wedge can type a student number into the search field; there is no direct hardware integration.
- Inventory items, categories, suppliers, threshold/status display, and stock adjustments. Stock is a signed movement ledger; current quantity is calculated from its entries, not duplicated on the item row. Negative on-hand totals are rejected.
- Calendar tasks with status, date/time range, and a stored reminder time.
- Admin audit trail for account and domain record create/update/delete operations. It records actor, action, entity, record ID, and time, not the contents of health records.

## Deliberate boundaries before production

- This app starts with a new SQLite schema. It does **not** import or alter the WinForms SQL Server database. Legacy data needs a separately reviewed, backed-up migration; do not point this app at the old database.
- Reminder timestamps are stored; email/SMS/push delivery has not been configured.
- RFID/QR devices are not accessed directly by the browser. Keyboard-wedge scanners can submit the same exact student-number lookup as typing.
- The student self-service intake shown in the legacy flowchart is not exposed anonymously: health records remain behind staff authentication.
- The application provides a starting point for the capstone, not a compliance-certified health-record system. Before deployment, configure HTTPS, secure and restrict the host and database, encrypted backups, retention/access policies, monitoring, and a reviewed migration process.

See [`docs/erd.mmd`](docs/erd.mmd) for the schema represented by the current EF Core model.
