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
        Dictionary<string, List<Utxo>> balances,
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
        Dictionary<string, List<Utxo>> balances,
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
        IReadOnlyDictionary<string, List<Utxo>> balances)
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
        Dictionary<string, List<Utxo>> balances)
    {
        var temporaryBalances = balances.ToDictionary(entry => entry.Key, entry => entry.Value.ToList());
        var selected = new List<Payment>();
        var selectedIds = new HashSet<string>();
        var selectedSequences = new HashSet<int>();

        foreach (Payment payment in payments)
        {
            if (selectedSequences.Contains(payment.Sequence))
                continue;

            var prepared = TransactionService.Prepare(payment, temporaryBalances);
            if (prepared is null || selectedIds.Contains(prepared.Id) ||
                !TransactionService.TryApply(prepared, temporaryBalances))
                continue;

            selected.Add(prepared);
            selectedIds.Add(prepared.Id);
            selectedSequences.Add(prepared.Sequence);

            if (selected.Count == _settings.MaxTransactionPerBlock)
                break;
        }

        return selected;
    }

    internal MiningResult MineCandidates(IReadOnlyList<MiningCandidate> candidates)
    {
        var result = new MiningResult 
        { 
            Candidates = candidates 
        };
        
        string prefix = new('0', _settings.Difficulty);
        int budget = _settings.InitialCandidateAttempts;

        while (result.Attempts < _settings.MaxMiningAttempts)
        {
            foreach (var candidate in candidates)
            {
                int attemptBudget = Math.Min(budget, _settings.MaxMiningAttempts - result.Attempts);
                if (attemptBudget == 0)
                    break;

                int previousAttempts = candidate.Attempts;
                var timer = Stopwatch.StartNew();
                bool found = TryMineCandidate(candidate, attemptBudget, prefix);
                timer.Stop();

                result.Attempts += candidate.Attempts - previousAttempts;
                candidate.MiningTime += timer.Elapsed;
                result.MiningTime += timer.Elapsed;

                if (found)
                {
                    result.Block = candidate.Block;
                    result.WinnerNumber = candidate.Number;
                    return result;
                }
            }

            budget = (int)Math.Min((long)budget * _settings.CandidateBudgetMultiplier, _settings.MaxMiningAttempts);
        }

        result.StopReason = MiningResult.AttemptLimitReached;
        return result;
    }

    private static bool TryMineCandidate(MiningCandidate candidate, int attemptBudget, string prefix)
    {
        var block = candidate.Block;
        for (int attempt = 0; attempt < attemptBudget; attempt++)
        {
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
        Dictionary<string, List<Utxo>> balances)
    {
        var confirmedBalances = ValidateBlock(block, chain, balances);
        var includedSequences = block.Transactions.Select(payment => payment.Sequence).ToHashSet();

        chain.Add(block);
        foreach (var entry in confirmedBalances)
        {
            var confirmedUtxos = balances[entry.Key];
            confirmedUtxos.Clear();
            confirmedUtxos.AddRange(entry.Value);
        }
        pendingPayments.RemoveAll(payment => includedSequences.Contains(payment.Sequence));
    }

    private Dictionary<string, List<Utxo>> ValidateBlock(
        Block block,
        IReadOnlyList<Block> chain,
        Dictionary<string, List<Utxo>> balances)
    {
        if (block.PreviousHash != chain[^1].Hash)
            throw new InvalidOperationException("Invalid previous block hash.");
        if (block.Version != Block.FormatVersion)
            throw new InvalidOperationException("Unsupported block version.");
        if (block.Difficulty != _settings.Difficulty || block.Nonce < 0)
            throw new InvalidOperationException("Invalid block difficulty or nonce.");
        if (block.Transactions.Count == 0 || block.Transactions.Count > _settings.MaxTransactionPerBlock)
            throw new InvalidOperationException("Invalid block payment count.");

        var confirmedBalances = balances.ToDictionary(entry => entry.Key, entry => entry.Value.ToList());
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
                throw new InvalidOperationException("Invalid UTXO inputs, origins, or amounts.");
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
