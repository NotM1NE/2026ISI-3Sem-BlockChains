using System.Diagnostics;
using System.Globalization;
using System.Text;
using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;
using BlockchainSimulation.Models.Settings;
using Microsoft.Extensions.Options;

namespace BlockchainSimulation.Services;

public class BlockchainService
{
    internal const int CandidateCount = 5;

    private readonly SimulationSettings _settings;

    public BlockchainService(IOptions<SimulationSettings> options)
    {
        _settings = options.Value;
    }

    public Block CreateGenesis()
    {
        string emptyRoot = Hashing.Compute(Array.Empty<byte>());
        var genesis = new Block
        {
            PreviousHash = new string('0', emptyRoot.Length),
            TransactionRoot = emptyRoot,
            Difficulty = _settings.Difficulty
        };
        genesis.Hash = CalculateBlockHash(genesis);
        return genesis;
    }

    public MiningResult MineNextBlock(
        List<Block> chain,
        List<Payment> pendingPayments,
        Dictionary<string, long> balances,
        Random random)
    {
        if (pendingPayments.Count == 0)
            return new MiningResult { StopReason = MiningResult.EmptyPool };

        var candidates = CreateCandidates(chain, pendingPayments, balances, random);
        if (candidates.Count == 0)
            return new MiningResult { StopReason = MiningResult.NoExecutablePayments };

        MiningResult result = MineCandidates(candidates);
        if (result.Block is Block winner)
            AcceptBlock(winner, chain, pendingPayments, balances);

        return result;
    }

    internal List<MiningCandidate> CreateCandidates(
        IReadOnlyList<Block> chain,
        IReadOnlyList<Payment> pendingPayments,
        Dictionary<string, long> balances,
        Random random)
    {
        var confirmed = chain.SelectMany(block => block.Transactions).ToArray();
        var confirmedIds = confirmed.Select(payment => payment.Id).ToHashSet();
        var confirmedSequences = confirmed.Select(payment => payment.Sequence).ToHashSet();
        var eligible = pendingPayments.Where(payment =>
            !confirmedIds.Contains(payment.Id) &&
            !confirmedSequences.Contains(payment.Sequence) &&
            TransactionService.GetValidationError(payment, balances) is null).ToArray();

        var candidates = new List<MiningCandidate>(CandidateCount);
        long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        for (int number = 1; number <= CandidateCount; number++)
        {
            var temporaryBalances = new Dictionary<string, long>(balances);
            var selected = new List<Payment>();
            var selectedIds = new HashSet<string>();
            var selectedSequences = new HashSet<int>();
            random.Shuffle(eligible.AsSpan());

            foreach (Payment payment in eligible)
            {
                if (selectedIds.Contains(payment.Id) || selectedSequences.Contains(payment.Sequence) ||
                    !TransactionService.TryApply(payment, temporaryBalances))
                    continue;

                selected.Add(payment);
                selectedIds.Add(payment.Id);
                selectedSequences.Add(payment.Sequence);
                if (selected.Count == _settings.MaxTransactionPerBlock)
                    break;
            }

            // If a full scan selects nothing, no payment can make the first balance change.
            if (selected.Count == 0)
                return candidates;

            candidates.Add(new MiningCandidate
            {
                Number = number,
                Block = new Block
                {
                    PreviousHash = chain[^1].Hash,
                    Timestamp = timestamp,
                    Difficulty = _settings.Difficulty,
                    Transactions = selected,
                    TransactionRoot = MerkleTree.CalculateRoot(selected)
                }
            });
        }

        return candidates;
    }

    internal MiningResult MineCandidates(IReadOnlyList<MiningCandidate> candidates)
    {
        var result = new MiningResult { Candidates = candidates };
        string prefix = new('0', _settings.Difficulty);
        int budget = _settings.InitialCandidateAttempts;

        while (result.Attempts < _settings.MaxMiningAttempts)
        {
            foreach (MiningCandidate candidate in candidates)
            {
                int slice = Math.Min(budget, _settings.MaxMiningAttempts - result.Attempts);
                if (slice == 0)
                    break;

                var timer = Stopwatch.StartNew();
                for (int attempt = 0; attempt < slice; attempt++)
                {
                    Block block = candidate.Block;
                    // Identical headers across candidates still search disjoint nonce sequences.
                    block.Nonce = candidate.Number - 1 + (long)CandidateCount * candidate.Attempts;
                    block.Hash = CalculateBlockHash(block);
                    candidate.Attempts++;
                    result.Attempts++;
                    if (block.Hash.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        result.Block = block;
                        result.WinnerNumber = candidate.Number;
                        break;
                    }
                }

                timer.Stop();
                candidate.MiningTime += timer.Elapsed;
                result.MiningTime += timer.Elapsed;
                if (result.Block is not null)
                    return result;
            }

            budget = (int)Math.Min((long)budget * _settings.CandidateBudgetMultiplier, _settings.MaxMiningAttempts);
        }

        result.StopReason = MiningResult.AttemptLimitReached;
        return result;
    }

    internal void AcceptBlock(
        Block block,
        List<Block> chain,
        List<Payment> pendingPayments,
        Dictionary<string, long> balances)
    {
        var confirmedBalances = ValidateBlock(block, chain, balances);
        var includedIds = block.Transactions.Select(payment => payment.Id).ToHashSet();

        chain.Add(block);
        foreach (var entry in confirmedBalances)
            balances[entry.Key] = entry.Value;
        pendingPayments.RemoveAll(payment => includedIds.Contains(payment.Id));
    }

    private Dictionary<string, long> ValidateBlock(
        Block block,
        IReadOnlyList<Block> chain,
        Dictionary<string, long> balances)
    {
        if (block.PreviousHash != chain[^1].Hash)
            throw new InvalidOperationException("Invalid previous block hash.");
        if (block.Version != Block.FormatVersion)
            throw new InvalidOperationException("Unsupported block version.");
        if (block.Difficulty != _settings.Difficulty || block.Nonce < 0)
            throw new InvalidOperationException("Invalid block difficulty or nonce.");
        if (block.Transactions.Count == 0 || block.Transactions.Count > _settings.MaxTransactionPerBlock)
            throw new InvalidOperationException("Invalid block payment count.");

        var confirmedBalances = new Dictionary<string, long>(balances);
        var history = chain.SelectMany(previousBlock => previousBlock.Transactions).ToArray();
        var usedIds = history.Select(payment => payment.Id).ToHashSet();
        var usedSequences = history.Select(payment => payment.Sequence).ToHashSet();
        foreach (Payment payment in block.Transactions)
        {
            string? error = TransactionService.GetValidationError(payment, confirmedBalances);
            if (error is not null)
                throw new InvalidOperationException(error);
            if (!usedIds.Add(payment.Id) || !usedSequences.Add(payment.Sequence))
                throw new InvalidOperationException("Duplicate or previously confirmed payment.");
            if (!TransactionService.TryApply(payment, confirmedBalances))
                throw new InvalidOperationException("Insufficient funds or receiver balance overflow.");
        }

        if (block.TransactionRoot != MerkleTree.CalculateRoot(block.Transactions))
            throw new InvalidOperationException("Invalid Merkle root.");
        string expectedHash = CalculateBlockHash(block);
        if (block.Hash != expectedHash)
            throw new InvalidOperationException("Invalid block hash.");
        if (!expectedHash.StartsWith(new string('0', _settings.Difficulty), StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid proof of work.");

        return confirmedBalances;
    }

    internal static string CalculateBlockHash(Block block)
    {
        string header = string.Join('|',
            block.PreviousHash,
            block.Timestamp.ToString(CultureInfo.InvariantCulture),
            block.Version.ToString(CultureInfo.InvariantCulture),
            block.TransactionRoot,
            block.Nonce.ToString(CultureInfo.InvariantCulture),
            block.Difficulty.ToString(CultureInfo.InvariantCulture));

        return Hashing.Compute(Encoding.UTF8.GetBytes(header));
    }
}
