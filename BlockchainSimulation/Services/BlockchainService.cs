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
    private readonly SimulationSettings _settings;

    public BlockchainService(IOptions<SimulationSettings> options)
    {
        _settings = options.Value;
    }

    public Block CreateGenesis()
    {
        string emptyRoot = Hashing.Compute(Array.Empty<byte>());

        if (_settings.Difficulty > emptyRoot.Length)
            throw new InvalidOperationException("Difficulty exceeds the hash length.");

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

        var temporaryBalances = new Dictionary<string, long>(balances);
        var selected = new List<Payment>();

        Payment[] candidates = pendingPayments.ToArray();
        random.Shuffle(candidates.AsSpan());

        foreach (Payment payment in candidates)
        {
            if (!TryApplyPayment(payment, temporaryBalances))
                continue;

            selected.Add(payment);

            if (selected.Count == _settings.MaxTransactionPerBlock)
                break;
        }

        if (selected.Count == 0)
        {
            return new MiningResult
            {
                StopReason = MiningResult.NoExecutablePayments
            };
        }


        var block = new Block
        {
            PreviousHash = chain[^1].Hash,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Difficulty = _settings.Difficulty,
            Transactions = selected,
            TransactionRoot = CalculateTransactionRoot(selected)
        };

        string prefix = new string('0', _settings.Difficulty);
        var miningTimer = Stopwatch.StartNew();

        for (int nonce = 0; nonce < _settings.MaxMiningAttempts; nonce++)
        {
            block.Nonce = nonce;
            block.Hash = CalculateBlockHash(block);

            if (!block.Hash.StartsWith(prefix, StringComparison.Ordinal))
                continue;

            miningTimer.Stop();
            var confirmedBalances = ValidateBlock(block, chain, balances, prefix);
            var includedIds = block.Transactions.Select(payment => payment.Id).ToHashSet();

            foreach (var entry in confirmedBalances)
                balances[entry.Key] = entry.Value;

            chain.Add(block);
            pendingPayments.RemoveAll(payment => includedIds.Contains(payment.Id));

            return new MiningResult
            {
                Block = block,
                Attempts = nonce + 1,
                MiningTime = miningTimer.Elapsed
            };
        }

        miningTimer.Stop();
        return new MiningResult
        {
            Attempts = _settings.MaxMiningAttempts,
            MiningTime = miningTimer.Elapsed,
            StopReason = MiningResult.AttemptLimitReached
        };
    }

    private Dictionary<string, long> ValidateBlock(
        Block block,
        List<Block> chain,
        Dictionary<string, long> balances,
        string prefix)
    {
        string expectedHash = CalculateBlockHash(block);

        if (block.PreviousHash != chain[^1].Hash ||
            block.Version != 1 ||
            block.Difficulty != _settings.Difficulty ||
            block.Transactions.Count == 0 ||
            block.Transactions.Count > _settings.MaxTransactionPerBlock ||
            block.TransactionRoot != CalculateTransactionRoot(block.Transactions) ||
            block.Hash != expectedHash ||
            !expectedHash.StartsWith(prefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Invalid block.");
        }

        var confirmedBalances = new Dictionary<string, long>(balances);
        var usedIds = new HashSet<string>();
        var usedSequences = new HashSet<int>();
        foreach (Payment payment in chain.SelectMany(previousBlock => previousBlock.Transactions))
        {
            usedIds.Add(payment.Id);
            usedSequences.Add(payment.Sequence);
        }

        foreach (Payment payment in block.Transactions)
        {
            if (!usedIds.Add(payment.Id) || !usedSequences.Add(payment.Sequence) ||
                !TryApplyPayment(payment, confirmedBalances))
                throw new InvalidOperationException("Invalid payment in block.");
        }

        return confirmedBalances;
    }

    private static bool TryApplyPayment(
        Payment payment,
        Dictionary<string, long> balances)
    {
        if (payment.Sequence <= 0)
            return false;

        string expectedId = TransactionService.CalculateId(payment);

        if (payment.Id != expectedId)
            return false;

        return TransactionService.TryApply(payment, balances);
    }

    private static string CalculateTransactionRoot(IEnumerable<Payment> payments)
    {
        string ids = string.Concat(payments.Select(payment => payment.Id));
        return Hashing.Compute(Encoding.UTF8.GetBytes(ids));
    }

    private static string CalculateBlockHash(Block block)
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