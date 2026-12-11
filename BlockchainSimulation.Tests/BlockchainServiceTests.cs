using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;
using BlockchainSimulation.Models.Settings;
using BlockchainSimulation.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace BlockchainSimulation.Tests;

public class BlockchainServiceTests
{
    [Fact]
    public void CreatesFixedEmptyGenesis()
    {
        var fixture = new Fixture();
        Block genesis = fixture.Chain[0];

        Assert.Empty(genesis.Transactions);
        Assert.Equal(new string('0', 64), genesis.PreviousHash);
        Assert.Equal(Hashing.Compute([]), genesis.TransactionRoot);
        Assert.Equal(Block.FormatVersion, genesis.Version);
        Assert.Equal(0, genesis.Timestamp);
        Assert.Equal(BlockchainService.CalculateBlockHash(genesis), genesis.Hash);
        Assert.Equal(genesis.Hash, fixture.Service.CreateGenesis().Hash);
    }

    [Fact]
    public void MinesValidPaymentInPartialLastBlockAndConservesFunds()
    {
        var fixture = new Fixture(blockSize: 2);
        Payment first = fixture.Queue("a1", "b2", 20, 1);
        Payment second = fixture.Queue("a1", "b2", 30, 2);
        Payment third = fixture.Queue("a1", "b2", 40, 3);
        var random = new Random(42);

        var firstResult = fixture.Service.MineNextBlock(fixture.Chain, fixture.Pool, fixture.Balances, random);
        var lastResult = fixture.Service.MineNextBlock(fixture.Chain, fixture.Pool, fixture.Balances, random);
        var stop = fixture.Service.MineNextBlock(fixture.Chain, fixture.Pool, fixture.Balances, random);

        Assert.Equal(2, Assert.IsType<Block>(firstResult.Block).Transactions.Count);
        Block last = Assert.IsType<Block>(lastResult.Block);
        Assert.Equal(Assert.Single(last.Transactions).Id, last.TransactionRoot);
        Assert.Equal(firstResult.Block!.Hash, last.PreviousHash);
        Assert.Empty(fixture.Pool);
        Assert.Equal(MiningResult.EmptyPool, stop.StopReason);
        Assert.Equal(new[] { first.Sequence, second.Sequence, third.Sequence }.Order(),
            fixture.Chain.SelectMany(block => block.Transactions).Select(payment => payment.Sequence).Order());
        Assert.Equal(10, fixture.Balances["a1"].Sum(utxo => utxo.Value));
        Assert.Equal(140, fixture.Balances["b2"].Sum(utxo => utxo.Value));
        Assert.Equal(150, fixture.Balances.Values.SelectMany(utxos => utxos).Sum(utxo => utxo.Value));
    }

    [Fact]
    public void AcceptsPaymentsInBlockOrderUsingTheSameBalanceCopy()
    {
        var fixture = new Fixture();
        Payment funding = fixture.Queue("a1", "c3", 75, 1);
        Payment spending = fixture.Queue("c3", "b2", 70, 2);

        fixture.Accept(fixture.BuildBlock(funding, spending));

        Assert.Equal(25, fixture.Balances["a1"].Sum(utxo => utxo.Value));
        Assert.Equal(120, fixture.Balances["b2"].Sum(utxo => utxo.Value));
        Assert.Equal(5, fixture.Balances["c3"].Sum(utxo => utxo.Value));
        Assert.Empty(fixture.Pool);
    }

    [Fact]
    public void RejectsUnknownReceiverWithoutApplyingEarlierPayment()
    {
        var fixture = new Fixture();
        Payment first = fixture.Queue("a1", "b2", 10, 1);
        Payment unknown = fixture.Queue("a1", "d4", 10, 2);
        fixture.AssertRejected(fixture.BuildBlock(first, unknown), "known and distinct");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-7)]
    public void RejectsNonPositivePaymentAmount(int amount)
    {
        var fixture = new Fixture();
        Payment payment = fixture.Queue("a1", "b2", amount, 1);
        fixture.AssertRejected(fixture.BuildBlock(payment), "amount and sequence must be positive");
    }

    [Fact]
    public void RejectsMalformedOrChangedPaymentId()
    {
        var fixture = new Fixture();
        Payment payment = fixture.Queue("a1", "b2", 12, 1);
        Block block = fixture.BuildBlock(payment);
        Assert.Single(block.Transactions).Id = "not-hex";

        fixture.AssertRejected(block, "Invalid payment ID");
    }

    [Fact]
    public void RejectsCombinedOverspendAndDoesNotConfirmFirstPayment()
    {
        var fixture = new Fixture();
        Payment first = fixture.Queue("a1", "b2", 70, 1);
        Payment second = fixture.Queue("a1", "c3", 60, 2);

        fixture.AssertRejected(fixture.BuildBlock(first, second), "Invalid UTXO inputs");
    }

    [Fact]
    public void RejectsInputSumOverflow()
    {
        var fixture = new Fixture();
        fixture.Balances["a1"] = [CreateUtxo("large", long.MaxValue), CreateUtxo("extra", 1)];
        Payment payment = fixture.Queue("a1", "b2", 1, 1);
        payment.InputIds = ["large:0", "extra:0"];
        payment.OriginIds = ["extra", "large"];
        payment.Id = TransactionService.CalculateId(payment);

        fixture.AssertRejected(fixture.BuildBlock(payment), "Invalid UTXO inputs");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RejectsDuplicateIdOrSequence(bool differentId)
    {
        var fixture = new Fixture();
        Payment first = fixture.Queue("a1", "b2", 20, 1);
        Payment second = differentId ? fixture.Queue("a1", "b2", 21, 1) : first;
        fixture.AssertRejected(fixture.BuildBlock(first, second), "Duplicate or previously confirmed");
    }

    [Fact]
    public void RejectsReplayEvenWhenTheSenderStillHasFunds()
    {
        var fixture = new Fixture();
        Payment payment = fixture.Queue("a1", "b2", 20, 1);
        fixture.Accept(fixture.BuildBlock(payment));
        fixture.Pool.Add(payment);

        fixture.AssertRejected(fixture.BuildBlock(payment), "Duplicate or previously confirmed");
    }

    [Theory]
    [InlineData("previous", "Invalid previous block hash")]
    [InlineData("version", "Unsupported block version")]
    [InlineData("difficulty", "Invalid block difficulty")]
    [InlineData("nonce", "Invalid block difficulty or nonce")]
    [InlineData("root", "Invalid Merkle root")]
    [InlineData("stored hash", "Invalid block hash")]
    public void RejectsInvalidHeader(string field, string reason)
    {
        var fixture = new Fixture();
        Block block = fixture.BuildBlock(fixture.Queue("a1", "b2", 20, 1));
        switch (field)
        {
            case "previous": block.PreviousHash = new string('0', 64); break;
            case "version": block.Version = 1; break;
            case "difficulty": block.Difficulty = 0; break;
            case "nonce": block.Nonce = -1; break;
            case "root": block.TransactionRoot = new string('0', 64); break;
            case "stored hash": block.Hash = new string('0', 64); break;
        }

        fixture.AssertRejected(block, reason);
    }

    [Fact]
    public void RejectsRealHashWithoutRequiredProofOfWork()
    {
        var fixture = new Fixture();
        Block block = fixture.BuildBlock(fixture.Queue("a1", "b2", 20, 1));
        do
        {
            block.Nonce++;
            block.Hash = BlockchainService.CalculateBlockHash(block);
        } while (block.Hash.StartsWith('0'));

        fixture.AssertRejected(block, "Invalid proof of work");
    }

    [Fact]
    public void DetectsReorderedContentsEvenWhenBothPaymentsRemainValid()
    {
        var fixture = new Fixture();
        Payment first = fixture.Queue("a1", "b2", 20, 1);
        Payment second = fixture.Queue("b2", "c3", 21, 2);
        Block block = fixture.BuildBlock(first, second);
        block.Transactions.Reverse();

        fixture.AssertRejected(block, "Invalid Merkle root");
    }

    [Fact]
    public void RejectsEmptyAndOverCapacityBlocks()
    {
        var fixture = new Fixture(blockSize: 1);
        Payment first = fixture.Queue("a1", "b2", 20, 1);
        Payment second = fixture.Queue("a1", "c3", 21, 2);

        fixture.AssertRejected(new Block
        {
            PreviousHash = fixture.Chain[^1].Hash,
            Difficulty = 1
        }, "Invalid block payment count");
        fixture.AssertRejected(fixture.BuildBlock(first, second), "Invalid block payment count");
    }

    [Fact]
    public void CandidatesShareTheTipButOnlyWinnerChangesConfirmedState()
    {
        var fixture = new Fixture();
        Payment first = fixture.Queue("a1", "b2", 70, 1);
        Payment second = fixture.Queue("a1", "c3", 60, 2);
        var before = fixture.SnapshotUtxos();

        var candidates = fixture.Service.CreateCandidates(fixture.Chain, fixture.Pool, fixture.Balances, new Random(42));

        Assert.Equal(5, candidates.Count);
        Assert.All(candidates, candidate => Assert.Equal(fixture.Chain[0].Hash, candidate.Block.PreviousHash));
        Assert.All(candidates, candidate => Assert.Single(candidate.Block.Transactions));
        Assert.Contains(candidates, candidate => candidate.Block.Transactions.Any(payment => payment.Sequence == first.Sequence));
        Assert.Contains(candidates, candidate => candidate.Block.Transactions.Any(payment => payment.Sequence == second.Sequence));
        Assert.Single(fixture.Chain);
        Assert.Equal(before, fixture.SnapshotUtxos());
        Assert.Equal(new[] { first, second }, fixture.Pool);

        foreach (MiningCandidate candidate in candidates)
            candidate.Block.Timestamp = 123;
        MiningResult result = fixture.Service.MineCandidates(candidates);
        Block winner = Assert.IsType<Block>(result.Block);
        Assert.Same(winner, candidates[result.WinnerNumber!.Value - 1].Block);
        Assert.Equal(candidates.Sum(candidate => candidate.Attempts), result.Attempts);
        Assert.Single(fixture.Chain);
        Assert.Equal(before, fixture.SnapshotUtxos());
        Assert.Equal(new[] { first, second }, fixture.Pool);

        fixture.Accept(winner);

        Payment included = Assert.Single(winner.Transactions);
        Payment remaining = Assert.Single(fixture.Pool);
        Assert.NotSame(included, remaining);
        Assert.Equal(100 - included.Amount, fixture.Balances["a1"].Sum(utxo => utxo.Value));
        Assert.Equal(included.Receiver == "b2" ? 50 + included.Amount : 50, fixture.Balances["b2"].Sum(utxo => utxo.Value));
        Assert.Equal(included.Receiver == "c3" ? included.Amount : 0, fixture.Balances["c3"].Sum(utxo => utxo.Value));
        Assert.Equal(2, fixture.Chain.Count);
    }

    [Fact]
    public void FailedRoundsIncreaseBudgetResumeEachNonceSequenceAndRespectTotalLimit()
    {
        var fixture = new Fixture(difficulty: 64, initialAttempts: 1, maxAttempts: 12);
        Payment payment = fixture.Queue("a1", "b2", 25, 1);
        var before = fixture.SnapshotUtxos();
        var candidates = fixture.Service.CreateCandidates(fixture.Chain, fixture.Pool, fixture.Balances, new Random(42));
        foreach (MiningCandidate candidate in candidates)
            candidate.Block.Timestamp = 123;

        MiningResult result = fixture.Service.MineCandidates(candidates);

        Assert.Null(result.Block);
        Assert.Null(result.WinnerNumber);
        Assert.Equal(MiningResult.AttemptLimitReached, result.StopReason);
        Assert.Equal(12, result.Attempts);
        Assert.Equal(new[] { 3, 3, 3, 2, 1 }, candidates.Select(candidate => candidate.Attempts));
        Assert.Equal(new long[] { 10, 11, 12, 8, 4 }, candidates.Select(candidate => candidate.Block.Nonce));
        Assert.All(candidates, candidate => Assert.Equal(64, candidate.Block.Difficulty));
        Assert.Single(fixture.Chain);
        Assert.Same(payment, Assert.Single(fixture.Pool));
        Assert.Equal(before, fixture.SnapshotUtxos());
    }

    [Fact]
    public void KeepsTemporaryInsufficientFundsInPool()
    {
        var fixture = new Fixture();
        Payment payment = fixture.Queue("a1", "b2", 120, 1);
        var stop = fixture.Service.MineNextBlock(fixture.Chain, fixture.Pool, fixture.Balances, new Random(42));

        Assert.Equal(MiningResult.NoExecutablePayments, stop.StopReason);
        Assert.Same(payment, Assert.Single(fixture.Pool));
        Assert.Single(fixture.Chain);
        Assert.Equal(100, fixture.Balances["a1"].Sum(utxo => utxo.Value));
    }

    [Fact]
    public void PreservesOriginsFromMultipleInputsAndRejectsSpendingTheSameInputsAgain()
    {
        var fixture = new Fixture();
        var sender = fixture.Balances["a1"];
        sender.Clear();
        sender.AddRange([CreateUtxo("first", 20), CreateUtxo("second", 50)]);
        Payment payment = fixture.Queue("a1", "c3", 60, 1);
        Block block = fixture.BuildBlock(payment);
        Payment included = Assert.Single(block.Transactions);
        Assert.Equal(new[] { "first:0", "second:0" }, included.InputIds);

        fixture.Accept(block);

        var received = Assert.Single(fixture.Balances["c3"]);
        var change = Assert.Single(sender);
        Assert.Equal(60, received.Value);
        Assert.Equal(10, change.Value);
        Assert.Equal(new[] { "first", "second" }, received.OriginIds);
        Assert.Equal(received.OriginIds, change.OriginIds);
        Assert.NotEqual(received.Id, change.Id);
        Assert.False(TransactionService.TryApply(included, fixture.Balances));
    }

    private static Utxo CreateUtxo(string origin, long value) => new()
    {
        Id = $"{origin}:0",
        Value = value,
        OriginIds = [origin]
    };

    private class Fixture
    {
        public BlockchainService Service { get; }
        public List<Block> Chain { get; }
        public List<Payment> Pool { get; } = [];
        public Dictionary<string, List<Utxo>> Balances { get; } = new()
        {
            ["a1"] = [CreateUtxo("a1", 100)],
            ["b2"] = [CreateUtxo("b2", 50)],
            ["c3"] = []
        };

        public Fixture(int blockSize = 100, int difficulty = 1, int initialAttempts = 32, int maxAttempts = 10000)
        {
            Service = new BlockchainService(Options.Create(new SimulationSettings
            {
                Difficulty = difficulty,
                MaxTransactionPerBlock = blockSize,
                InitialCandidateAttempts = initialAttempts,
                CandidateBudgetMultiplier = 2,
                MaxMiningAttempts = maxAttempts
            }));
            Chain = [Service.CreateGenesis()];
        }

        public Payment Queue(string sender, string receiver, long amount, int sequence)
        {
            Payment payment = TransactionService.Create(sender, receiver, amount, sequence);
            Pool.Add(payment);
            return payment;
        }

        public (string Owner, Utxo Utxo)[] SnapshotUtxos()
        {
            return Balances.SelectMany(entry => entry.Value.Select(utxo => (entry.Key, utxo))).ToArray();
        }

        public Block BuildBlock(params Payment[] payments)
        {
            var preview = Balances.ToDictionary(entry => entry.Key, entry => entry.Value.ToList());
            var transactions = new List<Payment>();
            foreach (var request in payments)
            {
                var payment = request.InputIds.Count > 0
                    ? request
                    : TransactionService.Prepare(request, preview) ?? request;
                transactions.Add(payment);
                TransactionService.TryApply(payment, preview);
            }

            var block = new Block
            {
                PreviousHash = Chain[^1].Hash,
                Timestamp = 123,
                Difficulty = 1,
                Transactions = transactions,
                TransactionRoot = MerkleTree.CalculateRoot(transactions)
            };
            for (int nonce = 0; nonce < 10000; nonce++)
            {
                block.Nonce = nonce;
                block.Hash = BlockchainService.CalculateBlockHash(block);
                if (block.Hash.StartsWith('0'))
                    return block;
            }

            throw new InvalidOperationException("No valid test block was mined.");
        }

        public void Accept(Block block)
        {
            Service.AcceptBlock(block, Chain, Pool, Balances);
        }

        public void AssertRejected(Block block, string reason)
        {
            var before = SnapshotUtxos();
            var poolBefore = Pool.ToArray();
            var chainBefore = Chain.ToArray();

            var error = Assert.Throws<InvalidOperationException>(() => Accept(block));

            Assert.Contains(reason, error.Message);
            Assert.Equal(before, SnapshotUtxos());
            Assert.Equal(poolBefore, Pool.ToArray());
            Assert.Equal(chainBefore, Chain.ToArray());
        }
    }
}
