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
        var users = UserGenerator.Generate(_settings.UserCount, random, _settings.MinInitialBalance, _settings.MaxInitialBalance);
        var balances = users.ToDictionary(user => user.PublicKey, user => user.Utxos);
        long initialFunds = balances.Values.SelectMany(utxos => utxos).Sum(utxo => utxo.Value);

        var generatedPayments = TransactionService.Generate(users, _settings.PaymentCount, _settings.MaxPaymentAmount, random);
        var rejectedPayments = new List<PendingPaymentReport>();
        var pendingPayments = CreatePaymentPool(generatedPayments, balances, rejectedPayments);

        string outputDirectory = Path.Combine("results", "simulation");
        Directory.CreateDirectory(outputDirectory);
        WriteJson(outputDirectory, "initial-accounts.json", users);
        WriteJson(outputDirectory, "generated-payments.json", generatedPayments);
        WriteJson(outputDirectory, "rejected-payments.json", rejectedPayments);

        var chain = new List<Block> { _blockchain.CreateGenesis() };
        var result = MineBlocks(chain, pendingPayments, balances, random);

        int generated = generatedPayments.Count;
        int included = chain.Sum(block => block.Transactions.Count);
        int rejected = rejectedPayments.Count;
        long finalFunds = balances.Values.SelectMany(utxos => utxos).Sum(utxo => utxo.Value);
        if (initialFunds != finalFunds || balances.Values.SelectMany(utxos => utxos).Any(utxo => utxo.Value <= 0))
            throw new InvalidOperationException("The simulation produced inconsistent balances.");

        if (included + rejected + pendingPayments.Count != generated)
            throw new InvalidOperationException("The simulation produced inconsistent payment totals.");

        var remaining = pendingPayments.Select(payment => new PendingPaymentReport
        {
            Payment = payment,
            Reason = balances[payment.Sender].Sum(utxo => utxo.Value) < payment.Amount
                ? "Nepakanka lesu."
                : ConsoleUiHelper.GetStopMessage(result.StopReason)
        });
        WriteJson(outputDirectory, "remaining-payments.json", remaining);
        timer.Stop();

        Console.WriteLine();
        Console.WriteLine("Simuliacijos suvestine");
        Console.WriteLine($"Sugeneruotos saskaitos: {users.Count}");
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

    private static List<Payment> CreatePaymentPool(
        IReadOnlyList<Payment> generatedPayments,
        IReadOnlyDictionary<string, List<Utxo>> balances,
        List<PendingPaymentReport> rejectedPayments)
    {
        var pendingPayments = new List<Payment>(generatedPayments.Count);
        var ids = new HashSet<string>();
        var sequences = new HashSet<int>();

        foreach (var payment in generatedPayments)
        {
            string? rejectionReason = null;

            if (TransactionService.GetPaymentDataError(payment, balances) is not null ||
                !TransactionService.HasValidId(payment))
            {
                rejectionReason = "Neteisingi mokejimo duomenys arba ID.";
            }
            else if (ids.Contains(payment.Id) || sequences.Contains(payment.Sequence))
            {
                rejectionReason = "ID arba eiles numeris jau panaudotas.";
            }

            if (rejectionReason is not null)
            {
                rejectedPayments.Add(new PendingPaymentReport
                {
                    Payment = payment,
                    Reason = rejectionReason
                });

                continue;
            }

            ids.Add(payment.Id);
            sequences.Add(payment.Sequence);
            pendingPayments.Add(payment);
        }

        return pendingPayments;
    }

    private MiningResult MineBlocks(
        List<Block> chain,
        List<Payment> pendingPayments,
        Dictionary<string, List<Utxo>> balances,
        Random random)
    {
        while (true)
        {
            var result = _blockchain.MineNextBlock(chain, pendingPayments, balances, random);

            if (result.Block is null)
            {
                ConsoleUiHelper.ShowCandidates(result);
                return result;
            }

            ConsoleUiHelper.ShowBlock(chain.Count - 1, result);
        }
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
