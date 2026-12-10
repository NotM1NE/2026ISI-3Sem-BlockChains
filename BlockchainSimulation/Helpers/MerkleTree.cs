using BlockchainSimulation.Models;

namespace BlockchainSimulation.Helpers;

internal static class MerkleTree
{
    internal static string CalculateRoot(IReadOnlyList<Payment> payments)
    {
        if (payments.Count == 0)
            throw new ArgumentException("Merkle tree requires at least one payment.", nameof(payments));

        var level = payments.Select(payment => Convert.FromHexString(payment.Id)).ToList();
        while (level.Count > 1)
        {
            var parents = new List<byte[]>((level.Count + 1) / 2);
            for (int index = 0; index < level.Count; index += 2)
            {
                byte[] left = level[index];
                byte[] right = index + 1 < level.Count ? level[index + 1] : left;
                byte[] children = new byte[left.Length + right.Length];
                left.CopyTo(children, 0);
                right.CopyTo(children, left.Length);
                parents.Add(Convert.FromHexString(Hashing.Compute(children)));
            }

            level = parents;
        }

        return Convert.ToHexString(level[0]);
    }
}
