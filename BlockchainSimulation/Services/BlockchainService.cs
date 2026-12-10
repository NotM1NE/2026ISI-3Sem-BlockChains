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
            return new MiningResult
            {
                StopReason = MiningResult.EmptyPool
            };

        var candidates = CreateCandidates(chain, pendingPayments, balances, random);
        if (candidates.Count == 0)
            return new MiningResult { StopReason = MiningResult.NoExecutablePayments };

        var result = MineCandidates(candidates);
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
        var eligible = GetEligiblePayments(chain, pendingPayments, balances);
        string previousHash = chain[^1].Hash;
        long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var candidates = new List<MiningCandidate>(CandidateCount);

        for (int number = 1; number <= CandidateCount; number++)
        {
            random.Shuffle(eligible.AsSpan());
            var selected = SelectPayments(eligible, balances);

            if (selected.Count == 0)
                break;

            var block = new Block
            {
                PreviousHash = previousHash,
                Timestamp = timestamp,
                Difficulty = _settings.Difficulty,
                Transactions = selected,
                TransactionRoot = MerkleTree.CalculateRoot(selected)
            };

            candidates.Add(new MiningCandidate { Number = number, Block = block });
        }

        return candidates;
    }

    private static Payment[] GetEligiblePayments(
        IReadOnlyList<Block> chain,
        IReadOnlyList<Payment> pendingPayments,
        IReadOnlyDictionary<string, long> balances)
    {
        var confirmed = chain.SelectMany(block => block.Transactions).ToArray();
        var confirmedIds = confirmed.Select(payment => payment.Id).ToHashSet();
        var confirmedSequences = confirmed.Select(payment => payment.Sequence).ToHashSet();

        var eligible = new List<Payment>();

        foreach (var payment in pendingPayments)
        {
            if (confirmedIds.Contains(payment.Id) || confirmedSequences.Contains(payment.Sequence))
                continue;

            if (TransactionService.GetPaymentDataError(payment, balances) is not null)
                continue;

            if (!TransactionService.HasValidId(payment))
                continue;

            eligible.Add(payment);
        }

        return eligible.ToArray();
    }

    private List<Payment> SelectPayments(
        IEnumerable<Payment> payments,
        Dictionary<string, long> balances)
    {
        var temporaryBalances = new Dictionary<string, long>(balances);
        var selected = new List<Payment>();
        var selectedIds = new HashSet<string>();
        var selectedSequences = new HashSet<int>();

        foreach (Payment payment in payments)
        {
            if (selectedIds.Contains(payment.Id) || selectedSequences.Contains(payment.Sequence))
                continue;

            if (!TransactionService.TryApply(payment, temporaryBalances))
                continue;

            selected.Add(payment);
            selectedIds.Add(payment.Id);
            selectedSequences.Add(payment.Sequence);

            if (selected.Count == _settings.MaxTransactionPerBlock)
                break;
        }

        return selected;
    }

    internal MiningResult MineCandidates(IReadOnlyList<MiningCandidate> candidates)
    {
        var result = new MiningResult { Candidates = candidates };
        if (candidates.Count == 0)
        {
            result.StopReason = MiningResult.NoExecutablePayments;
            return result;
        }

        string prefix = new('0', _settings.Difficulty);
        int roundBudget = _settings.InitialCandidateAttempts;
        int previousAttempts = candidates.Sum(candidate => candidate.Attempts);
        var timer = Stopwatch.StartNew();

        while (result.Attempts < _settings.MaxMiningAttempts)
        {
            int attemptsLeft = _settings.MaxMiningAttempts - result.Attempts;
            var winner = MineRound(candidates, prefix, roundBudget, attemptsLeft);

            result.Attempts = candidates.Sum(candidate => candidate.Attempts) - previousAttempts;

            if (winner != null)
            {
                result.Block = winner.Block;
                result.WinnerNumber = winner.Number;
                break;
            }

            long nextBudget = (long)roundBudget * _settings.CandidateBudgetMultiplier;
            roundBudget = (int)Math.Min(nextBudget, _settings.MaxMiningAttempts);
        }

        timer.Stop();
        result.MiningTime = timer.Elapsed;

        if (result.Block is null)
            result.StopReason = MiningResult.AttemptLimitReached;

        return result;
    }

    private static MiningCandidate? MineRound(
        IReadOnlyList<MiningCandidate> candidates,
        string prefix,
        int roundBudget,
        int attemptsLeft)
    {
        var attemptLimits = new int[candidates.Count];
        for (int index = 0; index < candidates.Count; index++)
        {
            attemptLimits[index] = Math.Min(roundBudget, attemptsLeft);
            attemptsLeft -= attemptLimits[index];
        }

        var winnerLock = new object();
        MiningCandidate? winner = null;
        using var cancellation = new CancellationTokenSource();

        var options = new ParallelOptions { MaxDegreeOfParallelism = CandidateCount };
        Parallel.For(0, candidates.Count, options, MineOneCandidate);

        return winner;

        void MineOneCandidate(int index)
        {
            int attemptLimit = attemptLimits[index];
            if (attemptLimit == 0 || cancellation.IsCancellationRequested)
                return;

            var candidate = candidates[index];
            var timer = Stopwatch.StartNew();

            bool found = TryMineCandidate(candidate, attemptLimit, prefix, cancellation.Token);

            timer.Stop();
            candidate.MiningTime += timer.Elapsed;

            if (!found)
                return;

            lock (winnerLock)
            {
                if (winner is not null)
                    return;

                winner = candidate;
                cancellation.Cancel();
            }
        }
    }

    internal static bool TryMineCandidate(
        MiningCandidate candidate,
        int attemptBudget,
        string prefix,
        CancellationToken cancellationToken = default)
    {
        var block = candidate.Block;
        for (int attempt = 0; attempt < attemptBudget; attempt++)
        {
            if (cancellationToken.IsCancellationRequested)
                return false;

            // Each candidate searches its own nonce sequence across all rounds.
            block.Nonce = candidate.Number - 1 + (long)CandidateCount * candidate.Attempts;
            block.Hash = CalculateBlockHash(block);
            candidate.Attempts++;

            if (block.Hash.StartsWith(prefix, StringComparison.Ordinal))
                return true;
        }

        return false;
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
            string? error = TransactionService.GetPaymentDataError(payment, confirmedBalances);
            if (error is not null)
                throw new InvalidOperationException(error);

            if (!TransactionService.HasValidId(payment))
                throw new InvalidOperationException("Invalid payment ID.");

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
