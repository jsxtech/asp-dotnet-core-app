#nullable enable
using Microsoft.EntityFrameworkCore;

static class SystemEndpoints
{
    public static void MapSystemEndpoints(this WebApplication app)
    {
        var system = app.MapGroup("/api").WithTags("System");
        
        app.MapGet("/", () => "Hello World!");
        system.MapGet("/time", () => DateTime.UtcNow);
        system.MapGet("/config", GetConfig);
        system.MapGet("/stats", GetStats);
        system.MapGet("/metrics", GetMetrics);
    }

    static IResult GetConfig(IConfiguration config, IHostEnvironment env) =>
        Results.Ok(new { AppName = config["AppName"], Environment = env.EnvironmentName });

    static async Task<IResult> GetStats(AppDbContext db, CancellationToken ct)
    {
        var totalUsers = await db.Users.CountAsync(ct);
        var recentUsers = await db.Users.CountAsync(u => u.CreatedAt > DateTime.UtcNow.AddDays(-7), ct);
        var oldestUser = await db.Users.OrderBy(u => u.CreatedAt).Select(u => u.CreatedAt).FirstOrDefaultAsync(ct);
        return Results.Ok(new { totalUsers, recentUsers, oldestUser, timestamp = DateTime.UtcNow });
    }

    static IResult GetMetrics()
    {
        var process = System.Diagnostics.Process.GetCurrentProcess();
        return Results.Ok(new
        {
            memoryMB = process.WorkingSet64 / 1024 / 1024,
            cpuTimeSeconds = process.TotalProcessorTime.TotalSeconds,
            threadCount = process.Threads.Count,
            uptime = DateTime.UtcNow - process.StartTime.ToUniversalTime()
        });
    }
}
