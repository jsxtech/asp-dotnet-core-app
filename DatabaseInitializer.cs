#nullable enable
using Microsoft.EntityFrameworkCore;
using Serilog;

static class DatabaseInitializer
{
    public static void InitializeDatabase(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;

        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.Migrate();
            Log.Information("Database migration completed successfully");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Database migration failed - continuing without database");
        }
    }
}
