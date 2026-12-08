namespace BlockchainSimulation.Models;

public class Transaction
{
    public string Id { get; set; } = string.Empty;
    public string Sender { get; set; } = string.Empty;
    public string Reciever { get; set; } = string.Empty;
    public long Amount { get; set; }
    public int Sequence { get; set; }
}
