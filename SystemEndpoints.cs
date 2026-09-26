using Microsoft.EntityFrameworkCore;

static class SystemEndpoints
{
    public static void MapSystemEndpoints(this WebApplication app)
    {
        var system = app.MapGroup("/api").WithTags("System");

        app.MapGet("/", () => Results.Ok(ApiResponse<object>.Ok(new { message = "Hello World!" })));
        system.MapGet("/time", () => Results.Ok(ApiResponse<object>.Ok(new { time = DateTime.UtcNow })));
        system.MapGet("/config", GetConfig);
        system.MapGet("/stats", GetStats);
        system.MapGet("/metrics", GetMetrics);
    }

    static IResult GetConfig(IConfiguration config, IHostEnvironment env)
    {
        if (!env.IsDevelopment())
            return Results.NotFound();

        return Results.Ok(ApiResponse<object>.Ok(new { AppName = config["AppName"], Environment = env.EnvironmentName }));
    }

    static async Task<IResult> GetStats(AppDbContext db, IHostEnvironment env, CancellationToken ct)
    {
        // No auth layer yet — aggregate data is only exposed in development.
        if (!env.IsDevelopment())
            return Results.NotFound();

        var totalUsers = await db.Users.CountAsync(ct);
        var recentUsers = await db.Users.CountAsync(u => u.CreatedAt > DateTime.UtcNow.AddDays(-7), ct);
        var oldestUser = await db.Users.AsNoTracking().OrderBy(u => u.CreatedAt).Select(u => (DateTime?)u.CreatedAt).FirstOrDefaultAsync(ct);
        return Results.Ok(ApiResponse<object>.Ok(new { totalUsers, recentUsers, oldestUser, timestamp = DateTime.UtcNow }));
    }

    static IResult GetMetrics(IHostEnvironment env)
    {
        // Process internals (memory, CPU, threads, uptime) are sensitive — dev-only until auth exists.
        if (!env.IsDevelopment())
            return Results.NotFound();

        using var process = System.Diagnostics.Process.GetCurrentProcess();
        return Results.Ok(ApiResponse<object>.Ok(new
        {
            memoryMB = process.WorkingSet64 / 1024 / 1024,
            cpuTimeSeconds = process.TotalProcessorTime.TotalSeconds,
            threadCount = process.Threads.Count,
            uptime = DateTime.UtcNow - process.StartTime.ToUniversalTime()
        }));
    }
}
