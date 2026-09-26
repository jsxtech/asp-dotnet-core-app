using Serilog;
using Microsoft.Extensions.Hosting;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/app.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();
    
    ServiceConfiguration.ConfigureServices(builder);

    var app = builder.Build();

    app.InitializeDatabase();
    app.ConfigureMiddleware();
    app.MapHealthChecks("/health").DisableRateLimiting();
    app.MapUserEndpoints();
    app.MapSystemEndpoints();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application failed to start");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
