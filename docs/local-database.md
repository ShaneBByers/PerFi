# Local Database Setup (macOS)

This project uses SQL Server in Docker for local development.

## Prerequisites

1. Install Docker Desktop (or OrbStack).
2. Verify Docker is running.

## Configuration Check

Your SQL Server container password and API connection string password must match.

Check the values in `docker-compose.yml` and `PerFi.API/appsettings.Development.json`
before running the API. Keep any custom password in local, untracked configuration.

## Start SQL Server

From the repo root:

```bash
docker compose up -d
```

Check status:

```bash
docker compose ps
```

View logs:

```bash
docker compose logs -f sqlserver
```

## Copy Azure SQL Data Locally

To create a separate local database containing a consistent copy of Azure SQL:

1. Install the [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli)
   and [SqlPackage](https://learn.microsoft.com/sql/tools/sqlpackage/sqlpackage-download),
   start Docker, and run `az login`. Select the correct subscription with
   `az account set --subscription <subscription>`.
2. Ensure your Azure identity can create and delete SQL database copies and
   export schema and data. Your machine must be able to connect to the Azure SQL
   server; its firewall and authentication settings apply.
3. Run:

   ```bash
   ./scripts/refresh-local-db.sh <resource-group> <sql-server-name> <database-name>
   ```

The script prompts for the local `sa` password, creates a temporary Azure database
copy on the same server, exports it directly to a temporary BACPAC, imports it into
a new uniquely named local database, and deletes the temporary Azure copy and
BACPAC. The Azure copy can incur charges. If cleanup fails, the script reports
what needs manual cleanup. A forced termination or machine failure can also leave
the copy or BACPAC behind. SqlPackage and Docker receive the local password as a
command-line argument, which may be visible to other users on the machine while
they run.

Each run leaves existing local databases untouched. The script prints the new
database name without changing API configuration. To use it, set
`Initial Catalog` in `ConnectionStrings:LocalConnection` to that name in the
untracked `PerFi.API/appsettings.Development.json`, with
`Database:UseLocalConnection` set to `true`. Development API startup applies
pending migrations to that database. The copied data and any temporary files
contain sensitive financial information.

The VS Code **All** configuration starts the API, BFF, and UI. The UI runs in a
terminal without Blazor managed debugging; open `http://localhost:5240` if a
browser does not open automatically. For local HTTP login, it allows the BFF
session cookie without the Secure attribute, so use it only on a trusted local
machine. Production cookies remain Secure.

## Run the API and Migrations

In Development, migrations are automatically applied on startup in `PerFi.API/Program.cs` via `dbContext.Database.Migrate()`.

Start the API:

```bash
dotnet run --project PerFi.API/PerFi.API.csproj
```

Optional manual migration apply:

```bash
dotnet dotnet-ef database update --project PerFi.Infrastructure/PerFi.Infrastructure.csproj --startup-project PerFi.API/PerFi.API.csproj
```

## Create Additional Migrations

After model changes:

```bash
dotnet dotnet-ef migrations add <MigrationName> --project PerFi.Infrastructure/PerFi.Infrastructure.csproj --startup-project PerFi.API/PerFi.API.csproj --output-dir Migrations
```

## Reset Local Database (Optional)

This removes local SQL data volume and recreates the database.

```bash
docker compose down -v
docker compose up -d
```

## Recommended Database UI

Recommended app: DBeaver Community Edition.

Connection settings:
1. Host: `localhost`
2. Port: `1433`
3. Database: `PerFi`
4. User: `sa`
5. Password: same value used in Docker and appsettings
6. Encrypt: off for local only, or trust server certificate
