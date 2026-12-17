using System.Globalization;
using System.Text.Json;
using RegtestTxidGenerator.Models;
using RegtestTxidGenerator.Models.Settings;

namespace RegtestTxidGenerator.Services;

internal sealed class RegtestLab(BitcoinCoreNode node, RegtestSettings settings)
{
    private static readonly JsonSerializerOptions ReportFormat = new() { WriteIndented = true };

    internal async Task<(int Height, string PaymentId)> PrepareAsync()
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
        await node.CallAsync("generatetoaddress", "1", miner);

        var block = await ReadBlockAsync(await node.CallAsync("getbestblockhash"));
        if (block.TransactionIds.Count != 2 || block.TransactionIds[1] != paymentId)
            throw new InvalidOperationException("The block must contain the mining reward and the test payment.");

        return (block.Height, paymentId);
    }

    internal async Task<RegtestBlock> GetBlockAsync(int height)
    {
        string hash = await node.CallAsync("getblockhash", FormatHeight(height));
        return await ReadBlockAsync(hash);
    }

    internal async Task<string> ExportBlockAsync(RegtestBlock block)
    {
        using var header = JsonDocument.Parse(await node.CallAsync("getblockheader", block.Hash, "true"));
        string rawHeader = await node.CallAsync("getblockheader", block.Hash, "false");
        var report = new
        {
            blockhash = block.Hash,
            height = block.Height,
            endpoint = node.Endpoint,
            header = header.RootElement,
            raw_header = rawHeader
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
