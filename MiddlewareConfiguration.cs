using Serilog;

static class MiddlewareConfiguration
{
    public static void ConfigureMiddleware(this WebApplication app)
    {
        // Must run first so downstream middleware sees the real client IP and scheme
        // (rate limiting partitions by IP; HTTPS redirection relies on X-Forwarded-Proto).
        app.UseForwardedHeaders();

        app.UseMiddleware<ErrorHandlingMiddleware>();
        app.UseSerilogRequestLogging();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        else
        {
            app.UseHttpsRedirection();
            app.UseHsts();
        }

        app.UseRouting();

        // CORS must wrap the rate limiter so rejected/preflight requests still receive
        // CORS headers and OPTIONS handling happens before throttling.
        app.UseCors();
        app.UseRateLimiter();
        app.UseResponseCompression();
        app.UseAuthorization();
        app.UseResponseCaching();
        app.UseOutputCache();
    }
}
