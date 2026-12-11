using System;
using BlockchainSimulation.Models;

namespace BlockchainSimulation.Helpers;

public static class ConsoleUiHelper
{
    public static void ShowBlock(int height, MiningResult result)
    {
        Block block = result.Block ?? throw new ArgumentException("Expected a mined block.", nameof(result));
        Console.WriteLine($"Priimtas blokas #{height}");
        Console.WriteLine($"Patvirtinti mokejimai: {block.Transactions.Count}");
        Console.WriteLine($"prev_hash: {block.PreviousHash}");
        Console.WriteLine($"tx_root: {block.TransactionRoot}");
        Console.WriteLine($"hash: {block.Hash}");
        Console.WriteLine($"difficulty: {block.Difficulty}");
        Console.WriteLine($"nonce: {block.Nonce}");
        Console.WriteLine($"Kasimo bandymai: {result.Attempts}");
        Console.WriteLine(FormattableString.Invariant($"Kasimo laikas: {result.MiningTime.TotalMilliseconds:F3} ms"));
        Console.WriteLine($"Sprendima rado kandidatas #{result.WinnerNumber}.");
        ShowCandidates(result);
    }

    public static void ShowCandidates(MiningResult result)
    {
        foreach (MiningCandidate candidate in result.Candidates)
        {
            if (candidate.Attempts == 0)
                continue;

            Console.WriteLine(FormattableString.Invariant(
                $"Kandidatas #{candidate.Number}: {candidate.Block.Transactions.Count} mokejimu, {candidate.Attempts} bandymu, {candidate.MiningTime.TotalMilliseconds:F3} ms"));
        }
    }

    public static string GetStopMessage(string? reason)
    {
        return reason switch
        {
            MiningResult.EmptyPool => "Laukianciu mokejimu nera.",
            MiningResult.NoExecutablePayments => "Nera ivykdomu mokejimu.",
            MiningResult.AttemptLimitReached => "Pasiekta kasimo bandymu riba.",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown mining stop reason.")
        };
    }

    public static void ShowUsers(
        IReadOnlyList<User> users,
        IReadOnlyDictionary<string, List<Utxo>> utxos,
        bool showUtxos = false)
    {
        string header = $"\n{"Nr.",-5} {"Vardas",-12} {"ID",-10} {"Balansas",10}";
        Console.WriteLine(showUtxos ? $"{header} {"UTXO",6}  UTXO vertes" : header);

        for (int i = 0; i < users.Count; i++)
        {
            User user = users[i];
            var userUtxos = utxos[user.PublicKey];
            string row = $"{i + 1,-5} {user.Name,-12} {user.PublicKey,-10} {userUtxos.Sum(utxo => utxo.Value),10}";
            if (showUtxos)
            {
                string values = userUtxos.Count == 0 ? "-" : string.Join(", ", userUtxos.Select(utxo => utxo.Value));
                row += $" {userUtxos.Count,6}  {values}";
            }

            Console.WriteLine(row);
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
