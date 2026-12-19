using Community.Salto.Sync.ConsoleSample;
using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Model;
using Community.Salto.Sync.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

return await RunAsync(args);

static async Task<int> RunAsync(string[] args)
{
    if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
    {
        PrintUsage();
        return args.Length == 0 ? 1 : 0;
    }

    var configuration = BuildConfiguration();
    if (!TryParseCommand(args, out var command, out var entraObjectId, out var dryRun, out var parseError))
    {
        Console.Error.WriteLine(parseError);
        PrintUsage();
        return 1;
    }

    var validationError = ConfigurationValidator.Validate(configuration);
    if (validationError is not null)
    {
        Console.Error.WriteLine(validationError);
        Console.Error.WriteLine();
        Console.Error.WriteLine("Configure via user secrets (see samples/Community.Salto.Sync.Console/README.md) or environment variables.");
        return 1;
    }

    var host = Host.CreateDefaultBuilder()
        .ConfigureAppConfiguration(b => b.AddConfiguration(configuration))
        .ConfigureServices(services =>
        {
            services.AddEntraSaltoSync(configuration);
        })
        .Build();

    var sync = host.Services.GetRequiredService<IEntraSaltoSyncService>();

    try
    {
        var report = command switch
        {
            SyncCommand.All => await sync.SyncAllAsync(new SyncAllRequest
            {
                DryRun = dryRun,
                UseEntraDelta = true,
                Direction = SyncDirection.EntraToSalto,
            }, CancellationToken.None),
            SyncCommand.User => await sync.SyncUserAsync(new SyncUserRequest
            {
                EntraObjectId = entraObjectId!.Value,
                DryRun = dryRun,
                Direction = SyncDirection.EntraToSalto,
            }, CancellationToken.None),
            _ => throw new InvalidOperationException("Unknown command."),
        };

        Console.WriteLine($"RunId: {report.RunId}");
        Console.WriteLine($"DryRun: {report.DryRun}");
        Console.WriteLine($"Summary: {report.Summary}");
        Console.WriteLine($"Created: {report.Created}, Updated: {report.Updated}, Skipped: {report.Skipped}, Failed: {report.Failed}");
        return report.Failed > 0 ? 2 : 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine("Sync failed. Check Entra app permissions, Salto credentials, and product settings.");
        Console.Error.WriteLine(ex.Message);
        return 2;
    }
}

static IConfiguration BuildConfiguration()
{
    var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Development";
    return new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
        .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: false)
        .AddEnvironmentVariables()
        .AddUserSecrets<Program>(optional: true)
        .Build();
}

static bool TryParseCommand(
    string[] args,
    out SyncCommand command,
    out Guid? entraObjectId,
    out bool dryRun,
    out string error)
{
    command = default;
    entraObjectId = null;
    dryRun = false;
    error = string.Empty;

    if (args.Length < 2 || !string.Equals(args[0], "sync", StringComparison.OrdinalIgnoreCase))
    {
        error = "Expected: sync <all|user> ...";
        return false;
    }

    dryRun = args.Any(a => string.Equals(a, "--dry-run", StringComparison.OrdinalIgnoreCase));

    if (string.Equals(args[1], "all", StringComparison.OrdinalIgnoreCase))
    {
        command = SyncCommand.All;
        return true;
    }

    if (string.Equals(args[1], "user", StringComparison.OrdinalIgnoreCase))
    {
        var idArg = args.FirstOrDefault(a =>
            !string.Equals(a, "sync", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(a, "user", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(a, "--dry-run", StringComparison.OrdinalIgnoreCase));

        if (idArg is null || !Guid.TryParse(idArg, out var parsed))
        {
            error = "sync user requires a valid Entra object ID (GUID).";
            return false;
        }

        command = SyncCommand.User;
        entraObjectId = parsed;
        return true;
    }

    error = "Unknown sync target. Use 'all' or 'user <guid>'.";
    return false;
}

static void PrintUsage()
{
    Console.WriteLine("""
        Entra ↔ Salto sync console sample

        Usage:
          sync all [--dry-run]              Full scan (Entra delta when available)
          sync user <entra-object-id> [--dry-run]

        Configuration: appsettings.json + user secrets + environment variables.
        See docs/entra-salto-sync-integration.md
        """);
}

internal enum SyncCommand
{
    All,
    User,
}

/// <summary>Marker type for user secrets lookup.</summary>
internal sealed partial class Program;