using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;
using BlockchainSimulation.Models.Settings;
using BlockchainSimulation.Services;
using Microsoft.Extensions.Options;

const int rounds = 5;
const int treesPerRound = 3000;
const int miningAttempts = 100000;
const long timestamp = 1760000000;

var leaves = Enumerable.Range(1, 100)
    .Select(sequence => TransactionService.Create("a1", "b2", sequence, sequence))
    .ToArray();
string merkleRoot = MerkleTree.CalculateRoot(leaves);

var miningService = CreateService(difficulty: 64, limit: miningAttempts);
var miningGenesis = miningService.CreateGenesis();

Measure("Merkle", rounds, treesPerRound, () =>
{
    string root = "";
    for (int tree = 0; tree < treesPerRound; tree++)
        root = MerkleTree.CalculateRoot(leaves);
    return root;
});

Measure("Mining", rounds, miningAttempts, () =>
{
    var candidates = Enumerable.Range(1, BlockchainService.CandidateCount)
        .Select(number => new MiningCandidate
        {
            Number = number,
            Block = new Block
            {
                Difficulty = 64,
                PreviousHash = miningGenesis.Hash,
                Timestamp = timestamp,
                TransactionRoot = merkleRoot
            }
        }).ToArray();
    MiningResult result = miningService.MineCandidates(candidates);
    if (result.Attempts != miningAttempts || result.Block is not null)
        throw new InvalidOperationException("The fixed-work mining run did not exhaust its budget.");

    return string.Join(',', candidates.Select(candidate => candidate.Block.Hash));
});

RunControlledSimulation();
return;

static BlockchainService CreateService(int difficulty, int limit)
{
    return new BlockchainService(Options.Create(new SimulationSettings
    {
        Difficulty = difficulty,
        MaxTransactionPerBlock = 100,
        MaxMiningAttempts = limit,
        InitialCandidateAttempts = 256,
        CandidateBudgetMultiplier = 2
    }));
}

static void Measure(string name, int rounds, int operations, Func<string> run)
{
    string expected = run();
    Console.WriteLine($"{name} fingerprint: {Fingerprint(expected)}");
    for (int round = 1; round <= rounds; round++)
    {
        long before = GC.GetAllocatedBytesForCurrentThread();
        var stopwatch = Stopwatch.StartNew();
        string actual = run();
        stopwatch.Stop();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        if (actual != expected)
            throw new InvalidOperationException("Identical benchmark inputs produced different outputs.");

        Console.WriteLine(FormattableString.Invariant(
            $"{name},{round},{operations},{stopwatch.Elapsed.TotalMilliseconds:F3},{allocated}"));
    }
}

static string Fingerprint(string value)
{
    return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

static void RunControlledSimulation()
{
    const int initialSeed = 42;
    const int generated = 10000;
    const long baseTimestamp = 1760000000;
    var random = new Random(initialSeed);
    var service = CreateService(difficulty: 3, limit: 1000000);
    var users = UserGenerator.Generate(1000, random, 100, 1000000);
    var balances = users.ToDictionary(user => user.PublicKey, user => user.InitialBalance);
    long initialFunds = balances.Values.Sum();
    var pending = TransactionService.Generate(users, generated, 10000, random);
    var chain = new List<Block> { service.CreateGenesis() };
    long attempts = 0;

    while (pending.Count > 0)
    {
        var candidates = service.CreateCandidates(chain, pending, balances, random);
        if (candidates.Count == 0)
            break;

        foreach (MiningCandidate candidate in candidates)
            candidate.Block.Timestamp = baseTimestamp + chain.Count;

        MiningResult result = service.MineCandidates(candidates);
        if (result.Block is not Block block)
            throw new InvalidOperationException("Controlled simulation exhausted its mining budget.");

        service.AcceptBlock(block, chain, pending, balances);
        attempts += result.Attempts;
    }

    var accepted = chain.SelectMany(block => block.Transactions).ToArray();
    int included = accepted.Length;
    long finalFunds = balances.Values.Sum();
    if (included + pending.Count != generated || initialFunds != finalFunds ||
        balances.Values.Any(balance => balance < 0) ||
        accepted.Select(payment => payment.Id).Distinct().Count() != included)
    {
        throw new InvalidOperationException("Controlled simulation violated payment or balance invariants.");
    }

    string state = string.Join('\n', chain.Select(block => block.Hash)
        .Concat(balances.OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => FormattableString.Invariant($"{entry.Key}:{entry.Value}")))
        .Concat(pending.Select(payment => payment.Id)));
    Console.WriteLine(FormattableString.Invariant(
        $"Controlled seed {initialSeed}: {chain.Count - 1} blocks, {included} included, {pending.Count} pending, {attempts} attempts, funds {initialFunds}/{finalFunds}"));
    Console.WriteLine($"Controlled fingerprint: {Fingerprint(state)}");
}
