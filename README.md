# 👥 Employee Management API

![.NET](https://img.shields.io/badge/.NET-9-512BD4?style=flat-square) ![SQL Server](https://img.shields.io/badge/SQL_Server-EF_Core-CC2927?style=flat-square) ![JWT](https://img.shields.io/badge/Auth-JWT-111827?style=flat-square)

An ASP.NET Core REST API for managing employee records, with token-based login and automated tests. It powers the [Employee Management Dashboard](https://github.com/IRH19/employee-management-dashboard).

## Architecture

```mermaid
flowchart LR
    UI[React dashboard] -->|JWT| MW[Exception middleware]
    MW --> AU[Authentication]
    AU --> C[Controllers]
    C --> R[Repository]
    R --> EF[EF Core]
    EF --> DB[(SQL Server)]
```

- **Repository pattern:** controllers never touch the database directly
- **Protected by default:** every employee endpoint needs a signed token that expires after an hour
- **No secrets in the code:** passwords and keys come from user secrets or environment variables
- **Safe errors:** middleware logs the details and returns a generic message

## Endpoints

| Method | Route | Purpose |
|:--|:--|:--|
| `POST` | `/api/auth/login` | Sign in and get a token |
| `GET` | `/api/employees` | List employees |
| `GET` | `/api/employees/{id}` | Get one employee |
| `POST` | `/api/employees` | Add an employee |
| `PUT` | `/api/employees/{id}` | Update an employee |
| `DELETE` | `/api/employees/{id}` | Remove an employee |

## Run it

You need the .NET 9 SDK, SQL Server LocalDB and the EF Core tools (`dotnet tool install --global dotnet-ef`).

```bash
dotnet user-secrets set "AdminUser:Username" "<choose a username>"
dotnet user-secrets set "AdminUser:Password" "<choose a password>"
dotnet ef database update
dotnet run --launch-profile http
```

Then open `http://localhost:5108/swagger` to try the API. Outside development, also set `Jwt:Key` to a random value of at least 32 characters.

## Test it

```bash
dotnet test tests/Api.Tests
```

The tests cover login, rejected and forged tokens, and the full create, read, update and delete cycle.

---

<sub>Started during my software engineering internship in January 2026.</sub>
