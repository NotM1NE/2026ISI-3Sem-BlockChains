using System.Buffers;
using BlockchainSimulation.Models;

namespace BlockchainSimulation.Helpers;

internal static class MerkleTree
{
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

        if (count == 1)
            return Convert.ToHexString(level);

        var children = new byte[2 * Hashing.DigestBytes];
        while (count > 1)
        {
            int parent = 0;
            for (int index = 0; index < count; index += 2)
            {
                int right = Math.Min(index + 1, count - 1);
                Node(level, index).CopyTo(children);
                Node(level, right).CopyTo(children.AsSpan(Hashing.DigestBytes));
                // Both children have been copied, so their parent can reuse space in the level.
                Hashing.ComputeBytes(children, Node(level, parent));
                parent++;
            }

            count = parent;
        }

        return Convert.ToHexString(Node(level, 0));
    }

    private static Span<byte> Node(byte[] level, int index)
    {
        return level.AsSpan(index * Hashing.DigestBytes, Hashing.DigestBytes);
    }
}
