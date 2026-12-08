using BlockchainSimulation.Models.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace BlockchainSimulation.Common;

public static class SettingsExtensions
{
    public static void AddSettings(this IServiceCollection services)
    {
        services.AddOptions<SimulationSettings>()
            .BindConfiguration("Simulation")
            .Validate(
                settings => settings.Difficulty > 0,
                "Simulation:Difficulty must be greater than 0.")
            .Validate(
                settings => settings.MaxTransactionPerBlock is >= 1 and <= 100,
                "Simulation:MaxTransactionPerBlock must be between 1 and 100.")
            .Validate(
                settings => settings.MaxMiningAttempts > 0,
                "Simulation:MaxMiningAttempts must be greater than 0.")
            .ValidateOnStart();
    }
}
