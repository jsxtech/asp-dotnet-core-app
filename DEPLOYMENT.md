# Production Deployment Notes

## Database Migration
Run migrations separately before deploying:
```bash
dotnet ef database update
```

## Environment Variables (Required for Production)
```bash
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection=Host=db;Database=appdb;Username=postgres;Password=<USE_SECRET>
AllowedOrigins__0=https://yourdomain.com
```

## Security Checklist
- [ ] Set strong database password (not 'postgres')
- [ ] Configure AllowedOrigins in appsettings.Production.json
- [ ] Set up JWT authentication secrets
- [ ] Enable HTTPS with valid certificates
- [ ] Review and adjust rate limits
- [ ] Set up monitoring and alerting

## Docker Compose Production
Use secrets instead of environment variables for sensitive data.
