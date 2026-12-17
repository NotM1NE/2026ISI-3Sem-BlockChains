using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RegtestTxidGenerator.Common;
using RegtestTxidGenerator.Models.Settings;
using RegtestTxidGenerator.Services;
using RegtestTxidGenerator.UI;

namespace RegtestTxidGenerator;

public static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("Usage: RegtestTxidGenerator <Bitcoin Core bin folder>");
            return 1;
        }

        try
        {
            var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
            {
                ContentRootPath = AppContext.BaseDirectory
            });
            builder.Logging.ClearProviders();
            builder.Services.AddSettings();

            using var host = builder.Build();
            await host.StartAsync();
            var settings = host.Services.GetRequiredService<IOptions<RegtestSettings>>().Value;

            await using var node = await BitcoinCoreNode.StartAsync(args[0], new Uri(settings.RpcEndpoint).Port);
            var lab = new RegtestLab(node, settings);
            var demo = await lab.PrepareAsync();
            await RegtestConsole.RunAsync(lab, demo.Height, demo.PaymentId, settings.PaymentAmountBtc);
            return 0;
        }
        catch (OptionsValidationException error)
        {
            foreach (string failure in error.Failures)
                Console.Error.WriteLine(failure);

            return 1;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }
}
