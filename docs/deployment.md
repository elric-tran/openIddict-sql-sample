# Deployment

## Local development

Run services on these ports:

- IdentityServer: `http://localhost:5000`
- ResourceA.Api: `http://localhost:5001`
- ResourceB.Api: `http://localhost:5002`
- ResourceA.Spa: `http://localhost:5173`
- ResourceB.Spa: `http://localhost:5174`

Use `docker compose up --build` or run each project with `dotnet run` and `pnpm dev`.

## Production setup

Use an external SQL Server for local development and Docker Compose. The SQL Server instance is intentionally not part of the Docker network. Host-run Windows processes can use `localhost` with Integrated Security. Linux-based Docker containers cannot use Windows Integrated Security/Kerberos unless a domain/Kerberos setup is configured, so containers should use SQL authentication and connect to the host/external SQL Server through `host.docker.internal`.

For service-to-service HTTP calls inside Docker Compose, do not use `localhost`. Use Compose service DNS names:

- IdentityServer from other containers: `http://identity-server:5000`
- Resource B API from Resource A API: `http://resource-b-api:5002`

## Certificates

Do not use development certificates in production. Load signing certificates from an environment variable, file mount, or secret store.

## Database migration and seed data

The application applies EF Core migrations at startup and then seeds default clients, scopes, users, and roles. In Docker Compose, [`scripts/run-identityserver-migrations.sh`](../scripts/run-identityserver-migrations.sh) runs `dotnet run -- --migrate-only` first, then starts IdentityServer. This avoids requiring the `dotnet-ef` CLI inside the container.

## Environment variables

Configure connection strings, signing keys/certificates, SPA origins, client secrets, and Data Protection key storage per environment.

Host local SQL Server connection string:

```text
Data Source=localhost;Initial Catalog=IdentityServerDb;Integrated Security=True;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=True;
```

Docker-to-external-SQL connection string using SQL authentication:

```text
Data Source=host.docker.internal;Initial Catalog=IdentityServerDb;User Id=sa;Password=Your_strong_password123;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=True;
```

Before running Docker Compose, enable SQL Server mixed-mode authentication, enable TCP/IP on port `1433`, allow inbound firewall access from Docker, and replace the sample `sa` password with a secret-managed value.

## Reverse proxy

Terminate TLS, forward `X-Forwarded-*` headers, enable HSTS, and restrict CORS to known SPA origins.

