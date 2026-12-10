namespace BlockchainSimulation.Models.Settings;

public class SimulationSettings
{
    public int Difficulty { get; set; }
    public int MaxTransactionPerBlock { get; set; }
    public int MaxMiningAttempts { get; set; }
    public int InitialCandidateAttempts { get; set; }
    public int CandidateBudgetMultiplier { get; set; }
    public int Seed { get; set; }
    public int DemoUserCount { get; set; }
    public int DemoMaxInitialBalance { get; set; }
    public int UserCount { get; set; }
    public int PaymentCount { get; set; }
    public int MinInitialBalance { get; set; }
    public int MaxInitialBalance { get; set; }
    public int MaxPaymentAmount { get; set; }
}
