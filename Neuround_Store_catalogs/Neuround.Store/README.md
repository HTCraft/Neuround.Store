# Neuround.Store

Solution projects:

- `Neuround.Store.Api` — ASP.NET Core Web API and persistence layer.
- `Neuround.Store.Web` — administrative web application.
- `Neuround.Store.Tests` — automated tests.

## Database

The API uses Microsoft SQL Server through EF Core's SQL Server provider. Configure the `NeuroundStoreDatabase` connection string using .NET User Secrets or environment configuration. Do not commit credentials.

Example User Secrets command (run from `Neuround.Store.Api`):

```powershell
dotnet user-secrets set "ConnectionStrings:NeuroundStoreDatabase" "Server=localhost;Database=NeuroundStore;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
```

The test projects expect a separate SQL Server database named `NeuroundStoreTests` configured as `ConnectionStrings:NeuroundStoreTests`.

The PostgreSQL migrations were removed because they are provider-specific. Follow `Neuround.Store.Api/Data/Migrations/README.md` to generate and apply the initial SQL Server migration.

## SQL Server connection strings

Configure these two connection strings separately (the test database must not be the application database):

```powershell
dotnet user-secrets set "ConnectionStrings:NeuroundStoreDatabase" "Server=localhost;Database=NeuroundStore;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True" --project Neuround.Store.Api/Neuround.Store.Api.csproj
dotnet user-secrets set "ConnectionStrings:NeuroundStoreTests" "Server=localhost;Database=NeuroundStoreTests;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True" --project Neuround.Store.Api/Neuround.Store.Api.csproj
```

Generate and apply the SQL Server migrations before running database-backed tests. See `Neuround.Store.Api/Data/Migrations/README.md`.

## Build and test

```powershell
dotnet restore Neuround.Store.slnx
dotnet build Neuround.Store.slnx
dotnet test Neuround.Store.Tests/Neuround.Store.Tests.csproj --tl:off
dotnet run --project Neuround.Store.Api/Neuround.Store.Api.csproj
dotnet run --project ./src/MyApp/MyApp.csproj
```

## Close process

Get-Process Neuround.Store.Api -ErrorAction SilentlyContinue | Stop-Process -Force

dotnet test Neuround.Store.Tests/Neuround.Store.Tests.csproj \*> test.log
Select-String -Path test.log -Pattern "$([char]27)" | Select-Object -First 10 | ForEach-Object { "$($_.LineNumber): " + $_.Line.Replace("$([char]27)", "<ESC>") }
