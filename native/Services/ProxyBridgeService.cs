using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using RoMultiPro.Models;

namespace RoMultiPro.Services;

public sealed class ProxyBridgeService
{
    private static readonly string[] AuthDomains =
    {
        "auth.roblox.com",
        "gamejoin.roblox.com",
        "users.roblox.com",
        "presence.roblox.com",
        "apis.roblox.com",
        "assetgame.roblox.com"
    };

    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private ProxyEndpoint? _activeUpstream;
    private List<ProxyEndpoint> _fallbackPool = new();
    private readonly LoggerService _logger;

    public ProxyBridgeService(LoggerService logger) => _logger = logger;

    public static bool ShouldRouteViaProxy(string hostname)
    {
        var lower = hostname.ToLowerInvariant();
        return AuthDomains.Any(d => lower == d || lower.EndsWith("." + d));
    }

    public bool IsRunning => _listener != null;
    public int Port { get; private set; } = 8899;

    public void SetActiveUpstream(ProxyEndpoint? proxy, List<ProxyEndpoint>? pool = null)
    {
        _activeUpstream = proxy;
        if (pool != null) _fallbackPool = pool;
    }

    public void Start(int port)
    {
        if (_listener != null) return;
        _cts = new CancellationTokenSource();
        for (int offset = 0; offset < 5; offset++)
        {
            int tryPort = port + offset;
            try
            {
                var l = new TcpListener(IPAddress.Loopback, tryPort);
                l.Start();
                _listener = l;
                Port = tryPort;
                _logger.Log("success", "proxy", $"Smart Auth-Only Proxy Bridge listening on 127.0.0.1:{tryPort}");
                _ = Task.Run(() => AcceptLoopAsync(_cts.Token));
                return;
            }
            catch (SocketException)
            {
                // try next port
            }
        }
        _logger.Log("warn", "proxy", $"Proxy Bridge could not bind ports {port}-{port + 4} (already in use); continuing without local bridge.");
    }

    public void Stop()
    {
        _cts?.Cancel();
        _listener?.Stop();
        _listener = null;
        _logger.Log("info", "proxy", "Smart Auth-Only Proxy Bridge stopped");
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener != null)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(ct);
                _ = Task.Run(() => HandleClientAsync(client, ct), ct);
            }
            catch { break; }
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        await using (var stream = client.GetStream())
        {
            var buf = new byte[8192];
            int read = await stream.ReadAsync(buf, ct);
            if (read <= 0) return;

            var headerText = Encoding.ASCII.GetString(buf, 0, read);
            var firstLine = headerText.Split("\r\n")[0];
            var parts = firstLine.Split(' ');
            if (parts.Length < 2) return;

            if (parts[0].Equals("CONNECT", StringComparison.OrdinalIgnoreCase))
            {
                var hostPort = parts[1].Split(':');
                var host = hostPort[0];
                int port = hostPort.Length > 1 && int.TryParse(hostPort[1], out var p) ? p : 443;

                var upstream = _activeUpstream;
                bool useProxy = upstream != null && ShouldRouteViaProxy(host);

                using var target = new TcpClient();
                if (useProxy && upstream != null)
                {
                    ProxyEndpoint? chosen = upstream;
                    try
                    {
                        await target.ConnectAsync(chosen.Host, chosen.Port, ct);
                    }
                    catch
                    {
                        chosen = _fallbackPool.FirstOrDefault(p => p.Id != upstream.Id && p.LastStatus != "dead");
                        if (chosen == null) throw;
                        await target.ConnectAsync(chosen.Host, chosen.Port, ct);
                        _activeUpstream = chosen;
                        _logger.Log("warn", "proxy", $"Circuit Breaker failed over to {chosen.Label} ({chosen.Host}:{chosen.Port})");
                    }
                    var ts = target.GetStream();
                    var authHdr = !string.IsNullOrEmpty(chosen.Username)
                        ? $"Proxy-Authorization: Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes($"{chosen.Username}:{chosen.Password ?? ""}"))}\r\n"
                        : "";
                    var connectReq = $"CONNECT {host}:{port} HTTP/1.1\r\nHost: {host}:{port}\r\n{authHdr}\r\n";
                    await ts.WriteAsync(Encoding.ASCII.GetBytes(connectReq), ct);
                    var respBuf = new byte[1024];
                    await ts.ReadAsync(respBuf, ct);
                    await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 Connection Established\r\n\r\n"), ct);
                    await Task.WhenAny(stream.CopyToAsync(ts, ct), ts.CopyToAsync(stream, ct));
                }
                else
                {
                    await target.ConnectAsync(host, port, ct);
                    var ts = target.GetStream();
                    await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 Connection Established\r\n\r\n"), ct);
                    await Task.WhenAny(stream.CopyToAsync(ts, ct), ts.CopyToAsync(stream, ct));
                }
            }
        }
    }

    public async Task<(string Status, int PingMs)> TestProxyAsync(ProxyEndpoint proxy)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var client = new TcpClient();
            using var cts = new CancellationTokenSource(5000);
            await client.ConnectAsync(proxy.Host, proxy.Port, cts.Token);
            sw.Stop();
            return ("online", (int)sw.ElapsedMilliseconds);
        }
        catch
        {
            sw.Stop();
            return ("dead", 0);
        }
    }
}
