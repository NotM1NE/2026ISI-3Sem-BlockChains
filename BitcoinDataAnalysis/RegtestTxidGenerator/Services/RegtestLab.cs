using System.Globalization;
using System.Text.Json;
using RegtestTxidGenerator.Models;
using RegtestTxidGenerator.Models.Settings;

namespace RegtestTxidGenerator.Services;

internal sealed class RegtestLab(BitcoinCoreNode node, RegtestSettings settings)
{
    private static readonly JsonSerializerOptions ReportFormat = new() { WriteIndented = true };

    internal async Task<RegtestPayment> PrepareAsync()
    {
        await node.CallAsync("-rpcwait", "-rpcwaittimeout=15", "createwallet", "miner");
        await node.CallAsync("createwallet", "student");
        string miner = await node.CallAsync("-rpcwallet=miner", "getnewaddress");
        string recipient = await node.CallAsync("-rpcwallet=student", "getnewaddress");

        // Mine enough blocks for the first coinbase reward to mature.
        await node.CallAsync("generatetoaddress", FormatHeight(settings.BlocksBeforePayment), miner);
        string paymentId = await node.CallAsync("-rpcwallet=miner", "-named", "sendtoaddress",
            $"address={recipient}",
            FormattableString.Invariant($"amount={settings.PaymentAmountBtc}"),
            FormattableString.Invariant($"fee_rate={settings.FeeRateSatPerVByte}"));
        var before = await ReadPaymentStatusAsync(paymentId);
        if (before.Confirmations != 0 || !before.InMempool)
            throw new InvalidOperationException("The test payment must be in the mempool with zero confirmations before mining.");

        await node.CallAsync("generatetoaddress", "1", miner);

        var after = await ReadPaymentStatusAsync(paymentId);
        if (after.Confirmations != 1 || after.InMempool)
            throw new InvalidOperationException("The test payment must have one confirmation and be out of the mempool after mining.");

        var block = await ReadBlockAsync(await node.CallAsync("getbestblockhash"));
        if (block.TransactionIds.Count != 2 || block.TransactionIds[1] != paymentId)
            throw new InvalidOperationException("The block must contain the mining reward and the test payment.");

        return new RegtestPayment(block, paymentId, before, after);
    }

    private async Task<PaymentStatus> ReadPaymentStatusAsync(string paymentId)
    {
        using var transaction = JsonDocument.Parse(await node.CallAsync("-rpcwallet=student", "gettransaction", paymentId));
        using var mempool = JsonDocument.Parse(await node.CallAsync("getrawmempool"));
        int confirmations = transaction.RootElement.GetProperty("confirmations").GetInt32();
        bool inMempool = mempool.RootElement.EnumerateArray().Any(txid => txid.GetString() == paymentId);

        return new PaymentStatus(confirmations, inMempool);
    }

    internal async Task<RegtestBlock> GetBlockAsync(int height)
    {
        string hash = await node.CallAsync("getblockhash", FormatHeight(height));
        return await ReadBlockAsync(hash);
    }

    internal async Task<string> ExportBlockAsync(RegtestBlock block, RegtestPayment payment)
    {
        using var header = JsonDocument.Parse(await node.CallAsync("getblockheader", block.Hash, "true"));
        string rawHeader = await node.CallAsync("getblockheader", block.Hash, "false");
        var report = new
        {
            blockhash = block.Hash,
            height = block.Height,
            endpoint = node.Endpoint,
            header = header.RootElement,
            raw_header = rawHeader,
            payment = block.Hash == payment.Block.Hash ? new
            {
                txid = payment.TransactionId,
                before = new { confirmations = payment.Before.Confirmations, in_mempool = payment.Before.InMempool },
                after = new { confirmations = payment.After.Confirmations, in_mempool = payment.After.InMempool }
            } : null
        };

        var exportDirectory = Directory.CreateDirectory("regtest-json");
        string output = Path.Combine(exportDirectory.FullName, $"regtest-block-{block.Height}-{block.Hash[..12]}-rpc.json");
        string json = JsonSerializer.Serialize(report, ReportFormat);
        await File.WriteAllTextAsync(output, json + Environment.NewLine);
        return output;
    }

    private async Task<RegtestBlock> ReadBlockAsync(string hash)
    {
        using var response = JsonDocument.Parse(await node.CallAsync("getblock", hash, "1"));
        var block = response.RootElement;
        var transactionIds = block.GetProperty("tx").Deserialize<string[]>()
            ?? throw new InvalidOperationException("Bitcoin Core did not return transaction IDs.");
        string merkleRoot = block.GetProperty("merkleroot").GetString()
            ?? throw new InvalidOperationException("Bitcoin Core did not return a Merkle root.");

        return new RegtestBlock(block.GetProperty("height").GetInt32(), hash, merkleRoot, transactionIds);
    }

    private static string FormatHeight(int height) => height.ToString(CultureInfo.InvariantCulture);
}
