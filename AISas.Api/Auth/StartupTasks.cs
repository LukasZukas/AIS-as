using AisAs.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace AISas.Api.Auth;

/// <summary>
/// Optional work done when the API starts, switched on in configuration. On a hosting
/// provider nobody runs "dotnet ef database update" or seed.sql by hand, so the API can do it:
///   Database:MigrateOnStartup  - apply EF Core migrations
///   Seed:DomainData            - run seed.sql if there are no modules yet
///   Seed:DemoUsers             - create the demo accounts (DevUserSeeder)
/// </summary>
public static class StartupTasks
{
    public static async Task RunAsync(WebApplication app)
    {
        var config = app.Configuration;
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(StartupTasks));

        if (config.GetValue<bool>("Database:MigrateOnStartup"))
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            logger.LogInformation("Database migrations applied.");
        }

        if (config.GetValue<bool>("Seed:DomainData"))
            await SeedDomainDataAsync(app.Services, logger);

        if (config.GetValue<bool>("Seed:DemoUsers"))
            await DevUserSeeder.SeedAsync(app.Services);
    }

    private static async Task SeedDomainDataAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        try
        {
            if (await db.Modules.AnyAsync()) return;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Skipping data seeding: the database is not reachable or not migrated.");
            return;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "seed.sql");
        if (!File.Exists(path))
        {
            logger.LogWarning("seed.sql was not found at {Path}.", path);
            return;
        }

        // Run the script on the raw connection: it holds many statements and no parameters.
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = await File.ReadAllTextAsync(path);
        await command.ExecuteNonQueryAsync();
        logger.LogInformation("Domain data seeded from seed.sql.");
    }
}
