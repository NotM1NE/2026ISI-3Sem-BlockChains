namespace BlockchainSimulation.Models;

public class Block
{
    public string PreviousHash { get; set; } = string.Empty;
    public long Timestamp { get; set; }
    public int Version { get; set; } = 1;
    public string TransactionRoot { get; set; } = string.Empty;
    public long Nonce { get; set; }
    public int Difficulty { get; set; }
    public string Hash { get; set; } = string.Empty;
    public List<Transaction> Transactions { get; set; } = [];
}
