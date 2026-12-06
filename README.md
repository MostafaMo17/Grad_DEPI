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

## Development database and demo data

When **all** of the following are true, the API prepares the local database by itself:

1. `ASPNETCORE_ENVIRONMENT` is `Development`,
2. the connection string points to a local SQL Server (for example `.` or `localhost`),
3. `Seed:ApplyMigrations` is `true`.

In that case, on startup the API:

- applies all pending EF Core migrations,
- creates the `Patient`, `Doctor` and `Admin` roles,
- creates/repairs the demo accounts,
- sets `EmailConfirmed = true` and the correct role on demo accounts,
- fills six months of appointment history and two weeks of upcoming visits,
- adds weekly schedules, doctor vacations, medical records and prescriptions.

The seeder is idempotent: restarting the API does not create duplicates.

Nothing is migrated or seeded automatically outside a local Development database.

### Demo accounts

Every demo account uses an `@medicare.test` address:

| Role | Accounts |
| --- | --- |
| Admin | `admin@medicare.test` |
| Doctors | `demo.doctor1@medicare.test` ... `demo.doctor8@medicare.test` |
| Pending doctor | `demo.doctor.pending@medicare.test` |
| Patients | `demo.patient1@medicare.test` ... `demo.patient12@medicare.test` |

These are fake, local-only accounts. The demo password is configured separately
with `Seed:Demo:Password`; the seeder has a local-only fallback.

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
dotnet user-secrets set "Seed:Demo:Password" "<a-local-demo-password>"
```

To test password-reset emails, also set `Smtp:Host`, `Smtp:Port`, `Smtp:Username`,
`Smtp:Password` and `Smtp:SenderEmail`. The README intentionally does not repeat
the values. Never use Development secrets or demo passwords in Production.

### Starting from a clean database

If an old local database has data you no longer want, drop `MediCare_Dev` in SQL
Server and start the API again. The migrations and demo data will be recreated.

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
