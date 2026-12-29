# CEI — Backend API

An ASP.NET Core REST API for the CEI voting portal. Provides user registration with email confirmation, cookie-based authentication, and voting with one-vote-per-user enforcement.

## Technologies

- **.NET 10** — Runtime and SDK
- **ASP.NET Core** — Minimal API framework
- **Entity Framework Core 10** — ORM and migrations
- **ASP.NET Identity** — User management and authentication
- **SQL Server 2025** — Relational database
- **MailKit** — SMTP email delivery
- **Scalar** — Interactive API documentation UI
- **OpenAPI** — API specification
- **.NET Aspire** — Service defaults (OpenTelemetry, resilience, service discovery)
- **Docker** — Containerized deployment

## API Endpoints

### Authentication (`/api/auth`)

Registration, login, email confirmation, and password recovery are public. Logout and profile endpoints require authorization.

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/auth/register` | Register a new user (requires `Email`, `Password`, `FirstName`, `LastName`, `IdentityNumber`, `PhoneNumber` (10 digits), `Address` (`Street`, `Suburb`, `City`, `Province` as `EC`/`FS`/`GP`/`KZN`/`LP`/`MP`/`NW`/`NC`/`WC`, `PostalCode` of 4 digits); optional `UserName`, which becomes the email when missing or blank) |
| POST | `/api/auth/login` | Authenticate (requires `UserName`, `Password`; email must be confirmed) |
| POST | `/api/auth/logout` | Sign out (requires auth) |
| GET | `/api/auth/confirm-email` | Confirm email via `?email={email}&token={token}`. Returns `409` with code `IdentityNumberTaken` if a confirmed account already has the ID number (see below) |
| POST | `/api/auth/resend-confirmation` | Resend the confirmation email |
| POST | `/api/auth/forgot-password` | Send a password reset link |
| POST | `/api/auth/reset-password` | Reset password via `?email={email}&token={token}` with `NewPassword` in the body. Failures include Identity error `codes` (for example `InvalidToken`) |
| GET | `/api/auth/me` | Get the authenticated user's profile, including `PhoneNumber` and `Address` (`null` for accounts created before an address was required) |
| PUT | `/api/auth/me` | Update the authenticated user's `FirstName`, `LastName`, `PhoneNumber` and `Address`, with the same rules as registration. The ID number and email can't be changed. Returns the updated profile |
| POST | `/api/auth/change-password` | Change the password with `CurrentPassword` and `NewPassword`. A wrong current password returns `400` with code `PasswordMismatch` and counts towards the sign-in lockout; a weak new password returns Identity's `Password…` codes. Renews the session cookie |

Invalid input is answered with `400`. The rules are validation attributes on the request DTOs in `Models/DTOs`, and the errors are listed per field under `errors` (for example `FirstName` or `Address.Street`). Username and password mistakes that only Identity can detect (a taken username, a weak password) come back from `register` as a list of Identity errors with a `code` and `description`. Passwords need at least 8 characters, with an uppercase letter, a lowercase letter, a number and a special character.

These endpoints never reveal whether an email is registered:

- `register` answers `200` with "Check your email to finish registering" for a new and an already-registered email. A new email gets the confirmation link; for a registered one, nothing is created and the owner gets a "You already have an account" email with links to sign in or reset their password. Mistakes in the other fields (names, ID number, address, username, password) are still reported in both cases. The username may be the email being registered (it is by default), but not any other email address, since a "username taken" error would reveal that address.
- `resend-confirmation` and `forgot-password` answer `200` with the same message whether or not the email is registered, and send an email only when it is.
- `confirm-email` and `reset-password` answer an unknown email exactly like a bad or expired token (`400`; `reset-password` includes the `InvalidToken` code).

Each ID number can have only one confirmed account, so one vote per person. Registration doesn't check the ID number, so its answer and its email never reveal whether one is taken. The check happens when the confirmation link is used, which only the owner of the inbox can do: if a confirmed account already has the ID number, `confirm-email` answers `409` with the code `IdentityNumberTaken` and deletes the new account. Several unconfirmed accounts may share an ID number until one of them is confirmed, so registering someone else's ID number first doesn't block them. A unique index on confirmed accounts enforces this, including when two accounts are confirmed at the same moment.

### Voting (`/api/voting`)

All endpoints require the user to be authenticated.

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/voting/parties` | List all available parties |
| POST | `/api/voting/vote` | Cast a vote, with the party in the JSON body: `{ "partyId": 5 }` (one per user; returns `409` if already voted, `403` with `codes` `ElectionNotStarted` or `ElectionEnded` outside the [voting period](../README.md#voting-period)) |
| GET | `/api/voting/results` | Get vote counts grouped by party |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server (local, Docker, or remote)
- Optionally, Visual Studio 2022+, VS Code or Rider

## Getting Started

### 1. Configure the database connection

Update `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=cei;User Id=sa;Password=YOUR_PASSWORD;Encrypt=True;TrustServerCertificate=True"
  }
}
```

With Docker Compose, `compose.yaml` builds the connection string for you from the `MSSQL_SA_PASSWORD` environment variable (the backend logs in as `sa`).

### 2. Apply EF Core migrations

```bash
dotnet ef database update --project backend/backend.csproj
```

### 3. Run the API

```bash
dotnet run --project backend/backend.csproj --launch-profile http
```

The API starts at `http://localhost:5102`.

### Running with Docker Compose

From the repository root:

```bash
docker compose up --build -d
```

| Service | URL |
|---|---|
| Backend API | http://localhost:5102 |
| Scalar API docs | http://localhost:5102/scalar/ |
| OpenAPI spec | http://localhost:5102/openapi/v1.json |
| Mailpit inbox | http://localhost:8025 |

The Docker image does not apply migrations automatically. See the [root README](../README.md) for the migration command against the Compose stack.

## Project Structure

```
backend/
├── Endpoints/
│   ├── IdentityEndpoints.cs   # Auth routes (register, login, logout, etc.)
│   └── VotingEndpoints.cs     # Voting routes (parties, vote, results)
├── Models/
│   ├── DTOs/                  # Request/response data transfer objects
│   ├── Enums/                 # Parties, Provinces, Role enums
│   ├── Party.cs               # Party entity
│   ├── Vote.cs                # Vote entity
│   └── Address.cs             # Address value object
├── Data/
│   ├── ApplicationDbContext.cs # EF Core DbContext
│   ├── ApplicationUser.cs     # Extended Identity user
│   └── DatabaseSeeder.cs      # Seed data
├── Properties/
│   └── launchSettings.json    # Launch profiles
├── Program.cs                 # Application startup and middleware
├── Dockerfile                 # Multi-stage container build
└── backend.csproj             # Project file and NuGet references
```

## Testing

The test project lives at `tests/backend.Tests/` and uses xUnit with `WebApplicationFactory` for integration tests and an in-memory database:

```bash
dotnet test tests/backend.Tests/backend.Tests.csproj
```

No external services (database, SMTP) are required to run tests.

## API Documentation

With the API running, visit:

- **Scalar UI** — http://localhost:5102/scalar/ — interactive API explorer
- **OpenAPI spec** — http://localhost:5102/openapi/v1.json

## Authentication

The API uses ASP.NET Identity with cookie-based sessions:

- Users register with an email, password, name, and identity number
- A confirmation email is sent; the account cannot log in until confirmed
- Login returns an authentication cookie used for subsequent requests
- Each user can vote exactly once — the API enforces this at the database level
- Votes can't be traced to a voter: a vote row has no user id, its time is rounded down to the hour, its key is a random GUID (so rows don't keep the order votes were cast in), and the chosen party is sent in the request body rather than the URL, which proxies and access logs record

## Email links

The confirmation and password reset emails contain a link to a page on the website (`/confirm-email` and `/reset-password`), built from the `Frontend:BaseUrl` setting. It must be the public address of the website, for example `http://localhost:3000` locally or `https://vote.example.org` when deployed. The API refuses to start without a valid value.

- `dotnet run` and the tests read it from `appsettings.Development.json`. The `http` and `https` launch profiles set `ASPNETCORE_ENVIRONMENT=Development`; without it the API runs as `Production` and this file is not loaded.
- Docker Compose and Aspire set it through the `Frontend__BaseUrl` environment variable.
- Elsewhere (for example Azure), set `Frontend__BaseUrl` yourself.

The links expire after 15 minutes.

If an email can't be sent, the failure is logged (without the address) and the endpoint answers as usual, so an outage neither fails a registration nor reveals which emails are registered. Failed emails are not retried; people can ask for a new one.

## CORS

When the frontend and API run on different origins, configure `Cors__AllowedOrigins__0` to allow the frontend origin with credentials. For local development this is `http://localhost:3000`. The Docker Compose and Aspire configurations set this automatically.
