namespace BlockchainSimulation.Models;

public class MiningCandidate
{
    public int Number { get; set; }
    public Block Block { get; set; } = new();
    public int Attempts { get; set; }
    public TimeSpan MiningTime { get; set; }
}
