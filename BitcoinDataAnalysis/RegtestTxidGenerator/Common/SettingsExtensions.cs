using Microsoft.Extensions.DependencyInjection;
using RegtestTxidGenerator.Models.Settings;

namespace RegtestTxidGenerator.Common;

internal static class SettingsExtensions
{
    internal static void AddSettings(this IServiceCollection services)
    {
        services.AddOptions<RegtestSettings>()
            .BindConfiguration("Regtest")
            .Validate(
                settings => Uri.TryCreate(settings.RpcEndpoint, UriKind.Absolute, out var endpoint) &&
                    endpoint.Scheme == "http" && endpoint.Host == "127.0.0.1" &&
                    endpoint.AbsolutePath == "/" && endpoint.UserInfo.Length == 0 &&
                    endpoint.Query.Length == 0 && endpoint.Fragment.Length == 0,
                "Regtest:RpcEndpoint must be a local HTTP address such as http://127.0.0.1:0.")
            .Validate(
                settings => settings.BlocksBeforePayment >= 101,
                "Regtest:BlocksBeforePayment must be at least 101 for the first mining reward to mature.")
            .Validate(
                settings => settings.PaymentAmountBtc > 0,
                "Regtest:PaymentAmountBtc must be greater than 0.")
            .Validate(
                settings => settings.FeeRateSatPerVByte > 0,
                "Regtest:FeeRateSatPerVByte must be greater than 0.")
            .ValidateOnStart();
    }
}
