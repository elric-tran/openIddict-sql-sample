# Client Credentials Flow

Resource A calls Resource B as a machine-to-machine client.

## Token request

For host-local development, `ResourceA.Api` posts to `http://localhost:5000/connect/token`. In Docker Compose, it must use the service DNS name `http://identity-server:5000/connect/token`; using `localhost:5000` inside the container points back to the Resource A container and causes connection refused.

Host-local example:

```bash
curl -X POST http://localhost:5000/connect/token \
  -d grant_type=client_credentials \
  -d client_id=resource-a-api-client \
  -d client_secret=resource-a-api-secret \
  -d scope=resource_b_api
```

## Resource B call

`ResourceA.Api` sends the returned bearer token to `GET /api/b/internal-data`. In Docker Compose, Resource B is reached as `http://resource-b-api:5002/api/b/internal-data`.

## Validation

`ResourceB.Api` validates issuer, audience, signing key, and the `resource_b_api` scope.

## Secret rotation

Rotate `resource-a-api-client` in the Admin UI/data store, update the `ResourceAClient:Secret` setting, deploy, then revoke old tokens.

## Production security

Store secrets in a secret manager, prefer certificates or managed identity where possible, use HTTPS, short token lifetime, audit all token issuance, and rate-limit `/connect/token`.

