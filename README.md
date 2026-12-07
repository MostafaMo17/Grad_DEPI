# MediCare

MediCare is an ASP.NET Core clinic management solution split into two applications:

| Project | Purpose |
| --- | --- |
| `src/MediCare.API` | REST API, JWT authentication, business rules, database access |
| `src/MediCare.Web` | ASP.NET Core MVC website that calls the API |
| `src/MediCare.Services` | Entities, DTOs, interfaces and business services |
| `src/MediCare.Data` | EF Core `AppDbContext`, repositories, migrations and seeders |

## Requirements

- .NET SDK 10
- SQL Server or SQL Server Express (the default local connection uses `.\SQLEXPRESS`)
- Two terminals: one for `MediCare.API`, one for `MediCare.Web`

## Run it

From the repository root:

```bash
# Terminal 1 - API
dotnet run --project src/MediCare.API

# Terminal 2 - Web
dotnet run --project src/MediCare.Web
```

Open the website at `https://localhost:7200`.

The API runs at `https://localhost:7100` and exposes Swagger at
`https://localhost:7100/swagger` in Development.

## Database seeding

`IdentitySeeder` and `SpecializationSeeder` run on **every API startup**, in **every environment**:

- `IdentitySeeder` ensures the `Admin`, `Doctor` and `Patient` roles exist, and creates the first
  admin when `Seed:Admin:Email`, `Seed:Admin:FullName` and `Seed:Admin:Password` are configured.
  It does not reset the password of an existing admin. There is no switch that disables it.
- `SpecializationSeeder` adds any missing default specializations by name. It never deletes,
  renames or changes the IDs of existing rows. Set `Seed:Specializations:Enabled` to `false`
  (or `Seed__Specializations__Enabled=false` in a deployed environment) to skip it; the default
  is `true`.

Both seeders run in every environment, so a Production deployment also ensures the roles and
default specializations exist. To turn specialization seeding off without changing the default
code behaviour, set the configuration key explicitly:

```bash
dotnet user-secrets set "Seed:Specializations:Enabled" "false"
```

Automatic migrations are limited to a local Development database. Migrations run only when **all**
of the following are true:

1. `ASPNETCORE_ENVIRONMENT` is `Development`,
2. the connection string points to a local SQL Server (for example `.` or `localhost`),
3. `Seed:ApplyMigrations` is `true`.

Optional demo data is also limited to a local Development database. It is disabled by default and
runs only when **all** of the following are true:

1. `ASPNETCORE_ENVIRONMENT` is `Development`,
2. the connection string points to a local SQL Server,
3. `Seed:Demo:Enabled` is `true`,
4. `Seed:Demo:Password` is set to a non-empty value.

When demo seeding runs, it creates/repairs the demo accounts, sets `EmailConfirmed = true` and the
correct role on those accounts, fills six months of appointment history and two weeks of upcoming
visits, and adds weekly schedules, doctor vacations, medical records and prescriptions. Demo seeding
is idempotent: restarting the API does not create duplicates.

`IdentitySeeder` and `SpecializationSeeder` still run outside Development. Migrations and
`DemoDataSeeder` never run outside a local Development database.

### Demo accounts

Every demo account uses an `@medicare.test` address:

| Role | Accounts |
| --- | --- |
| Admin | `admin@medicare.test` |
| Doctors | `demo.doctor1@medicare.test` ... `demo.doctor8@medicare.test` |
| Pending doctor | `demo.doctor.pending@medicare.test` |
| Patients | `demo.patient1@medicare.test` ... `demo.patient12@medicare.test` |

These are fake, local-only accounts. The demo password is configured separately
with `Seed:Demo:Password`. If it is missing, demo seeding is skipped and a warning
is logged; there is no hardcoded fallback password. Demo accounts keep the password
they were first seeded with: reseeding does not reset it, so drop the database (or
reset the passwords) if you change this value.

### Development secrets (required)

The API does **not** store the connection string, JWT signing key or Admin seed
password in tracked files. On a fresh clone, set them once with .NET user secrets:

```bash
cd src/MediCare.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\\SQLEXPRESS;Database=MediCare_Dev;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:SigningKey" "<at-least-32-random-bytes>"
dotnet user-secrets set "Seed:Admin:Password" "<a-local-admin-password>"
```

Optional local overrides:

```bash
dotnet user-secrets set "Seed:Admin:Email" "admin@medicare.test"
dotnet user-secrets set "Seed:Admin:FullName" "MediCare Admin"
```

Demo data is disabled by default. Enable it only for a local Development database:

```bash
dotnet user-secrets set "Seed:Demo:Enabled" "true"
dotnet user-secrets set "Seed:Demo:Password" "<choose-a-demo-password>"
```

### Password-reset email (SMTP, optional)

Forgot-password still returns `202 Accepted` whether SMTP is configured or not, so
the endpoint never reveals whether an email is registered. When SMTP is missing the
API logs **one clear warning at startup** and skips sending the message.

To send real reset emails locally, set these user secrets. Use an app password for
Gmail, not your normal account password (port `587` uses STARTTLS):

```bash
cd src/MediCare.API
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com"
dotnet user-secrets set "Smtp:Port" "587"
dotnet user-secrets set "Smtp:Username" "<your-smtp-login>"
dotnet user-secrets set "Smtp:Password" "<your-smtp-app-password>"
dotnet user-secrets set "Smtp:SenderEmail" "<the-from-address>"
dotnet user-secrets set "Web:BaseUrl" "https://localhost:<web-port>"
```

`Web:BaseUrl` is the public website origin used to build the reset link. The README
intentionally does not repeat real values. Never use Development secrets or demo
passwords in Production.

### Starting from a clean database

If an old local database has data you no longer want, drop `MediCare_Dev` in SQL
Server and start the API again. Migrations will be reapplied, and demo data will
be recreated only when `Seed:Demo:Enabled` is `true` and `Seed:Demo:Password` is set.

## Login troubleshooting

In Development the API console prints the real reason a login failed:

- user not found
- wrong password
- email not confirmed
- account locked out
- account inactive

The website still shows only a generic `Invalid email or password.` message.
In Production, no detailed login failure reason is logged.

## Build

```bash
dotnet build MediCare.sln
```
