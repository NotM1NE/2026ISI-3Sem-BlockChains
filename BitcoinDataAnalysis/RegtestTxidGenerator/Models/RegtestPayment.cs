namespace RegtestTxidGenerator.Models;

internal sealed class RegtestPayment(RegtestBlock block, string transactionId, PaymentStatus before, PaymentStatus after, string reportPath)
{
    internal RegtestBlock Block { get; } = block;
    internal string TransactionId { get; } = transactionId;
    internal PaymentStatus Before { get; } = before;
    internal PaymentStatus After { get; } = after;
    internal string ReportPath { get; } = reportPath;
}

internal sealed class PaymentStatus(int confirmations, bool inMempool, int mempoolCount)
{
    public int Confirmations { get; } = confirmations;
    public bool InMempool { get; } = inMempool;
    public int MempoolCount { get; } = mempoolCount;
}
