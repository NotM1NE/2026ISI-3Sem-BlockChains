using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;
using BlockchainSimulation.Services;

namespace BlockchainSimulation.UI;

public static class ConsoleUi
{
    public static void Run(BlockchainService blockchain)
    {
        var random = new Random(42);
        var users = UserGenerator.Generate(5, random);
        var balances = users.ToDictionary(user => user.PublicKey, user => user.InitialBalance);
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
                    ConsoleUiHelper.ShowUsers(users, balances);
                    break;

                case "2":
                    AddPayment(users, balances, pendingPayments, debug, nextSequence);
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
                    {
                        if (pendingPayments.Count == 0)
                        {
                            Console.WriteLine("Laukianciu mokejimu nera.");
                            break;
                        }

                        Block? block = blockchain.MineNextBlock(chain, pendingPayments, balances, random);

                        if (block is null)
                        {
                            Console.WriteLine("Blokas neiskastas. Nera tinkamu mokejimu arba pasiekta bandymu riba.");
                            break;
                        }

                        Console.WriteLine($"Priimtas blokas #{chain.Count - 1}");
                        Console.WriteLine($"Patvirtinti mokejimai: {block.Transactions.Count}");
                        Console.WriteLine($"Bloko maisa: {block.Hash}");
                        Console.WriteLine($"Nonce: {block.Nonce}");

                        if (debug)
                        {
                            Console.WriteLine($"Ankstesnio bloko maisa: {block.PreviousHash}");
                            Console.WriteLine($"Mokejimu saknis:        {block.TransactionRoot}");
                            Console.WriteLine($"Kasimo bandymai:        {block.Nonce + 1}");
                        }

                        break;
                    }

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
        Dictionary<string, long> balances,
        List<Payment> pendingPayments,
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

        Console.Write($"Suma ({sender.Name} turi {balances[sender.PublicKey]}): ");

        if (!long.TryParse(Console.ReadLine(), out long amount) || amount <= 0)
        {
            Console.WriteLine("Ivesk teigiama sveikaji skaiciu.");
            return;
        }

        var payment = TransactionService.Create(
            sender.PublicKey, receiver.PublicKey, amount, sequence);

        if (debug)
        {
            Console.WriteLine($"Maisos ivestis: {TransactionService.GetHashInput(payment)}");
            Console.WriteLine($"Mokejimo ID:    {payment.Id}");
        }

        var preview = new Dictionary<string, long>(balances);

        if (!TransactionService.TryApply(payment, preview))
        {
            Console.WriteLine("Mokejimo pritaikyti nepavyko.");
            return;
        }

        pendingPayments.Add(payment);

        Console.WriteLine($"\nMokejimas #{payment.Sequence} pridetas i laukianciu sarasa.");
        Console.WriteLine("Galimi balansai po sio mokejimo:");
        Console.WriteLine($"{sender.Name}: {balances[sender.PublicKey]} -> {preview[sender.PublicKey]}");
        Console.WriteLine($"{receiver.Name}: {balances[receiver.PublicKey]} -> {preview[receiver.PublicKey]}");
    }
}