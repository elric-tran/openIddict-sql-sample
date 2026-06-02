# Security

The sample includes secure defaults for local development and documents production requirements.

- No development certificate in production.
- Load signing credentials from a secret store or mounted certificate.
- Use shared Data Protection keys for scaled IdentityServer instances.
- Enforce HTTPS, HSTS, secure cookies, and SameSite settings.
- Restrict CORS to each SPA origin.
- Rotate refresh tokens and revoke compromised tokens.
- Keep access tokens short-lived.
- Audit login, logout, token, client, scope, user, and admin actions.
- Rate-limit login and token endpoints.
- Enable account lockout and strong password policy.
- Require Administrator role for Admin UI.

