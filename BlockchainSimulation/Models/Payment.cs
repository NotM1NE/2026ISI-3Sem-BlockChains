namespace BlockchainSimulation.Models;

public class Payment
{
    public string Id { get; set; } = string.Empty;
    public string Sender { get; set; } = string.Empty;
    public string Receiver { get; set; } = string.Empty;
    public long Amount { get; set; }
    public int Sequence { get; set; }
    public IReadOnlyList<string> InputIds { get; set; } = [];
    public IReadOnlyList<string> OriginIds { get; set; } = [];
}
