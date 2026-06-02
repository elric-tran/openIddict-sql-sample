# Free prompt template for everyone

Use this prompt to generate a similar working project with different names. Replace the values inside `{...}` before sending it to an AI coding assistant.

```text
Build a production-ready identity platform named {ProjectName}.

Technology requirements:
- Use .NET 8.
- Use Microsoft SQL Server.
- Use EF Core 8.
- Use ASP.NET Core Identity.
- Use OpenIddict-style OAuth/OIDC endpoints and token handling.
- Use React SPAs with pnpm.
- Use Docker Compose.

Solution structure:
- src/{IdentityServerName}
- src/{ResourceAName}.Api
- src/{ResourceAName}.Spa
- src/{ResourceBName}.Api
- src/{ResourceBName}.Spa
- src/{SharedProjectName}
- docs
- tests
- scripts

Identity server requirements:
- Implement login and logout.
- Implement an Admin UI for users, roles, clients, scopes, tokens, and audit logs.
- Seed default admin user:
  - Email: {AdminEmail}
  - Password: {AdminPassword}
- Seed OAuth clients:
  - {ResourceAClientId}
  - {ResourceBClientId}
  - {ResourceAApiClientId}
  - {DeviceClientId}
- Seed scopes:
  - openid
  - profile
  - email
  - offline_access
  - {ResourceAApiScope}
  - {ResourceBApiScope}
- Implement these endpoints:
  - /connect/authorize
  - /connect/token
  - /connect/logout
  - /connect/userinfo
  - /connect/revocation
  - /connect/introspect
  - /connect/device
  - /connect/verify
  - /.well-known/openid-configuration

Authorization Code Flow with PKCE:
- {ResourceAName}.Spa must sign in through {IdentityServerName} using Authorization Code Flow with PKCE.
- {ResourceBName}.Spa must sign in through {IdentityServerName} using Authorization Code Flow with PKCE.
- Each SPA must implement login, logout, callback handling, protected route behavior, and API calls.

Resource API requirements:
- {ResourceAName}.Api must validate JWT bearer tokens from {IdentityServerName}.
- {ResourceAName}.Api must require scope {ResourceAApiScope}.
- {ResourceAName}.Api must expose:
  - GET /api/a/profile
  - GET /api/a/data
  - POST /api/a/call-resource-b
- {ResourceBName}.Api must validate JWT bearer tokens from {IdentityServerName}.
- {ResourceBName}.Api must require scope {ResourceBApiScope}.
- {ResourceBName}.Api must expose:
  - GET /api/b/profile
  - GET /api/b/data
  - GET /api/b/internal-data

Client Credentials Flow:
- {ResourceAName}.Api must call {ResourceBName}.Api using Client Credentials Flow.
- Use client id {ResourceAApiClientId}.
- Use client secret {ResourceAApiClientSecret}.
- Request scope {ResourceBApiScope}.
- {ResourceAName}.Api must request a machine token from /connect/token.
- {ResourceAName}.Api must call {ResourceBName}.Api /api/b/internal-data with the machine token.

SQL Server requirements:
- Use database name {IdentityDatabaseName}.
- For local host execution, use this connection string:
  Data Source=localhost;Initial Catalog={IdentityDatabaseName};Integrated Security=True;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=True;
- For Docker containers connecting to an external SQL Server outside Docker network, use SQL authentication and host.docker.internal:
  Data Source=host.docker.internal;Initial Catalog={IdentityDatabaseName};User Id={SqlUser};Password={SqlPassword};Persist Security Info=False;Pooling=False;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=True;
- Do not put SQL Server inside Docker Compose unless explicitly requested.

Migration requirements:
- Add EF Core migrations.
- Add scripts/run-identityserver-migrations.sh.
- The script must run migrations first and then start the identity server.
- Add a --migrate-only application argument so the app can apply migrations and exit without requiring dotnet-ef inside Docker.

Docker requirements:
- Add docker-compose.yml.
- Containers must use service DNS names for service-to-service calls:
  - Identity server URL from other containers: http://{IdentityServerDockerServiceName}:5000
  - Resource B URL from Resource A API: http://{ResourceBDockerServiceName}:5002
- Do not use localhost for container-to-container calls.
- Host browser clients can use localhost through published ports.

Documentation requirements:
- Add README.md.
- Add Mermaid diagram for Authorization Code Flow with PKCE.
- Add Mermaid diagram for Client Credentials Flow.
- Add docs/client-credentials-flow.md.
- Add docs/device-code-flow.md.
- Add docs/deployment.md.
- Add docs/security.md.
- Add docs/admin-ui.md.

Validation requirements:
- Run dotnet build.
- Run pnpm build for each SPA.
- Ensure Docker Compose configuration uses correct service URLs and external SQL Server connection string.
```

## Example placeholder values

```text
{ProjectName}=OpenIddictSample
{IdentityServerName}=IdentityServer
{ResourceAName}=ResourceA
{ResourceBName}=ResourceB
{SharedProjectName}=Shared
{AdminEmail}=admin@example.com
{AdminPassword}=Admin123!
{ResourceAClientId}=resource-a-spa
{ResourceBClientId}=resource-b-spa
{ResourceAApiClientId}=resource-a-api-client
{ResourceAApiClientSecret}=resource-a-api-secret
{DeviceClientId}=device-client
{ResourceAApiScope}=resource_a_api
{ResourceBApiScope}=resource_b_api
{IdentityDatabaseName}=IdentityServerDb
{SqlUser}=sa
{SqlPassword}=change-this-password
{IdentityServerDockerServiceName}=identity-server
{ResourceBDockerServiceName}=resource-b-api
```
