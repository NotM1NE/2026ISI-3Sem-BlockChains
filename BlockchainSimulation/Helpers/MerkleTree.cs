using System.Buffers;
using BlockchainSimulation.Models;

namespace BlockchainSimulation.Helpers;

internal static class MerkleTree
{
    internal delegate void HashPair(byte[] children, Span<byte> destination);

    internal static string CalculateRoot(IReadOnlyList<Payment> payments)
    {
        if (payments.Count == 0)
            throw new ArgumentException("Merkle tree requires at least one payment.", nameof(payments));

        int count = payments.Count;
        var level = new byte[checked(count * Hashing.DigestBytes)];
        for (int index = 0; index < count; index++)
        {
            string id = payments[index].Id;
            Span<byte> leaf = Node(level, index);
            if (id.Length != leaf.Length * 2 ||
                Convert.FromHexString(id, leaf, out _, out _) != OperationStatus.Done)
            {
                throw new FormatException("Merkle leaves must be 32-byte hexadecimal payment IDs.");
            }
        }

        return Convert.ToHexString(Reduce(level, Hashing.ComputeBytes));
    }

    internal static Span<byte> Reduce(byte[] level, HashPair hashPair)
    {
        int count = level.Length / Hashing.DigestBytes;
        if (count == 1)
            return Node(level, 0);

        var children = new byte[2 * Hashing.DigestBytes];
        while (count > 1)
        {
            int parent = 0;
            for (int index = 0; index < count; index += 2)
            {
                var left = Node(level, index);
                var right = left;

                if (index + 1 < count)
                {
                    right = Node(level, index + 1);
                }

                left.CopyTo(children);
                right.CopyTo(children.AsSpan(Hashing.DigestBytes));

                // The parent can reuse space in the level once both children have been copied.
                hashPair(children, Node(level, parent));
                parent++;
            }

            count = parent;
        }

        return Node(level, 0);
    }

    private static Span<byte> Node(byte[] level, int index)
    {
        return level.AsSpan(index * Hashing.DigestBytes, Hashing.DigestBytes);
    }
}
