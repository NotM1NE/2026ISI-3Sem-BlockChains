namespace BlockchainSimulation.Models;

public class Utxo
{
    public string Id { get; set; } = string.Empty;
    public long Value { get; set; }
    public IReadOnlyList<string> OriginIds { get; set; } = [];
}
