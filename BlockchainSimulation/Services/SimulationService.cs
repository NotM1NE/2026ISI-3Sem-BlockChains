using System.Diagnostics;
using System.Text.Json;
using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;
using BlockchainSimulation.Models.Settings;
using Microsoft.Extensions.Options;

namespace BlockchainSimulation.Services;

public class SimulationService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly BlockchainService _blockchain;
    private readonly SimulationSettings _settings;

    public SimulationService(BlockchainService blockchain, IOptions<SimulationSettings> options)
    {
        _blockchain = blockchain;
        _settings = options.Value;
    }

    public void Run()
    {
        var timer = Stopwatch.StartNew();
        var random = new Random(_settings.Seed);
        var users = UserGenerator.Generate(
            _settings.UserCount, random, _settings.MinInitialBalance, _settings.MaxInitialBalance);
        var balances = users.ToDictionary(user => user.PublicKey, user => user.InitialBalance);
        long initialFunds = balances.Values.Sum();
        var pendingPayments = TransactionService.Generate(users, _settings.PaymentCount, _settings.MaxPaymentAmount, random);
        int generated = pendingPayments.Count;

        string outputDirectory = Path.Combine("results", "simulation");
        Directory.CreateDirectory(outputDirectory);
        WriteJson(outputDirectory, "initial-accounts.json", users);
        WriteJson(outputDirectory, "generated-payments.json", pendingPayments);

        var chain = new List<Block> { _blockchain.CreateGenesis() };
        MiningResult result;
        while (true)
        {
            result = _blockchain.MineNextBlock(chain, pendingPayments, balances, random);
            if (result.Block is null)
                break;

            ConsoleUiHelper.ShowBlock(chain.Count - 1, result);
        }

        int included = chain.Sum(block => block.Transactions.Count);
        // Generated payments enter the pool with valid accounts, amounts and unique sequence numbers.
        const int rejected = 0;
        long finalFunds = balances.Values.Sum();
        if (initialFunds != finalFunds || balances.Values.Any(balance => balance < 0))
            throw new InvalidOperationException("The simulation produced inconsistent balances.");
        if (included + rejected + pendingPayments.Count != generated)
            throw new InvalidOperationException("The simulation produced inconsistent payment totals.");

        var remaining = pendingPayments.Select(payment => new PendingPaymentReport
        {
            Payment = payment,
            Reason = balances[payment.Sender] < payment.Amount
                ? "Nepakanka lesu."
                : ConsoleUiHelper.GetStopMessage(result.StopReason)
        });
        WriteJson(outputDirectory, "remaining-payments.json", remaining);
        timer.Stop();

        Console.WriteLine();
        Console.WriteLine("Simuliacijos suvestine");
        Console.WriteLine($"Sugeneruoti mokejimai: {generated}");
        Console.WriteLine($"Itraukti mokejimai: {included}");
        Console.WriteLine($"Atmesti mokejimai: {rejected}");
        Console.WriteLine($"Like mokejimai: {pendingPayments.Count}");
        Console.WriteLine($"Iskasti blokai: {chain.Count - 1}");
        Console.WriteLine($"Pradine lesu suma: {initialFunds}");
        Console.WriteLine($"Galutine lesu suma: {finalFunds}");
        Console.WriteLine(FormattableString.Invariant($"Bendra trukme: {timer.Elapsed.TotalSeconds:F3} s"));
        Console.WriteLine($"Sustojimo priezastis: {ConsoleUiHelper.GetStopMessage(result.StopReason)}");
        Console.WriteLine($"JSON failu katalogas: {outputDirectory}");
    }

    private static void WriteJson<T>(string directory, string fileName, T value)
    {
        using var stream = File.Create(Path.Combine(directory, fileName));
        JsonSerializer.Serialize(stream, value, JsonOptions);
    }

    private class PendingPaymentReport
    {
        public Payment Payment { get; set; } = new();
        public string Reason { get; set; } = string.Empty;
    }
}
