using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;
using BlockchainSimulation.Models.Settings;
using BlockchainSimulation.Services;

namespace BlockchainSimulation.UI;

public static class ConsoleUi
{
    public static void Run(BlockchainService blockchain, SimulationSettings settings)
    {
        var random = new Random(settings.Seed);
        var users = UserGenerator.Generate(
            settings.DemoUserCount, random, settings.MinInitialBalance, settings.DemoMaxInitialBalance,
            splitInitialFunds: true);
        var balances = users.ToDictionary(user => user.PublicKey, user => user.Utxos);
        var pendingPayments = new List<Payment>();
        var chain = new List<Block> { blockchain.CreateGenesis() };

        int nextSequence = 1;
        bool debug = false;

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Bloku grandines simuliacija ===");
            Console.WriteLine("1. Rodyti patvirtintus balansus");
            Console.WriteLine("2. Prideti mokejima");
            Console.WriteLine($"3. DEBUG rezimas ({(debug ? "ijungtas" : "isjungtas")})");
            Console.WriteLine($"4. Rodyti laukiancius mokejimus ({pendingPayments.Count})");
            Console.WriteLine("5. Iskasti bloka ir patvirtinti mokejimus");
            Console.WriteLine("0. Iseiti");
            Console.Write("Pasirinkimas: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1":
                    ConsoleUiHelper.ShowUsers(users, balances, showUtxos: true);
                    break;

                case "2":
                    AddPayment(users, balances, pendingPayments, chain, debug, nextSequence);
                    nextSequence++;

                    break;

                case "3":
                    debug = !debug;
                    Console.WriteLine(debug ? "DEBUG ijungtas." : "DEBUG isjungtas.");
                    break;

                case "4":
                    ConsoleUiHelper.ShowPendingPayments(pendingPayments);
                    break;

                case "5":
                    var result = blockchain.MineNextBlock(chain, pendingPayments, balances, random);
                    if (result.Block is null)
                    {
                        ConsoleUiHelper.ShowCandidates(result);
                        Console.WriteLine(ConsoleUiHelper.GetStopMessage(result.StopReason));
                    }
                    else
                        ConsoleUiHelper.ShowBlock(chain.Count - 1, result);
                    break;

                case "0":
                case null:
                    return;

                default:
                    Console.WriteLine("Tokio pasirinkimo nera.");
                    break;
            }
        }
    }

    private static void AddPayment(
        IReadOnlyList<User> users,
        Dictionary<string, List<Utxo>> balances,
        List<Payment> pendingPayments,
        IReadOnlyList<Block> chain,
        bool debug,
        int sequence)
    {
        ConsoleUiHelper.ShowUsers(users, balances);

        User? sender = ConsoleUiHelper.SelectUser(users, "Siuntejo numeris: ");
        if (sender is null)
            return;

        User? receiver = ConsoleUiHelper.SelectUser(users, "Gavejo numeris: ");
        if (receiver is null)
            return;

        if (sender.PublicKey == receiver.PublicKey)
        {
            Console.WriteLine("Pasirink skirtingus vartotojus.");
            return;
        }

        Console.Write($"Suma ({sender.Name} turi {balances[sender.PublicKey].Sum(utxo => utxo.Value)}): ");

        if (!long.TryParse(Console.ReadLine(), out long amount) || amount <= 0)
        {
            Console.WriteLine("Ivesk teigiama sveikaji skaiciu.");
            return;
        }

        var payment = TransactionService.Create(
            sender.PublicKey, receiver.PublicKey, amount, sequence);

        if (debug)
        {
            Console.WriteLine("[DEBUG] Laukai: siuntejo ID | gavejo ID | suma | eiles numeris | ivestys | kilmes");
            Console.WriteLine($"[DEBUG] Maisos ivestis: {TransactionService.GetHashInput(payment)}");
            Console.WriteLine("[DEBUG] Ivestis paverciama UTF-8 baitais ir perduodama 1 darbo maisos funkcijai.");
            Console.WriteLine($"[DEBUG] Gautas mokejimo ID: {payment.Id}");
        }

        if (TransactionService.GetPaymentDataError(payment, balances) is not null ||
            !TransactionService.HasValidId(payment))
        {
            Console.WriteLine("Mokejimas atmestas: neteisingi duomenys arba ID.");
            return;
        }

        var knownPayments = pendingPayments.Concat(chain.SelectMany(block => block.Transactions));
        if (knownPayments.Any(known => known.Id == payment.Id || known.Sequence == payment.Sequence))
        {
            Console.WriteLine("Mokejimas atmestas: ID arba eiles numeris jau panaudotas.");
            return;
        }

        var preview = balances.ToDictionary(entry => entry.Key, entry => entry.Value.ToList());

        pendingPayments.Add(payment);
        Console.WriteLine($"\nMokejimas #{payment.Sequence} pridetas i laukianciu sarasa.");

        var prepared = TransactionService.Prepare(payment, preview);
        if (prepared is null || !TransactionService.TryApply(prepared, preview))
        {
            Console.WriteLine("Mokejimas kol kas neivykdomas pagal patvirtintus balansus.");
            return;
        }

        Console.WriteLine("Galimi balansai po sio mokejimo:");
        Console.WriteLine($"{sender.Name}: {balances[sender.PublicKey].Sum(utxo => utxo.Value)} -> {preview[sender.PublicKey].Sum(utxo => utxo.Value)}");
        Console.WriteLine($"{receiver.Name}: {balances[receiver.PublicKey].Sum(utxo => utxo.Value)} -> {preview[receiver.PublicKey].Sum(utxo => utxo.Value)}");
    }
}
