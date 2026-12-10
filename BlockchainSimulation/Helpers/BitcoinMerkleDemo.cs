using System.Security.Cryptography;

namespace BlockchainSimulation.Helpers;

internal static class BitcoinMerkleDemo
{
    internal static int Run(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: --bitcoin-merkle <file-with-one-txid-per-line>");
            return 1;
        }

        try
        {
            Console.WriteLine(CalculateRoot(File.ReadLines(args[1])));
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    private static string CalculateRoot(IEnumerable<string> txids)
    {
        var level = new List<byte[]>();
        foreach (string txid in txids)
        {
            if (txid.Length != 64)
                throw new FormatException("Each txid must contain exactly 64 hexadecimal characters.");

            byte[] id = Convert.FromHexString(txid);
            Array.Reverse(id);
            level.Add(id);
        }

        if (level.Count == 0)
            throw new FormatException("A Bitcoin block requires at least one transaction.");

        var children = new byte[64];
        while (level.Count > 1)
        {
            var parents = new List<byte[]>();
            for (int index = 0; index < level.Count; index += 2)
            {
                byte[] left = level[index];
                byte[] right = index + 1 < level.Count ? level[index + 1] : left;

                left.CopyTo(children, 0);
                right.CopyTo(children, 32);
                parents.Add(SHA256.HashData(SHA256.HashData(children)));
            }

            level = parents;
        }

        byte[] root = level[0];
        Array.Reverse(root);
        return Convert.ToHexStringLower(root);
    }
}
