using BlockchainSimulation.Models;

namespace BlockchainSimulation.Helpers;

internal static class MerkleTree
{
    internal static string CalculateRoot(IReadOnlyList<Payment> payments)
    {
        if (payments.Count == 0)
            throw new ArgumentException("Merkle tree requires at least one payment.", nameof(payments));

        var level = payments.Select(payment => Convert.FromHexString(payment.Id)).ToList();  //32 baitai
        while (level.Count > 1)
        {
            var parents = new List<byte[]>();

            for (int i = 0; i < level.Count; i += 2)
            {
                byte[] left = level[i];
                byte[] right = left; // Jei kaimyno nera poruosim su tuo paciu.

                if (i + 1 < level.Count)
                {
                    right = level[i + 1];
                }

                var pair = new byte[left.Length + right.Length];
                left.CopyTo(pair, 0);
                right.CopyTo(pair, left.Length);

                string parentHash = Hashing.Compute(pair);
                parents.Add(Convert.FromHexString(parentHash));
            }

            level = parents;
        }

        return Convert.ToHexString(level[0]);
    }
}
