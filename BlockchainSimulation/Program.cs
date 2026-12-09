using BlockchainSimulation.Common;
using BlockchainSimulation.Services;
using BlockchainSimulation.UI;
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

        ConsoleUi.Run();
        return 0;
    }
}