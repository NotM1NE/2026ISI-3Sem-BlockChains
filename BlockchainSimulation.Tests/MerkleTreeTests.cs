using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;
using BlockchainSimulation.Services;
using Xunit;

namespace BlockchainSimulation.Tests;

public class MerkleTreeTests
{
    private static readonly Payment[] Leaves = Enumerable.Range(1, 5)
        .Select(sequence => TransactionService.Create("a1", "b2", sequence * 10, sequence))
        .ToArray();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void CalculatesRootFromOrderedDecodedIds(int count)
    {
        string[] ids = Leaves.Select(payment => payment.Id).ToArray();
        string pair12 = Parent(ids[0], ids[1]);
        string pair34 = Parent(ids[2], ids[3]);
        string pair55 = Parent(ids[4], ids[4]);
        string expected = count switch
        {
            1 => ids[0],
            2 => pair12,
            3 => Parent(pair12, Parent(ids[2], ids[2])),
            5 => Parent(Parent(pair12, pair34), Parent(pair55, pair55)),
            _ => throw new ArgumentOutOfRangeException(nameof(count))
        };

        Assert.Equal(expected, MerkleTree.CalculateRoot(Leaves[..count]));
    }

    [Fact]
    public void RecomputedPaymentIdAndChangedOrderChangeRoot()
    {
        string original = MerkleTree.CalculateRoot(Leaves[..3]);
        Payment updated = TransactionService.Create("a1", "b2", 99, 2);

        Assert.NotEqual(original, MerkleTree.CalculateRoot([Leaves[0], updated, Leaves[2]]));
        Assert.NotEqual(original, MerkleTree.CalculateRoot([Leaves[1], Leaves[0], Leaves[2]]));
    }

    [Fact]
    public void EmptyTreeIsRejected()
    {
        Assert.Throws<ArgumentException>(() => MerkleTree.CalculateRoot([]));
    }

    [Theory]
    [InlineData("AB")]
    [InlineData("G")]
    [InlineData("000000000000000000000000000000000000000000000000000000000000000G")]
    public void RejectsWrongLengthOrNonHexLeaf(string id)
    {
        Assert.Throws<FormatException>(() => MerkleTree.CalculateRoot([new Payment { Id = id }]));
    }

    private static string Parent(string left, string right)
    {
        return Hashing.Compute(Convert.FromHexString(left + right));
    }
}
