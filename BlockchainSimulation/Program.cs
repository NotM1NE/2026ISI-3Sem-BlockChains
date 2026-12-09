using BlockchainSimulation.Common;
using BlockchainSimulation.Services;
using BlockchainSimulation.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace BlockchainSimulation;

public class Program
{
    static int Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory
        });

        builder.Services.AddSettings();
        builder.Services.AddSingleton<BlockchainService>();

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

        var blockchain = host.Services.GetRequiredService<BlockchainService>();
        ConsoleUi.Run(blockchain);
        return 0;
    }
}