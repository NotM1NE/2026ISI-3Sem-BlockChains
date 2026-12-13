using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace RegtestTxidGenerator.Services;

internal sealed class BitcoinCoreNode : IAsyncDisposable
{
    private readonly Process _process;
    private readonly DirectoryInfo _dataDirectory;
    private readonly string _cli;
    private readonly int _port;

    private BitcoinCoreNode(Process process, DirectoryInfo dataDirectory, string cli, int port)
    {
        _process = process;
        _dataDirectory = dataDirectory;
        _cli = cli;
        _port = port;
    }

    internal string Endpoint => $"http://127.0.0.1:{_port}";

    private string CookiePath => Path.Combine(_dataDirectory.FullName, "regtest", ".cookie");

    internal static async Task<BitcoinCoreNode> StartAsync(string binPath, int configuredPort)
    {
        string bin = Path.GetFullPath(binPath);
        string bitcoind = Path.Combine(bin, "bitcoind.exe");
        string bitcoinCli = Path.Combine(bin, "bitcoin-cli.exe");

        if (!File.Exists(bitcoind) || !File.Exists(bitcoinCli))
            throw new FileNotFoundException("The folder must contain bitcoind.exe and bitcoin-cli.exe.");

        int port = configuredPort == 0 ? GetLocalPort() : configuredPort;
        var dataDirectory = Directory.CreateTempSubdirectory("bitcoin-regtest-");
        BitcoinCoreNode? node = null;

        try
        {
            var start = CreateProcessInfo(bitcoind, dataDirectory.FullName, port,
                "-server=1", "-rpcbind=127.0.0.1", "-rpcallowip=127.0.0.1",
                "-listen=0", "-connect=0", "-dnsseed=0");
            var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start bitcoind.");
            node = new BitcoinCoreNode(process, dataDirectory, bitcoinCli, port);
            await node.WaitForCookieAsync();
            return node;
        }
        catch
        {
            if (node is null)
                dataDirectory.Delete(recursive: true);
            else
                await node.DisposeAsync();

            throw;
        }
    }

    internal async Task<string> CallAsync(params string[] arguments)
    {
        var start = CreateProcessInfo(_cli, _dataDirectory.FullName, _port,
            ["-rpcconnect=127.0.0.1", .. arguments]);
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;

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

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_process.HasExited && File.Exists(CookiePath))
                await CallAsync("stop");
        }
        finally
        {
            try
            {
                if (!_process.WaitForExit(5000))
                {
                    _process.Kill();
                    await _process.WaitForExitAsync();
                }
            }
            finally
            {
                _process.Dispose();
                _dataDirectory.Delete(recursive: true);
            }
        }
    }

    private async Task WaitForCookieAsync()
    {
        var timer = Stopwatch.StartNew();
        while (!File.Exists(CookiePath))
        {
            if (_process.HasExited || timer.Elapsed >= TimeSpan.FromSeconds(15))
                throw new InvalidOperationException($"Could not start the regtest node on RPC port {_port}.");

            await Task.Delay(100);
        }
    }

    private static ProcessStartInfo CreateProcessInfo(string executable, string dataDirectory, int port, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
        start.ArgumentList.Add("-regtest");
        start.ArgumentList.Add($"-datadir={dataDirectory}");
        start.ArgumentList.Add($"-rpcport={port}");

        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        return start;
    }

    private static int GetLocalPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
