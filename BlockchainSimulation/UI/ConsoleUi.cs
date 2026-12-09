using System.Text;
using BlockchainSimulation.Models;
using BlockchainSimulation.Services;

namespace BlockchainSimulation.UI;

public static class ConsoleUi
{
    public static void Run()
    {
        var users = UserGenerator.Generate(5, new Random(42));
        var balances = users.ToDictionary(user => user.PublicKey, user => user.InitialBalance);

        bool debug = false;

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Bloku grandines simuliacija ===");
            Console.WriteLine("1. Rodyti patvirtintus balansus");
            Console.WriteLine("2. Isbandyti mokejima");
            Console.WriteLine($"3. DEBUG rezimas ({(debug ? "ijungtas" : "isjungtas")})");
            Console.WriteLine("0. Iseiti");
            Console.Write("Pasirinkimas: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1":
                    Console.WriteLine($"\n{"Nr.",-5} {"Vardas",-12} {"ID",-10} {"Balansas",10}");

                    for (int i = 0; i < users.Count; i++)
                    {
                        var user = users[i];
                        Console.WriteLine(
                            $"{i + 1,-5} {user.Name,-12} {user.PublicKey,-10} {balances[user.PublicKey],10}");
                    }

                    break;

                case "2":
                    PreviewPayment(users, balances, debug);
                    break;

                case "3":
                    debug = !debug;
                    Console.WriteLine(debug ? "DEBUG ijungtas." : "DEBUG isjungtas.");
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

    private static void PreviewPayment(
        IReadOnlyList<User> users,
        Dictionary<string, long> balances,
        bool debug)
    {
        Console.WriteLine("\nPasirink mokejimo dalyvius:");

        for (int i = 0; i < users.Count; i++)
        {
            User user = users[i];
            Console.WriteLine($"{i + 1}. {user.Name} ({user.PublicKey})");
        }

        User? sender = SelectUser(users, "Siuntejo numeris: ");
        if (sender is null)
            return;

        User? receiver = SelectUser(users, "Gavejo numeris: ");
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

        var payment = TransactionService.Create(sender.PublicKey, receiver.PublicKey, amount, 1);
        var preview = new Dictionary<string, long>(balances);

        if (debug)
        {
            Console.WriteLine($"Maisos ivestis: {TransactionService.GetHashInput(payment)}");
            Console.WriteLine($"Mokejimo ID:    {payment.Id}");
        }

        if (!TransactionService.TryApply(payment, preview))
        {
            Console.WriteLine("Mokejimas negalimas. Nepakanka siuntejo lesu.");
            return;
        }

        Console.WriteLine("\nMokejimo perziura");
        Console.WriteLine($"{sender.Name}: {balances[sender.PublicKey]} -> {preview[sender.PublicKey]}");
        Console.WriteLine($"{receiver.Name}: {balances[receiver.PublicKey]} -> {preview[receiver.PublicKey]}");
        Console.WriteLine("Patvirtinti balansai liko tokie patys.");
    }

    private static User? SelectUser(IReadOnlyList<User> users, string prompt)
    {
        Console.Write(prompt);

        if (int.TryParse(Console.ReadLine(), out int number) &&
            number >= 1 && number <= users.Count)
        {
            return users[number - 1];
        }

        Console.WriteLine("Neteisingas vartotojo numeris.");
        return null;
    }
}