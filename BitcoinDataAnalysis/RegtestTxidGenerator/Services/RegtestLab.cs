using System.Globalization;
using System.Text.Json;
using RegtestTxidGenerator.Models;
using RegtestTxidGenerator.Models.Settings;

namespace RegtestTxidGenerator.Services;

internal sealed class RegtestLab(BitcoinCoreNode node, RegtestSettings settings)
{
    private static readonly JsonSerializerOptions ReportFormat = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    internal async Task<RegtestPayment> PrepareAsync()
    {
        var initialNode = new
        {
            ObservedAt = DateTimeOffset.UtcNow,
            Chain = await ReadJsonAsync("-rpcwait", "-rpcwaittimeout=15", "getblockchaininfo"),
            Network = await ReadJsonAsync("getnetworkinfo"),
            Connections = await ReadJsonAsync("getconnectioncount")
        };

        await node.CallAsync("createwallet", "MIF");
        await node.CallAsync("createwallet", "student");
        string miner = await node.CallAsync("-rpcwallet=MIF", "getnewaddress", "mining", "bech32");
        string recipient = await node.CallAsync("-rpcwallet=student", "getnewaddress", "payment", "bech32");

        // Mine enough blocks for the first coinbase reward to mature.
        await node.CallAsync("generatetoaddress", FormatHeight(settings.BlocksBeforePayment), miner);
        var minerBalances = await ReadJsonAsync("-rpcwallet=MIF", "getbalances");
        var prevouts = await ReadJsonAsync("-rpcwallet=MIF", "listunspent");

        string paymentId = await node.CallAsync("-rpcwallet=MIF", "-named", "sendtoaddress",
            $"address={recipient}",
            FormattableString.Invariant($"amount={settings.PaymentAmountBtc}"),
            FormattableString.Invariant($"fee_rate={settings.FeeRateSatPerVByte}"));
        var before = await ReadPaymentStatusAsync(paymentId);
        if (before.Confirmations != 0 || !before.InMempool)
            throw new InvalidOperationException("The test payment must be in the mempool with zero confirmations before mining.");

        var minedBlocks = await ReadJsonAsync("generatetoaddress", "1", miner);
        string blockHash = minedBlocks[0].GetString()
            ?? throw new InvalidOperationException("Bitcoin Core did not return the mined block hash.");

        var after = await ReadPaymentStatusAsync(paymentId);
        if (after.Confirmations != 1 || after.InMempool)
            throw new InvalidOperationException("The test payment must have one confirmation and be out of the mempool after mining.");

        var block = await ReadBlockAsync(blockHash);
        if (block.TransactionIds.Count != 2 || block.TransactionIds[1] != paymentId)
            throw new InvalidOperationException("The block must contain the mining reward and the test payment.");

        string rawPayment = await node.CallAsync("getrawtransaction", paymentId, "false", blockHash);
        var decodedPayment = await ReadJsonAsync("decoderawtransaction", rawPayment);

        var report = new
        {
            InitialNode = initialNode,
            BlocksBeforePayment = settings.BlocksBeforePayment,
            MinerBalances = minerBalances,
            Recipient = recipient,
            Txid = paymentId,
            Blockhash = blockHash,
            Height = block.Height,
            Before = before,
            After = after,
            RawPayment = rawPayment,
            DecodedPayment = decodedPayment
        };

        var directory = Directory.CreateDirectory(Path.Combine("regtest-json", blockHash));
        string reportPath = Path.Combine(directory.FullName, "lab.json");
        await WriteJsonAsync(Path.Combine(directory.FullName, "prevouts.json"), prevouts);
        await WriteJsonAsync(reportPath, report);

        return new RegtestPayment(block, paymentId, before, after, reportPath);
    }

    private async Task<PaymentStatus> ReadPaymentStatusAsync(string paymentId)
    {
        using var transaction = JsonDocument.Parse(await node.CallAsync("-rpcwallet=student", "gettransaction", paymentId));
        using var mempool = JsonDocument.Parse(await node.CallAsync("getrawmempool"));
        int confirmations = transaction.RootElement.GetProperty("confirmations").GetInt32();
        bool inMempool = mempool.RootElement.EnumerateArray().Any(txid => txid.GetString() == paymentId);

        int mempoolCount = mempool.RootElement.GetArrayLength();

        return new PaymentStatus(confirmations, inMempool, mempoolCount);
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
                before = payment.Before,
                after = payment.After
            } : null
        };

        var exportDirectory = Directory.CreateDirectory("regtest-json");
        string output = Path.Combine(exportDirectory.FullName, $"regtest-block-{block.Height}-{block.Hash[..12]}-rpc.json");
        await WriteJsonAsync(output, report);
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

    private async Task<JsonElement> ReadJsonAsync(params string[] arguments)
    {
        string json = await node.CallAsync(arguments);
        return JsonSerializer.Deserialize<JsonElement>(json);
    }

    private static Task WriteJsonAsync<T>(string path, T report)
    {
        string json = JsonSerializer.Serialize(report, ReportFormat);
        return File.WriteAllTextAsync(path, json + Environment.NewLine);
    }

    private static string FormatHeight(int height) => height.ToString(CultureInfo.InvariantCulture);
}
