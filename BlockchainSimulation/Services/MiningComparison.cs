using System.Diagnostics;
using BlockchainSimulation.Models;
using BlockchainSimulation.Models.Settings;
using Microsoft.Extensions.Options;

namespace BlockchainSimulation.Services;

internal static class MiningComparison
{
    private const int Attempts = 100_000;
    private const int Repetitions = 5;

    internal static void Run()
    {
        var settings = new SimulationSettings
        {
            Difficulty = 64,
            InitialCandidateAttempts = 256,
            CandidateBudgetMultiplier = 2,
            MaxMiningAttempts = Attempts
        };

        var blockchain = new BlockchainService(Options.Create(settings));
        var genesis = blockchain.CreateGenesis();

        string[] expected = Mine(blockchain, settings, genesis, parallel: false).Candidates
            .Select(candidate => candidate.Block.Hash).ToArray();
        Verify(Mine(blockchain, settings, genesis, parallel: true), expected);

        var sequential = new List<double>();
        var parallel = new List<double>();
        for (int round = 0; round < Repetitions; round++)
        {
            if (round % 2 == 0)
            {
                sequential.Add(Measure(blockchain, settings, genesis, false, expected));
                parallel.Add(Measure(blockchain, settings, genesis, true, expected));
            }
            else
            {
                parallel.Add(Measure(blockchain, settings, genesis, true, expected));
                sequential.Add(Measure(blockchain, settings, genesis, false, expected));
            }
        }

        Console.WriteLine($"{Attempts} bandymu, {BlockchainService.CandidateCount} kandidatai, {Repetitions} matavimai.");
        ShowTimes("Nuoseklus", sequential);
        ShowTimes("Lygiagretus", parallel);
    }

    private static double Measure(BlockchainService blockchain, SimulationSettings settings, Block genesis, bool parallel, string[] expected)
    {
        var timer = Stopwatch.StartNew();
        var result = Mine(blockchain, settings, genesis, parallel);
        timer.Stop();
        Verify(result, expected);
        return timer.Elapsed.TotalMilliseconds;
    }

    private static MiningResult Mine(BlockchainService blockchain, SimulationSettings settings, Block genesis, bool parallel)
    {
        var candidates = new List<MiningCandidate>();
        for (int number = 1; number <= BlockchainService.CandidateCount; number++)
        {
            var block = new Block
            {
                PreviousHash = genesis.Hash,
                TransactionRoot = genesis.TransactionRoot,
                Timestamp = 1760000000,
                Difficulty = 64
            };

            candidates.Add(new MiningCandidate { Number = number, Block = block });
        }

        return parallel ? blockchain.MineCandidatesParallel(candidates) : MineSequential(candidates, settings);
    }

    private static MiningResult MineSequential(IReadOnlyList<MiningCandidate> candidates, SimulationSettings settings)
    {
        var result = new MiningResult 
        { 
            Candidates = candidates 
        };
        
        string prefix = new('0', settings.Difficulty);
        int budget = settings.InitialCandidateAttempts;

        while (result.Attempts < settings.MaxMiningAttempts)
        {
            foreach (var candidate in candidates)
            {
                int attemptBudget = Math.Min(budget, settings.MaxMiningAttempts - result.Attempts);
                if (attemptBudget == 0)
                    break;

                int previousAttempts = candidate.Attempts;
                var timer = Stopwatch.StartNew();
                bool found = BlockchainService.TryMineCandidate(candidate, attemptBudget, prefix);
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

            budget = (int)Math.Min((long)budget * settings.CandidateBudgetMultiplier, settings.MaxMiningAttempts);
        }

        result.StopReason = MiningResult.AttemptLimitReached;
        return result;
    }

    private static void Verify(MiningResult result, string[] expected)
    {
        if (result.Attempts != Attempts ||
            result.StopReason != MiningResult.AttemptLimitReached ||
            !result.Candidates.Select(candidate => candidate.Block.Hash).SequenceEqual(expected))
        {
            throw new InvalidOperationException("The mining modes processed different nonce sequences.");
        }
    }

    private static void ShowTimes(string mode, List<double> timings)
    {
        Console.WriteLine(FormattableString.Invariant(
            $"{mode}: vid. {timings.Average():F3} ms, min. {timings.Min():F3} ms, maks. {timings.Max():F3} ms."));
    }
}
