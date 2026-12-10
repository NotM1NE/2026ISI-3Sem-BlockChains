using System.Buffers.Binary;
using Blockchain.Services;

namespace BlockchainSimulation.Helpers;

public static class Hashing
{
    internal const int DigestBytes = 32;

    public static string Compute(byte[] input)
    {
        Span<byte> digest = stackalloc byte[DigestBytes];
        ComputeBytes(input, digest);
        return Convert.ToHexString(digest);
    }

    internal static void ComputeBytes(byte[] input, Span<byte> destination)
    {
        uint[] hash = InputDistributorService.Compute(input);
        for (int index = 0; index < hash.Length; index++)
            BinaryPrimitives.WriteUInt32BigEndian(destination[(index * sizeof(uint))..], hash[index]);
    }
}
