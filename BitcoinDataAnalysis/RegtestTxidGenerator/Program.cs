using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace RegtestTxidGenerator;

public class Program
{
    static async Task<int> Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("Usage: RegtestTxidGenerator <Bitcoin Core bin folder>");
            return 1;
        }

        var bin = Path.GetFullPath(args[0]);
        var bitcoind = Path.Combine(bin, "bitcoind.exe");
        var bitcoinCli = Path.Combine(bin, "bitcoin-cli.exe");

        if (!File.Exists(bitcoind) || !File.Exists(bitcoinCli))
        {
            Console.Error.WriteLine("The folder must contain bitcoind.exe and bitcoin-cli.exe.");
            return 1;
        }

        try
        {
            await RunRegtest(bitcoind, bitcoinCli);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }

        static async Task RunRegtest(string bitcoind, string bitcoinCli)
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();

            string rpcPort = $"-rpcport={port}";
            var dataDirectory = Directory.CreateTempSubdirectory("bitcoin-regtest-");
            var dataArgument = $"-datadir={dataDirectory.FullName}";

            var nodeStart = new ProcessStartInfo(bitcoind)
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var argument in new[]
            {
        "-regtest", dataArgument, rpcPort, "-server=1", "-rpcbind=127.0.0.1", "-rpcallowip=127.0.0.1",
        "-listen=0", "-connect=0", "-dnsseed=0"
    })
            {
                nodeStart.ArgumentList.Add(argument);
            }

            string cookiePath = Path.Combine(dataDirectory.FullName, "regtest", ".cookie");

            async Task<string> Rpc(params string[] arguments)
            {
                var start = new ProcessStartInfo(bitcoinCli)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                start.ArgumentList.Add("-regtest");
                start.ArgumentList.Add(dataArgument);
                start.ArgumentList.Add(rpcPort);
                start.ArgumentList.Add("-rpcconnect=127.0.0.1");

                foreach (var argument in arguments)
                {
                    start.ArgumentList.Add(argument);
                }

                using var cli = Process.Start(start) ?? throw new InvalidOperationException("Could not start bitcoin-cli.");
                var output = cli.StandardOutput.ReadToEndAsync();
                var error = cli.StandardError.ReadToEndAsync();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));

                try
                {
                    await cli.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException)
                {
                    if (!cli.HasExited)
                    {
                        cli.Kill();
                        await cli.WaitForExitAsync();
                    }

                    throw new TimeoutException("bitcoin-cli did not respond within 30 seconds.");
                }

                if (cli.ExitCode != 0)
                    throw new InvalidOperationException((await error).Trim());

                return (await output).Trim();
            }

            try
            {
                using var node = Process.Start(nodeStart) ?? throw new InvalidOperationException("Could not start bitcoind.");
                try
                {
                    var startupTimer = Stopwatch.StartNew();
                    while (!File.Exists(cookiePath))
                    {
                        if (node.HasExited || startupTimer.Elapsed >= TimeSpan.FromSeconds(15))
                        {
                            throw new InvalidOperationException($"Could not start the regtest node on RPC port {port}.");
                        }

                        await Task.Delay(100);
                    }

                    await Rpc("-rpcwait", "-rpcwaittimeout=15", "createwallet", "miner");
                    await Rpc("createwallet", "student");

                    var miner = await Rpc("-rpcwallet=miner", "getnewaddress");
                    var recipient = await Rpc("-rpcwallet=student", "getnewaddress");

                    // Mine until the first reward can be spent, then create the payment.
                    await Rpc("generatetoaddress", "110", miner);
                    var paymentId = await Rpc("-rpcwallet=miner", "-named", "sendtoaddress",
                        $"address={recipient}", "amount=1", "fee_rate=2");

                    await Rpc("generatetoaddress", "1", miner);
                    var blockHash = await Rpc("getbestblockhash");
                    var blockJson = await Rpc("getblock", blockHash, "1");

                    using var block = JsonDocument.Parse(blockJson);
                    var transactionIds = block.RootElement.GetProperty("tx").Deserialize<string[]>();

                    if (transactionIds is null || transactionIds.Length != 2 || transactionIds[1] != paymentId)
                        throw new InvalidOperationException("The block must contain the mining reward and the test payment.");

                    await InspectBlocks(Rpc, block.RootElement.GetProperty("height").GetInt32(), paymentId);
                }
                finally
                {
                    if (!node.HasExited)
                    {
                        try
                        {
                            if (File.Exists(cookiePath))
                                await Rpc("stop");
                        }
                        finally
                        {
                            if (!node.WaitForExit(5000))
                            {
                                node.Kill();
                                await node.WaitForExitAsync();
                            }
                        }
                    }
                }
            }
            finally
            {
                dataDirectory.Delete(recursive: true);
            }
        }
    }

    private static async Task InspectBlocks(Func<string[], Task<string>> rpc, int tipHeight, string paymentId)
    {
        Console.WriteLine($"Regtest paruoštas. Bandomasis 1 BTC mokėjimas patvirtintas bloke #{tipHeight}.");

        while (true)
        {
            Console.Write($"Įrašyk bloko aukštį (0–{tipHeight}, q = baigti): ");
            string? choice = Console.ReadLine()?.Trim();
            if (choice is null || choice.Equals("q", StringComparison.OrdinalIgnoreCase))
                return;

            if (!int.TryParse(choice, out int height) || height < 0 || height > tipHeight)
            {
                Console.WriteLine($"Įrašyk skaičių nuo 0 iki {tipHeight}.");
                continue;
            }

            string hash = await rpc(["getblockhash", height.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
            using var block = JsonDocument.Parse(await rpc(["getblock", hash, "1"]));
            string? merkleRoot = block.RootElement.GetProperty("merkleroot").GetString();
            var transactions = block.RootElement.GetProperty("tx");

            Console.WriteLine($"\nBlokas #{height}");
            Console.WriteLine($"Bloko hash: {hash}");
            Console.WriteLine($"Merkle šaknis: {merkleRoot}");
            Console.WriteLine($"Transakcijų ID ({transactions.GetArrayLength()}):");

            int position = 0;
            foreach (var transaction in transactions.EnumerateArray())
            {
                string? txid = transaction.GetString();
                string label = position == 0 ? "coinbase (kasimo atlygis)" : "transakcija";
                if (txid == paymentId)
                    label = "bandomasis 1 BTC mokėjimas";

                Console.WriteLine($"  {++position}. {label}: {txid}");
            }

            Console.WriteLine();
        }
    }
}

