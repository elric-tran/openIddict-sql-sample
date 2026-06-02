# OpenIddict Sample Identity Platform

This repository is a production-oriented sample identity platform built with .NET 8, Microsoft SQL Server, OpenIddict-style OAuth flows, and React SPAs.

The project demonstrates:

- IdentityServer using ASP.NET Core Identity, EF Core, SQL Server, and token endpoints.
- Resource A API and Resource B API protected by JWT bearer authentication.
- Resource A SPA and Resource B SPA built with React and pnpm.
- Authorization Code Flow with PKCE for browser-based SPA login.
- Client Credentials Flow for service-to-service calls from Resource A API to Resource B API.
- External SQL Server connectivity for Docker containers using service and host-aware configuration.
- Migration-first database initialization with a startup shell script.

## Solution structure

```text
src/
  IdentityServer/
  ResourceA.Api/
  ResourceA.Spa/
  ResourceB.Api/
  ResourceB.Spa/
  Shared/
docs/
tests/
scripts/
```

Important files:

- Identity server: `src/IdentityServer/Program.cs`
- Resource A API: `src/ResourceA.Api/Program.cs`
- Resource B API: `src/ResourceB.Api/Program.cs`
- Resource A SPA: `src/ResourceA.Spa/src/App.tsx`
- Resource B SPA: `src/ResourceB.Spa/src/App.tsx`
- Docker Compose: `docker-compose.yml`
- Migration runner: `scripts/run-identityserver-migrations.sh`

## Technology stack

- .NET 8
- ASP.NET Core Identity
- EF Core 8
- Microsoft SQL Server
- JWT bearer authentication
- React
- Vite
- pnpm
- Docker Compose

## Local endpoints

| Service | URL |
| --- | --- |
| IdentityServer | `http://localhost:5000` |
| Resource A API | `http://localhost:5001` |
| Resource B API | `http://localhost:5002` |
| Resource A SPA | `http://localhost:5173` |
| Resource B SPA | `http://localhost:5174` |

## Default admin account

```text
Email: admin@example.com
Password: Admin123!
```

## SQL Server configuration

For host-local development, the IdentityServer default connection string uses Windows Integrated Security:

```text
Data Source=localhost;Initial Catalog=IdentityServerDb;Integrated Security=True;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=True;
```

For Docker Compose, Linux containers cannot use Windows Integrated Security unless Kerberos is configured. The Docker configuration uses SQL authentication and connects to the host machine through `host.docker.internal`.

Before running with Docker Compose:

- Enable SQL Server mixed-mode authentication.
- Enable TCP/IP for SQL Server.
- Ensure SQL Server listens on port `1433`.
- Allow Docker traffic through the host firewall.
- Replace sample passwords with secret-managed values.

## Run with Docker Compose

```bash
docker compose up --build
```

The IdentityServer container runs `scripts/run-identityserver-migrations.sh`, which applies EF Core migrations first and then starts the IdentityServer application.

## Authorization Code Flow with PKCE

The SPAs use Authorization Code Flow with PKCE to authenticate users through IdentityServer.

```mermaid
sequenceDiagram
    participant User
    participant SPA as React SPA
    participant Identity as IdentityServer
    participant API as Resource API

    User->>SPA: Open protected page
    SPA->>Identity: Redirect to authorize with PKCE challenge
    Identity->>User: Show login page
    User->>Identity: Submit credentials
    Identity->>SPA: Redirect back with authorization code
    SPA->>Identity: Exchange code and verifier for tokens
    Identity->>SPA: Return access token and identity token
    SPA->>API: Call protected endpoint with bearer token
    API->>SPA: Return protected data
```

Flow summary:

1. User opens Resource A SPA or Resource B SPA.
2. SPA redirects the user to IdentityServer with a PKCE challenge.
3. IdentityServer authenticates the user.
4. IdentityServer redirects back to the SPA with an authorization code.
5. SPA exchanges the code and PKCE verifier for tokens.
6. SPA calls its API with the access token.

## Client Credentials Flow

Resource A API uses Client Credentials Flow to call Resource B API without a user context.

```mermaid
sequenceDiagram
    participant SPA as Resource A SPA
    participant ApiA as Resource A API
    participant Identity as IdentityServer
    participant ApiB as Resource B API

    SPA->>ApiA: POST call Resource B with user token
    ApiA->>Identity: Request machine token with client credentials
    Identity->>ApiA: Return access token for resource B scope
    ApiA->>ApiB: Call internal data with machine token
    ApiB->>ApiA: Return internal data
    ApiA->>SPA: Return combined response
```

Flow summary:

1. Resource A SPA calls Resource A API.
2. Resource A API requests a machine-to-machine token from IdentityServer.
3. IdentityServer validates the confidential client and returns an access token with `resource_b_api` scope.
4. Resource A API calls Resource B API with the machine token.
5. Resource B API validates the token and returns protected internal data.

## Docker service URLs

Inside Docker Compose, containers must use service DNS names instead of `localhost`:

```text
IdentityServer from other containers: http://identity-server:5000
Resource B API from Resource A API: http://resource-b-api:5002
```

Host browser clients continue using localhost URLs through published ports.

## Useful commands

Build the .NET solution:

```bash
dotnet build OpenIddictSample.sln
```

Build Resource A SPA:

```bash
pnpm --dir src/ResourceA.Spa build
```

Build Resource B SPA:

```bash
pnpm --dir src/ResourceB.Spa build
```

Run IdentityServer migrations only:

```bash
dotnet run --project src/IdentityServer/IdentityServer.csproj -- --migrate-only
```

## Documentation

- Client Credentials Flow: `docs/client-credentials-flow.md`
- Device Code Flow: `docs/device-code-flow.md`
- Deployment: `docs/deployment.md`
- Security: `docs/security.md`
- Admin UI: `docs/admin-ui.md`

## Prompt template

A reusable copy-and-paste prompt template is available in `PROMPT_TEMPLATE.md`.
