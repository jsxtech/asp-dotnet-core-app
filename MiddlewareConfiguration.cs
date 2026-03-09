#nullable enable

static class MiddlewareConfiguration
{
    public static void ConfigureMiddleware(this WebApplication app)
    {
        app.UseMiddleware<ErrorHandlingMiddleware>();
        app.UseRateLimiter();
        app.UseResponseCompression();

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

        app.UseCors();
        app.UseAuthorization();
        app.UseResponseCaching();
        app.UseOutputCache();
    }
}
