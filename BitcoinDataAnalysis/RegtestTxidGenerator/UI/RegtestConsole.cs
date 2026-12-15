using RegtestTxidGenerator.Models;
using RegtestTxidGenerator.Services;

namespace RegtestTxidGenerator.UI;

internal static class RegtestConsole
{
    internal static async Task RunAsync(RegtestLab lab, RegtestPayment payment, decimal paymentAmount)
    {
        int tipHeight = payment.Block.Height;
        string paymentLabel = $"bandomasis {paymentAmount} BTC mokėjimas";
        Console.WriteLine($"Regtest paruoštas. Patvirtintas {paymentLabel} bloke #{tipHeight}.");
        Console.WriteLine($"Mokėjimo ID: {payment.TransactionId}");
        ShowPaymentStatus("Prieš kasimą", payment.Before);
        ShowPaymentStatus("Po kasimo", payment.After);
        Console.WriteLine($"Laboratorijos ataskaita: {payment.ReportPath}");

        while (true)
        {
            Console.Write($"Įrašyk bloko aukštį (0–{tipHeight}, q = baigti): ");
            string? choice = Console.ReadLine()?.Trim();
            if (choice is null || choice.Equals("q", StringComparison.OrdinalIgnoreCase))
                return;

            if (!int.TryParse(choice, out int height) || height < 0 || height > tipHeight)
            {
                Console.WriteLine($"Įrašyk skaičių nuo 0 iki {tipHeight}.");
                continue;
            }

            var block = await lab.GetBlockAsync(height);
            ShowBlock(block, payment.TransactionId, paymentLabel);
            string path = await lab.ExportBlockAsync(block, payment);
            Console.WriteLine($"Išsaugotas JSON: {path}\n");
        }
    }

    private static void ShowPaymentStatus(string label, PaymentStatus status)
    {
        string inMempool = status.InMempool ? "taip" : "ne";
        Console.WriteLine($"{label}: patvirtinimų {status.Confirmations}, mempool: {inMempool}");
    }

    private static void ShowBlock(RegtestBlock block, string paymentId, string paymentLabel)
    {
        Console.WriteLine($"\nBlokas #{block.Height}");
        Console.WriteLine($"Bloko hash: {block.Hash}");
        Console.WriteLine($"Merkle šaknis: {block.MerkleRoot}");
        Console.WriteLine($"Transakcijų ID ({block.TransactionIds.Count}):");

        for (int position = 0; position < block.TransactionIds.Count; position++)
        {
            string txid = block.TransactionIds[position];
            string label = position == 0 ? "coinbase (kasimo atlygis)" : "transakcija";
            if (txid == paymentId)
                label = paymentLabel;

            Console.WriteLine($"  {position + 1}. {label}: {txid}");
        }
    }
}
