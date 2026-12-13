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
        var level = new List<byte>();
        foreach (string txid in txids)
        {
            if (txid.Length != Hashing.DigestBytes * 2)
                throw new FormatException("Each txid must contain exactly 64 hexadecimal characters.");

            byte[] id = Convert.FromHexString(txid);
            Array.Reverse(id);
            level.AddRange(id);
        }

        if (level.Count == 0)
            throw new FormatException("A Bitcoin block requires at least one transaction.");

        Span<byte> root = MerkleTree.Reduce(level.ToArray(), HashPair);
        root.Reverse();
        return Convert.ToHexStringLower(root);
    }

    private static void HashPair(byte[] children, Span<byte> destination)
    {
        Span<byte> firstHash = stackalloc byte[Hashing.DigestBytes];
        SHA256.HashData(children, firstHash);
        SHA256.HashData(firstHash, destination);
    }
}
