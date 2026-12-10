using System.Globalization;
using System.Text;
using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;
using Xunit;

namespace BlockchainSimulation.Tests;

public class MiningHeaderTests
{
    [Fact]
    public void ReusedMiningHeaderMatchesCanonicalUtf8AcrossNonceLengths()
    {
        var block = new Block
        {
            PreviousHash = new string('A', 64),
            TransactionRoot = new string('B', 64),
            Timestamp = 1234567890,
            Difficulty = 12
        };
        var miningHeader = new MiningHeader(block);

        foreach (long nonce in new long[] { 0, 9, 10, 99, 100, int.MaxValue, long.MaxValue, 4, 101 })
        {
            block.Nonce = nonce;
            string header = FormattableString.Invariant(
                $"{block.PreviousHash}|1234567890|2|{block.TransactionRoot}|{nonce}|12");
            string expected = Hashing.Compute(Encoding.UTF8.GetBytes(header));

            Assert.Equal(expected, MiningHeader.CalculateHash(block));
            Assert.Equal(expected, miningHeader.CalculateMiningHash(nonce));
        }
    }

    [Fact]
    public void HashWrapperPreservesFirstAssignmentHexWordOrder()
    {
        byte[] input = Encoding.UTF8.GetBytes("Merkle ir nonce");
        uint[] words = global::Blockchain.Services.InputDistributorService.Compute(input);
        string expected = string.Concat(words.Select(word => word.ToString("X8", CultureInfo.InvariantCulture)));
        Assert.Equal(expected, Hashing.Compute(input));
    }
}
