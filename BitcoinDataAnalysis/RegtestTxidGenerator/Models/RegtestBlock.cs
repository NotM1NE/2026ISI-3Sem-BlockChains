namespace RegtestTxidGenerator.Models;

internal sealed record RegtestBlock(
    int Height,
    string Hash,
    string MerkleRoot,
    IReadOnlyList<string> TransactionIds);
