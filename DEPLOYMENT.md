# MediCare deployment notes

Production values are **not** committed. Configure the applications with environment variables.
ASP.NET Core reads `Section__Key` as `Section:Key`; array items use `Section__Items__0`, `Section__Items__1`, and so on.

## Required environment variables

| Application | Variable | Purpose | Example placeholder |
| --- | --- | --- | --- |
| API | `ConnectionStrings__DefaultConnection` | SQL Server connection | `Server=db;Database=MediCare;User Id=...;Password=...` |
| API | `Jwt__SigningKey` | JWT signing key, at least 32 bytes | `replace-with-a-long-random-secret` |
| API | `Web__BaseUrl` | Public website URL used in password-reset links | `https://app.example.com` |
| API | `Cors__AllowedOrigins__0` | Website origin allowed to call the API | `https://app.example.com` |
| API | `DataProtection__KeysPath` | Persistent directory for reset-token keys | `D:\MediCare\keys\api` |
| Web | `Api__BaseUrl` | API base URL including `/api/v1/` | `https://api.example.com/api/v1/` |
| Web | `Api__PublicUrl` | Public API origin used for the SignalR hub | `https://api.example.com` |
| Web | `DataProtection__KeysPath` | Persistent directory for cookie and anti-forgery keys | `D:\MediCare\keys\web` |

Add `Cors__AllowedOrigins__1`, `Cors__AllowedOrigins__2`, etc. for additional origins.

The committed `appsettings.json` files contain empty placeholders for these values.
Local Development secrets (connection string, JWT key and Admin password) live in
.NET user secrets; see the README setup commands. Other local development values
remain in `appsettings.Development.json`.

## Example (PowerShell)

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ConnectionStrings__DefaultConnection = "Server=db;Database=MediCare;User Id=...;Password=..."
$env:Jwt__SigningKey = "replace-with-a-long-random-secret"
$env:Web__BaseUrl = "https://app.example.com"
$env:Cors__AllowedOrigins__0 = "https://app.example.com"
```

Set the same variables for the web process:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:Api__BaseUrl = "https://api.example.com/api/v1/"
$env:Api__PublicUrl = "https://api.example.com"
```

## Reverse proxy and SignalR

The website connects directly to `Api__PublicUrl` + `/hubs/notifications`.
The proxy must forward WebSocket upgrade requests (or allow Server-Sent Events / long polling) to the API.
Keep the API and website on HTTPS in production.

## Data Protection and multi-instance deployments

The website stores the temporary server-side login session in memory and uses Data Protection keys for cookies.
For more than one web instance, persist Data Protection keys (a shared file share or a key store) and replace the in-memory session store with a distributed cache such as Redis.
