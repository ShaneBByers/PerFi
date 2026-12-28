# PerFi agent guide

## Project overview

PerFi is a personal-finance application built as a .NET 10 solution. It includes an ASP.NET Core API, a Blazor WebAssembly UI, a backend-for-frontend (BFF), a console tool, and shared domain, application, infrastructure, and dependency-registration projects.

## Architecture and conventions

- Keep business rules in `PerFi.Domain` or `PerFi.Application`; keep HTTP concerns in `PerFi.API` and persistence concerns in `PerFi.Infrastructure`.
- `PerFi.Application` contains service contracts, commands, and application services. `PerFi.Infrastructure` contains EF Core persistence, repositories, mappings, and migrations. `PerFi.Bootstrapper` wires shared services.
- `PerFi.Blazor` contains the browser UI and API clients. `PerFi.Blazor.BFF` handles the browser session and proxies requests to the API. `PerFi.Console` contains operational commands such as backup import/export and user creation.
- All money math for the screens lives in `PerFi.Application/Services` (`Insights` for the screens, `Retirement` for the retirement engine) and reaches the UI as read models (`PerFi.Domain/Entities/Insights`) ready to draw. Blazor formats values and holds view state; the Update page's live preview is the one exception.
- UI pages are in `PerFi.Blazor/Pages` by section, shared pieces in `Components`, hand-built SVG charts in `Components/Charts`, and shared styles in `wwwroot/css/app.css` (`pf-` classes). Titles and labels stay short, and unbuilt features are marked **Planned**.
- `docs/roadmap-v3.md` describes business rules, the current code and what is left to build; `docs/roadmap-v2.md` and `docs/roadmap.md` are history.
- Fixed choices (account kinds, tax treatments and the like) are C# enums with matching lookup tables. Keep the schema normalized.
- Database changes also update console backup export, import and reset, with a new backup schema version.
- Follow the established patterns in the nearest related code and tests. Preserve existing API behavior and user-level data isolation when changing finance or account features.
- Keep package versions in `Directory.Packages.props`; shared compiler and build settings are in `Directory.Build.props`.
- Target framework is `net10.0`. Nullable reference types and implicit usings are enabled, and warnings are treated as errors.
- Do not add credentials, tokens, or real personal-finance data to source, tests, logs, or documentation. Keep local secrets in ignored local configuration.

## Build and test

- Run the full suite with `dotnet test PerFi.slnx`. This restores, builds, and tests the solution; the command was verified successfully with .NET SDK `10.0.300`.
- For a focused check, pass the affected test project instead of the solution, for example `dotnet test PerFi.Tests.API.Unit/PerFi.Tests.API.Unit.csproj`.
- The solution's unit and integration test projects are listed in `PerFi.slnx`. Integration tests use isolated SQLite test databases; running the test suite does not require the local SQL Server container.
- There is no repository-wide lint script. Build settings and compiler diagnostics are enforced through `Directory.Build.props`.

## Local development

- To run the API against local SQL Server, start the container with `docker compose up -d`, then follow `docs/local-database.md` to check local connection configuration before running `dotnet run --project PerFi.API/PerFi.API.csproj`.
- API startup applies EF Core migrations automatically in Development. Treat migrations as schema changes: update the model configuration and add a migration when persistence changes.
