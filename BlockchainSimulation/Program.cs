using BlockchainSimulation.Common;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace BlockchainSimulation;

public class Program
{
    static int Main(string[] args)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
        {
           ContentRootPath = AppContext.BaseDirectory 
        });

        builder.Services.AddSettings();

        using var host = builder.Build();

        try
        {
            host.Start();
        }
        catch(OptionsValidationException exception)
        {
            foreach(string error in exception.Failures)
                Console.Error.WriteLine(error);

            return 1;
        }

        return 0;
    }
}