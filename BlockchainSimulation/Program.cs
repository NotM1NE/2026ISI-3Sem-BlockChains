using BlockchainSimulation.Common;
using BlockchainSimulation.Models.Settings;
using BlockchainSimulation.Services;
using BlockchainSimulation.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BlockchainSimulation;

public class Program
{
    static int Main(string[] args)
    {
        if (args.Contains("--compare-mining", StringComparer.Ordinal))
        {
            MiningComparison.Run();
            return 0;
        }

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory
        });

        builder.Logging.ClearProviders();
        builder.Services.AddSettings();
        builder.Services.AddSingleton<BlockchainService>();
        builder.Services.AddSingleton<SimulationService>();

        using var host = builder.Build();

        try
        {
            host.Start();
        }
        catch (OptionsValidationException exception)
        {
            foreach (string error in exception.Failures)
                Console.Error.WriteLine(error);

            return 1;
        }

        if (args.Contains("--simulate", StringComparer.Ordinal))
        {
            host.Services.GetRequiredService<SimulationService>().Run();
        }
        else
        {
            var blockchain = host.Services.GetRequiredService<BlockchainService>();
            var settings = host.Services.GetRequiredService<IOptions<SimulationSettings>>().Value;
            ConsoleUi.Run(blockchain, settings);
        }

        return 0;
    }
}