# Security Best Practices & Configuration Guide

## Table of Contents
1. [User Secrets for Local Development](#user-secrets-for-local-development)
2. [Environment Variables for Production](#environment-variables-for-production)
3. [Configuration Options](#configuration-options)
4. [Production Deployment Checklist](#production-deployment-checklist)
5. [Security Features Implemented](#security-features-implemented)

---

## User Secrets for Local Development

### What are User Secrets?
User Secrets is a secure way to store sensitive configuration data during development without committing it to source control.

### Setting Up User Secrets

1. **Initialize User Secrets** (if not already initialized):
   ```bash
   cd src/TodoApi
   dotnet user-secrets init
   ```

2. **Set the Database Connection String**:
   ```bash
   dotnet user-secrets set "ConnectionStrings:TodoDatabase" "Server=localhost;Database=TodoList;User Id=sa;Password=YourActualPassword;TrustServerCertificate=true"
   ```

3. **Configure Database Options**:
   ```bash
   # For development, use in-memory database
   dotnet user-secrets set "DatabaseOptions:UseInMemoryDatabase" "true"
   
   # For testing with actual SQL Server
   dotnet user-secrets set "DatabaseOptions:UseInMemoryDatabase" "false"
   ```

4. **Configure CORS for Development**:
   ```bash
   dotnet user-secrets set "CorsSettings:AllowedOrigins:0" "http://localhost:3000"
   dotnet user-secrets set "CorsSettings:AllowedOrigins:1" "http://localhost:5173"
   ```

5. **List all secrets** (to verify):
   ```bash
   dotnet user-secrets list
   ```

### Where are User Secrets Stored?
- **Windows**: `%APPDATA%\Microsoft\UserSecrets\<user_secrets_id>\secrets.json`
- **Linux/macOS**: `~/.microsoft/usersecrets/<user_secrets_id>/secrets.json`

---

## Environment Variables for Production

### Setting Environment Variables

**Docker/Container Environments**:
```dockerfile
ENV ConnectionStrings__TodoDatabase="Server=prod-server;Database=TodoList;..."
ENV DatabaseOptions__UseInMemoryDatabase="false"
ENV RateLimiting__PermitLimit="100"
```

**Azure App Service**:
Navigate to Configuration → Application Settings and add:
- `ConnectionStrings__TodoDatabase`
- `DatabaseOptions__UseInMemoryDatabase`
- `CorsSettings__AllowedOrigins__0`

**Linux/macOS**:
```bash
export ConnectionStrings__TodoDatabase="Server=..."
export DatabaseOptions__UseInMemoryDatabase="false"
```

**Windows**:
```powershell
$env:ConnectionStrings__TodoDatabase="Server=..."
$env:DatabaseOptions__UseInMemoryDatabase="false"
```

---

## Configuration Options

### Connection Strings

```json
{
  "ConnectionStrings": {
    "TodoDatabase": "Server=localhost;Database=TodoList;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=true"
  }
}
```

**Important**: Never commit actual passwords to source control!

### Database Options

```json
{
  "DatabaseOptions": {
    "UseInMemoryDatabase": true  // Set to false for SQL Server
  }
}
```

- `true`: Uses Entity Framework In-Memory database (for development/testing)
- `false`: Uses SQL Server with the connection string

### CORS Settings

```json
{
  "CorsSettings": {
    "AllowedOrigins": [
      "https://your-production-domain.com",
      "https://your-staging-domain.com"
    ]
  }
}
```

**Development**:
```json
{
  "CorsSettings": {
    "AllowedOrigins": ["*"]  // Allows all origins - DEV ONLY!
  }
}
```

### Rate Limiting

```json
{
  "RateLimiting": {
    "PermitLimit": 100,     // Number of requests allowed
    "Window": 60,           // Time window in seconds
    "QueueLimit": 10        // Number of queued requests
  }
}
```

### Logging

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
```

---

## Production Deployment Checklist

### 🔐 Security

- [ ] **Remove hardcoded credentials** - All credentials stored in secure configuration
- [ ] **Use HTTPS only** - Configure SSL/TLS certificates
- [ ] **Restrict CORS** - Set specific allowed origins, not "*"
- [ ] **Enable authentication** - Add JWT or OAuth2 if needed
- [ ] **Update rate limits** - Adjust based on expected load
- [ ] **Review error messages** - Don't expose stack traces or sensitive data
- [ ] **Enable HSTS** - Add `app.UseHsts()` for production
- [ ] **SQL Injection protection** - Using EF Core parameterized queries ✓
- [ ] **Input validation** - Data Annotations in place ✓

### 🗄️ Database

- [ ] **Use SQL Server** - Set `UseInMemoryDatabase: false`
- [ ] **Secure connection string** - Store in Azure Key Vault or AWS Secrets Manager
- [ ] **Enable connection pooling** - Default in EF Core ✓
- [ ] **Run migrations** - Apply database schema updates
- [ ] **Backup strategy** - Configure automated backups
- [ ] **Connection resiliency** - Consider adding retry policies

### 📊 Monitoring & Observability

- [ ] **Health checks** - `/health` endpoint configured ✓
- [ ] **Structured logging** - Using ILogger throughout ✓
- [ ] **Application Insights** - Or your monitoring tool of choice
- [ ] **Error tracking** - Sentry, Raygun, or similar
- [ ] **Performance monitoring** - Track API response times
- [ ] **Log aggregation** - ELK Stack, Splunk, or cloud-native solutions

### ⚡ Performance

- [ ] **Response compression** - Enabled ✓
- [ ] **Response caching** - Configure for GET endpoints
- [ ] **Database indexes** - Create appropriate indexes
- [ ] **Connection strings** - Use connection pooling (default in EF)
- [ ] **Async operations** - All DB operations are async ✓
- [ ] **Pagination** - Implemented for list endpoints ✓

### 🔧 Configuration

- [ ] **Environment-specific settings** - appsettings.Production.json
- [ ] **Feature flags** - For gradual rollout of new features
- [ ] **API versioning** - Plan for v2, v3 endpoints
- [ ] **Documentation** - Swagger UI accessible (dev only) or API docs

### 🧪 Testing

- [ ] **Unit tests passing** - Run `dotnet test` ✓
- [ ] **Integration tests** - Test full request/response cycle
- [ ] **Load testing** - Verify performance under load
- [ ] **Security scanning** - OWASP ZAP, Snyk, or similar

### 🚀 Deployment

- [ ] **CI/CD pipeline** - Automated build and deploy
- [ ] **Blue-green deployment** - Zero-downtime deployments
- [ ] **Rollback plan** - Documented rollback procedure
- [ ] **Environment variables** - All secrets configured
- [ ] **Health check verification** - Ensure health endpoints work
- [ ] **Smoke tests** - Post-deployment verification

---

## Security Features Implemented

### ✅ Implemented Security Features

1. **Configuration Security**
   - Connection strings moved to configuration (not hardcoded)
   - Support for User Secrets in development
   - Environment variable support for production

2. **Input Validation**
   - Data Annotations on DTOs
   - ModelState validation in all endpoints
   - String length limits (1-200 characters)
   - Required field validation

3. **Data Protection**
   - Secret field marked with `[JsonIgnore]`
   - DTO pattern prevents over-posting
   - Tested to ensure secrets never exposed

4. **Logging & Monitoring**
   - Structured logging for all operations
   - Request/response logging
   - Error logging with context
   - Health check endpoints (`/health`, `/health/ready`)

5. **API Protection**
   - Rate limiting (100 requests per 60 seconds)
   - CORS configuration (environment-specific)
   - Response compression (Brotli & Gzip)
   - Global exception handling

6. **Error Handling**
   - Consistent error response format
   - Appropriate HTTP status codes
   - No stack trace exposure to clients
   - Logged errors with correlation

7. **API Documentation**
   - Swagger/OpenAPI documentation
   - XML comments on all endpoints
   - Request/response examples
   - Error response documentation

---

## Example: Complete Local Setup

```bash
# 1. Clone the repository
git clone <repository-url>
cd copilot-lab-architect-mermaid-markdown

# 2. Navigate to the API project
cd src/TodoApi

# 3. Initialize user secrets
dotnet user-secrets init

# 4. Set your configuration
dotnet user-secrets set "ConnectionStrings:TodoDatabase" "Server=localhost;Database=TodoList;User Id=sa;Password=YourPassword;TrustServerCertificate=true"
dotnet user-secrets set "DatabaseOptions:UseInMemoryDatabase" "true"
dotnet user-secrets set "CorsSettings:AllowedOrigins:0" "http://localhost:3000"

# 5. Build the solution
cd ..
dotnet build

# 6. Run tests
dotnet test

# 7. Run the API
cd TodoApi
dotnet run

# 8. Access Swagger UI
# Navigate to: https://localhost:<port>/swagger
```

---

## Support & Resources

- [ASP.NET Core Security](https://docs.microsoft.com/en-us/aspnet/core/security/)
- [User Secrets Documentation](https://docs.microsoft.com/en-us/aspnet/core/security/app-secrets)
- [Azure Key Vault Integration](https://docs.microsoft.com/en-us/azure/key-vault/)
- [OWASP Top 10](https://owasp.org/www-project-top-ten/)
