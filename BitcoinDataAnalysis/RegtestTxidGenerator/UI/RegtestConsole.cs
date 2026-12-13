using RegtestTxidGenerator.Models;
using RegtestTxidGenerator.Services;

namespace RegtestTxidGenerator.UI;

internal static class RegtestConsole
{
    internal static async Task RunAsync(RegtestLab lab, int tipHeight, string paymentId, decimal paymentAmount)
    {
        string paymentLabel = $"bandomasis {paymentAmount} BTC mokėjimas";
        Console.WriteLine($"Regtest paruoštas. Patvirtintas {paymentLabel} bloke #{tipHeight}.");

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
            ShowBlock(block, paymentId, paymentLabel);
            string path = await lab.ExportBlockAsync(block);
            Console.WriteLine($"Išsaugotas JSON: {path}\n");
        }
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
