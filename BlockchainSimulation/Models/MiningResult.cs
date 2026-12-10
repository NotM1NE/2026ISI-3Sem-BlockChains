namespace BlockchainSimulation.Models;

public class MiningResult
{
    public const string EmptyPool = "EmptyPool";
    public const string NoExecutablePayments = "NoExecutablePayments";
    public const string AttemptLimitReached = "AttemptLimitReached";

    public Block? Block { get; set; }
    public int? WinnerNumber { get; set; }
    public IReadOnlyList<MiningCandidate> Candidates { get; set; } = [];
    public int Attempts { get; set; }
    public TimeSpan MiningTime { get; set; }
    public string? StopReason { get; set; }
}
