#nullable enable
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

static class ServiceConfiguration
{
    public static void ConfigureServices(WebApplicationBuilder builder)
    {
        ValidateConfiguration(builder);
        
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new() { Title = "User API", Version = "v1" }));
        
        AddHealthChecks(builder);
        ConfigureCors(builder);
        ConfigureDatabase(builder);
        ConfigureCaching(builder);
        ConfigureRateLimiting(builder);
        
        builder.Services.AddSingleton<UserValidator>();
        builder.Services.AddAuthorization();
        builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
        builder.Services.Configure<KestrelServerOptions>(o => o.Limits.MaxRequestBodySize = AppConstants.MaxRequestBodySize);
    }

    static void ValidateConfiguration(WebApplicationBuilder builder)
    {
        if (string.IsNullOrEmpty(builder.Configuration.GetConnectionString("DefaultConnection")))
            throw new InvalidOperationException("DefaultConnection string is not configured");
    }

    static void AddHealthChecks(WebApplicationBuilder builder) =>
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>()
            .AddCheck("memory", () => GC.GetTotalMemory(false) < AppConstants.MemoryThresholdBytes
                ? Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy() 
                : Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Degraded($"High memory: {GC.GetTotalMemory(false) / 1024 / 1024}MB"));

    static void ConfigureCors(WebApplicationBuilder builder)
    {
        var origins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>();
        builder.Services.AddCors(o => o.AddDefaultPolicy(p => 
        {
            if (origins?.Length > 0) p.WithOrigins(origins);
            else if (builder.Environment.IsDevelopment()) p.AllowAnyOrigin();
            else throw new InvalidOperationException("AllowedOrigins must be configured in production");
            p.WithMethods("GET", "POST", "PUT", "DELETE").AllowAnyHeader();
        }));
    }

    static void ConfigureDatabase(WebApplicationBuilder builder) =>
        builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(
            builder.Configuration.GetConnectionString("DefaultConnection")!, 
            npg => { npg.EnableRetryOnFailure(AppConstants.DatabaseRetryCount); npg.CommandTimeout(AppConstants.DatabaseTimeoutSeconds); }));

    static void ConfigureCaching(WebApplicationBuilder builder)
    {
        builder.Services.AddMemoryCache();
        builder.Services.AddResponseCaching();
        builder.Services.AddOutputCache(o => o.AddBasePolicy(b => b.Expire(TimeSpan.FromMinutes(AppConstants.CacheExpirationMinutes))));
    }

    static void ConfigureRateLimiting(WebApplicationBuilder builder) =>
        builder.Services.AddRateLimiter(o => o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
            _ => RateLimitPartition.GetFixedWindowLimiter("global", _ => new() { Window = TimeSpan.FromMinutes(1), PermitLimit = AppConstants.RateLimitPerMinute })));
}
