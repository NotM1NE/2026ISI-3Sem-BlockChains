namespace RegtestTxidGenerator.Models;

internal sealed class RegtestPayment(RegtestBlock block, string transactionId, PaymentStatus before, PaymentStatus after)
{
    internal RegtestBlock Block { get; } = block;
    internal string TransactionId { get; } = transactionId;
    internal PaymentStatus Before { get; } = before;
    internal PaymentStatus After { get; } = after;
}

internal sealed class PaymentStatus(int confirmations, bool inMempool)
{
    internal int Confirmations { get; } = confirmations;
    internal bool InMempool { get; } = inMempool;
}
