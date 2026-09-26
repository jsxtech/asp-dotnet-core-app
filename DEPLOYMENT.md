# Production Deployment Notes

## Database Migration
Migrations are NOT applied automatically in Production. Run them separately before/at deploy time:
```bash
dotnet ef database update
```

## Environment Variables (Required for Production)
Provide secrets via the environment or a secret store — never commit them.
```bash
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection=Host=db;Database=appdb;Username=postgres;Password=<USE_SECRET>
AllowedOrigins__0=https://yourdomain.com
```
`appsettings.Production.json` intentionally omits the connection string so it must come
from the environment/secret store.

## Reverse Proxy / TLS
The app trusts `X-Forwarded-For` / `X-Forwarded-Proto` (forwarded headers are enabled).
Terminate TLS at the proxy and ensure it sets these headers, otherwise HTTPS redirection
and per-client rate limiting will not work correctly. Only expose a trusted proxy to clients.

## Security Checklist
- [ ] Set strong database password (not 'postgres') via secret
- [ ] Configure AllowedOrigins for production (env or config)
- [ ] Set up JWT authentication secrets (auth not yet implemented)
- [ ] Enable HTTPS with valid certificates at the proxy
- [ ] Review and adjust rate limits
- [ ] Set up monitoring and alerting
- [ ] Confirm /health is reachable by the orchestrator (exempt from rate limiting)

## Docker Compose
Copy `.env.example` to `.env` and set `POSTGRES_USER` / `POSTGRES_PASSWORD`. For production,
prefer Docker/Swarm/K8s secrets over environment variables for sensitive values.
