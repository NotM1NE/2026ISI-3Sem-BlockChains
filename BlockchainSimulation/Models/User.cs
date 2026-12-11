namespace BlockchainSimulation.Models;

public class User
{
    public string Name { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public List<Utxo> Utxos { get; set; } = [];
}
