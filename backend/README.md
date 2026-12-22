# Academic Advising API

ASP.NET Core (.NET 10), EF Core 10 and SQL Server, in four layers. References point inward only, and tests check it.

| Project | Holds |
| --- | --- |
| `src/AcademicAdvising.Domain` | Entities and the rules that are always true. No packages. |
| `src/AcademicAdvising.Application` | Use cases, and the interfaces they need (`IUnitOfWork`, repositories). |
| `src/AcademicAdvising.Infrastructure` | `AppDbContext`, table configurations, seed data, migrations, repositories. |
| `src/AcademicAdvising.Api` | The HTTP host. |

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

Create the database and start the API:

```bash
dotnet tool restore
dotnet ef database update -p src/AcademicAdvising.Infrastructure -s src/AcademicAdvising.Api -- --environment Development
dotnet run --project src/AcademicAdvising.Api
```

## Tests

The Infrastructure tests need a real SQL Server. They start one in Docker, or use the server named in
`TEST_SQL_CONNECTION` (without a database: each run creates its own and deletes it).

```bash
dotnet test --project tests/AcademicAdvising.Domain.UnitTests                                    # one layer
dotnet test --project tests/AcademicAdvising.Domain.UnitTests --filter-trait "Task=T03.08"       # one task
dotnet test --project tests/AcademicAdvising.Infrastructure.Tests --filter-trait "Gate=T03"      # phase gate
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
