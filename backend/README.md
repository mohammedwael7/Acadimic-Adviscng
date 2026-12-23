# Academic Advising API

ASP.NET Core (.NET 10), EF Core 10 and SQL Server, in four layers. References point inward only, and tests check it.

| Project | Holds |
| --- | --- |
| `src/AcademicAdvising.Domain` | Entities and the rules that are always true. No packages. |
| `src/AcademicAdvising.Application` | Use cases, and the interfaces they need (`IUnitOfWork`, repositories). |
| `src/AcademicAdvising.Infrastructure` | `AppDbContext`, table configurations, seed data, migrations, repositories. |
| `src/AcademicAdvising.Api` | The HTTP host. |
| `src/AcademicAdvising.DataLoader` | A command that loads college data from CSV files. |

## Run it locally

You need the .NET 10 SDK and a SQL Server. With Docker:

```bash
docker run -d --name advising-sql -p 1433:1433 -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='<your password>' \
  mcr.microsoft.com/mssql/server:2022-latest
```

The connection string is never committed. Save it once in User Secrets, from this folder:

```bash
dotnet user-secrets set "ConnectionStrings:AcademicAdvising" \
  "Server=localhost,1433;Database=AcademicAdvising;User Id=sa;Password=<your password>;TrustServerCertificate=True" \
  --project src/AcademicAdvising.Api
```

With a local SQL Server and Windows sign-in, use
`Server=.;Database=AcademicAdvising;Trusted_Connection=True;TrustServerCertificate=True` instead.

The key that signs access tokens is a secret too, and the API does not start without it:

```bash
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/AcademicAdvising.Api
```

Without `openssl`, use any random text of at least 32 characters. Every environment needs its own key.

Create the database and start the API:

```bash
dotnet tool restore
dotnet ef database update -p src/AcademicAdvising.Infrastructure -s src/AcademicAdvising.Api -- --environment Development
dotnet run --project src/AcademicAdvising.Api
```

`/health/live` answers when the process runs. `/health/ready` answers `Healthy` only when the database is reachable
and has every migration. In Development, the OpenAPI document is at `/openapi/v1.json`.

## Load data

The loader reads the folders in [data](data/README.md) and uses the same connection string. Look first with `--check`,
then save:

```bash
dotnet run --project src/AcademicAdvising.DataLoader -- data/level1 data/demo --as admin@demo.example.edu --check
dotnet run --project src/AcademicAdvising.DataLoader -- data/level1 data/demo --as admin@demo.example.edu \
  --passwords temporary-passwords.csv
```

One error anywhere saves nothing, and every error names its file and line. Loading the same files again changes nothing.
Staff find their temporary password in the file you named: hand them out, then delete it. Loading results does not
publish them to students. Never load `data/demo` into a real database.

## Settings

| Setting | Meaning |
| --- | --- |
| `ConnectionStrings:AcademicAdvising` | Required. A secret: User Secrets or an environment variable. |
| `Jwt:SigningKey` | Required. A secret of at least 32 bytes. Changing it signs everybody out of their access token. |
| `Jwt:Issuer`, `Audience`, `AccessTokenMinutes` | Optional. An access token lasts 15 minutes. |
| `Login:MaxFailedAttempts`, `LockMinutes`, `SessionDays`, `MinPasswordLength` | 5 attempts, 15 minutes, 7 days, 8 characters. All temporary, because the documents give no number (OQ-13). |
| `Cors:AllowedOrigins` | The addresses of the frontend, without a slash at the end. Development allows `http://localhost:5173`. Set it on every deployment, or browsers are refused. |
| `RateLimiting:Login:PermitLimit`, `WindowSeconds` | Login attempts per address. The documents give no number, so 10 per 60 seconds is temporary (OQ-13). |
| `Email:Host`, `Port`, `Security`, `UserName`, `Password`, `FromAddress`, `FromName`, `TimeoutSeconds` | The mail server. Without a host nothing is sent and every email is recorded as skipped. `Password` is a secret. |
| `Email:MaxAttempts`, `FirstRetryMinutes` | 5 attempts, the first retry after 5 minutes, then twice as long each time. Temporary (OQ-13). |
| `Jobs:Enabled`, `RiskDetectionAt`, `RiskDetectionPollMinutes`, `EmailPollMinutes` | Background jobs. The risk check is due once a day at 00:00 UTC. `Enabled: false` stops all jobs of this process. |

Academic numbers never go here. They are rows in `AcademicRules`.

## Add a use case

1. In Application, write a command or query, its handler (`ICommandHandler` or `IQueryHandler`) and, if it takes input,
   an `AbstractValidator`. They are registered by themselves, and the validator runs before the handler.
2. Return `Result<T>`: a value, or an `Error` such as `Error.NotFound()` or `Error.RuleViolation(...)`. Validators check
   the shape of the input. Academic rules belong to the Domain or the Rules Engine.
3. In Api, derive the controller from `ApiControllerBase`, add `[ApiVersion(1)]` and
   `[Route("api/v{version:apiVersion}/...")]`, and return `Respond(result)`.

4. Every endpoint needs a signed-in user by itself. For staff only, add `[Authorize(AuthPolicies.Staff)]`. A public one
   needs `[AllowAnonymous]` and a line in the list of `AuthGateTests`.
5. A role never proves that somebody may see a student. Every use case about one student first calls
   `IStudentScope.ResolveAsync`, which also understands `me`. Outside the scope the answer is 404.

## Sign in

| Endpoint under `/api/v1/auth` | For |
| --- | --- |
| `POST student/login`, `POST staff/login` | Everyone. Answers an access token, a refresh token and the user. |
| `POST student/code` | Everyone. Shows a student code to whoever knows the national id. |
| `POST refresh` | A new pair. Each refresh token works once: a second use ends the session, so two browser tabs must share one renewal. |
| `POST logout`, `GET me` | Signed-in users. |
| `POST change-password` | Staff. It answers a new session and ends all others. |

A user with a temporary password gets `mustChangePassword: true`, and 403 `PASSWORD_CHANGE_REQUIRED` everywhere until it
is changed. An access token keeps working for up to 15 minutes after the account is deactivated.

Every error is a ProblemDetails with `type`, `title`, `status`, `traceId`, `code` and, when there is a list, `errors`:
`field` and `message` for 400, `ruleCode`, `severity` and `message` for 422.

Logs hide the values of properties such as `Password`, `Token`, `NationalId` and `StudentCode`, and any number of 14 digits.
Every line of a request carries the id that the response returns in `X-Correlation-Id`.

## Risks and notifications

| Endpoint under `/api/v1` | For |
| --- | --- |
| `GET risks?studentId=&isOpen=`, `GET warnings?studentId=` | The student (`me`) and the current advisor. |
| `GET notifications`, `POST notifications/{id}/mark-read`, `POST notifications/mark-all-read` | The user's own. |
| `GET notifications/preferences`, `PUT notifications/preferences` | The user's own. Turning email off does not touch the notifications in the application. |

- The risk check reads published results only (BR-PUB-02), so a risk never reveals a hidden grade. Data that was only
  loaded gives no risk until its results are published.
- `DetectRisks` checks every active student. Running it twice adds nothing. It commits by itself, so call it after the
  publication or the closing of the semester is saved. 409 `RISK_RUN_IN_PROGRESS` means another check is running.
- To notify somebody, call `INotifier.NotifyAsync` before your own save. It adds the rows to the same unit of work, and
  the same `DedupKey` never reaches a user twice. Never put the student code in the text: it is also the password.
- An email goes only to an address with `Users.EmailVerifiedAt`. The loader sets it, because the college itself gives
  the addresses.
- `LOW_MIDTERM` and `HIGH_ABSENCE` are Phase 2. The check neither creates nor resolves them.

## Tests

The Infrastructure and Api tests need a real SQL Server. They start one in Docker, or use the server named in
`TEST_SQL_CONNECTION` (without a database: each run creates its own and deletes it).

```bash
dotnet test --project tests/AcademicAdvising.Domain.UnitTests                                    # one layer
dotnet test --project tests/AcademicAdvising.Domain.UnitTests --filter-trait "Task=T03.08"       # one task
dotnet test --project tests/AcademicAdvising.Infrastructure.Tests --filter-trait "Gate=T03"      # phase gate
dotnet test --project tests/AcademicAdvising.Api.IntegrationTests --filter-trait "Gate=T05"      # phase gate
dotnet test                                                                                      # everything
```

## Change the schema

1. Change the data dictionary first. It is the authority for tables and columns.
2. Change the entity and its configuration, and `phase1-schema.tsv` in the Infrastructure tests.
3. Add a migration. Never edit one that has been merged.

```bash
dotnet ef migrations add <Name> -p src/AcademicAdvising.Infrastructure -s src/AcademicAdvising.Api \
  -o Persistence/Migrations -- --environment Development
```
