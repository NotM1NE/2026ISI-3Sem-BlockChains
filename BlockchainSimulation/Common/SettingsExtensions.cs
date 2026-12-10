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
                settings => settings.Difficulty is >= 1 and <= 64,
                "Simulation:Difficulty must be between 1 and 64.")
            .Validate(
                settings => settings.MaxTransactionPerBlock is >= 1 and <= 100,
                "Simulation:MaxTransactionPerBlock must be between 1 and 100.")
            .Validate(
                settings => settings.MaxMiningAttempts > 0,
                "Simulation:MaxMiningAttempts must be greater than 0.")
            .Validate(
                settings => settings.InitialCandidateAttempts > 0 &&
                    settings.InitialCandidateAttempts <= settings.MaxMiningAttempts,
                "Simulation:InitialCandidateAttempts must be positive and no greater than MaxMiningAttempts.")
            .Validate(
                settings => settings.CandidateBudgetMultiplier >= 2,
                "Simulation:CandidateBudgetMultiplier must be at least 2.")
            .Validate(
                settings => settings.DemoUserCount >= 2 && settings.UserCount >= 2,
                "Simulation:DemoUserCount and UserCount must each be at least 2.")
            .Validate(
                settings => settings.PaymentCount > 0 && settings.MaxPaymentAmount > 0,
                "Simulation:PaymentCount and MaxPaymentAmount must be greater than 0.")
            .Validate(
                settings => settings.MinInitialBalance > 0 &&
                    settings.MaxInitialBalance >= settings.MinInitialBalance &&
                    settings.DemoMaxInitialBalance >= settings.MinInitialBalance,
                "Simulation:MinInitialBalance must be positive and no greater than either maximum initial balance.")
            .ValidateOnStart();
    }
}
