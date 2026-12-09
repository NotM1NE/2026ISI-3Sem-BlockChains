using System;
using BlockchainSimulation.Models;

namespace BlockchainSimulation.Helpers;

public static class ConsoleUiHelper
{
    public static void ShowUsers(
        IReadOnlyList<User> users,
        IReadOnlyDictionary<string, long> balances)
    {
        Console.WriteLine($"\n{"Nr.",-5} {"Vardas",-12} {"ID",-10} {"Balansas",10}");

        for (int i = 0; i < users.Count; i++)
        {
            User user = users[i];

            Console.WriteLine(
                $"{i + 1,-5} {user.Name,-12} {user.PublicKey,-10} {balances[user.PublicKey],10}");
        }
    }

    public static void ShowPendingPayments(IReadOnlyList<Payment> pendingPayments)
    {
        if (pendingPayments.Count == 0)
        {
            Console.WriteLine("Laukianciu mokejimu nera.");
            return;
        }

        Console.WriteLine($"\n{"Nr.",-5} {"Id.", -64} {"Siuntejas",-12} {"Gavejas",-12} {"Suma",10}");

        foreach (Payment payment in pendingPayments)
        {
            Console.WriteLine(
                $"{payment.Sequence,-5} {payment.Id, 30} {payment.Sender,-12} {payment.Receiver,-12} {payment.Amount,10}");
        }
    }

    public static User? SelectUser(IReadOnlyList<User> users, string prompt)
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
