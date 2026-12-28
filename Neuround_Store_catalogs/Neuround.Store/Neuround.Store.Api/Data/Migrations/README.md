# EF Core migrations (SQL Server)

The previous migrations targeted PostgreSQL and were intentionally removed during the provider switch. Do not apply those migrations to SQL Server.

From the solution root, with the SQL Server connection string configured in User Secrets:

```powershell
dotnet ef migrations add InitialSqlServerCreate --project Neuround.Store.Api --startup-project Neuround.Store.Api --output-dir Data/Migrations
dotnet ef database update --project Neuround.Store.Api --startup-project Neuround.Store.Api
```

Use a new SQL Server database for the first migration. The existing PostgreSQL database is not modified.
