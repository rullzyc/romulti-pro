using RoMultiPro.Models;
using RoMultiPro.Services;

namespace RoMultiPro;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--self-test"))
        {
            return RunSelfTestAsync().GetAwaiter().GetResult();
        }

        using var singleInstance = new Mutex(true, "RoMultiProOpen_App_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "RoMulti Pro Open sudah berjalan (cek ikon di System Tray pojok kanan bawah).",
                "RoMulti Pro Open",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
            return 0;
        }
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        return 0;
    }

    private static async Task<int> RunSelfTestAsync()
    {
        int failed = 0;
        var lines = new List<string>();
        void Check(string name, bool ok, string detail = "")
        {
            var line = $"{(ok ? "[PASS]" : "[FAIL]")} {name}{(string.IsNullOrEmpty(detail) ? "" : $" — {detail}")}";
            lines.Add(line);
            Console.WriteLine(line);
            if (!ok) failed++;
        }

        var logger = new LoggerService();
        var native = new Win32Native();

        // 1. Client Detector (Corestrap)
        var clients = ClientDetectorService.DetectInstalledClients(new List<RobloxClientInfo>());
        var corestrap = clients.FirstOrDefault(c => c.Id == "corestrap");
        Check("ClientDetector (Corestrap)", corestrap != null && corestrap.Detected, corestrap?.ExePath ?? "not found");

        // 2. Bulk Cookie Parser & Private Server Auto-Split
        var bulk = VaultService.ParseBulkCookies(
            "alt1:_|WARNING:-DO-NOT-SHARE-THIS.1234567890123456789012345678901234567890\n" +
            "alt1:_|WARNING:-DO-NOT-SHARE-THIS.1234567890123456789012345678901234567890\n" +
            "short_bad");
        Check("BulkCookieParser", bulk.Entries.Count == 1 && bulk.DuplicatesRemoved == 1 && bulk.InvalidLines == 1,
            $"entries={bulk.Entries.Count}, dups={bulk.DuplicatesRemoved}, invalid={bulk.InvalidLines}");

        var dummyAccs = Enumerable.Range(1, 4).Select(i => new RobloxAccount { Id = $"{i}", Username = $"User{i}" }).ToList();
        var split = RobloxApiService.SplitAccountsAcrossPrivateServers(
            dummyAccs,
            "https://www.roblox.com/games/2753915549?privateServerLinkCode=AAA\nhttps://www.roblox.com/games/2753915549?privateServerLinkCode=BBB",
            "balanced", 15);
        Check("PrivateServerSplit", split.UniqueValidServers == 2 && split.Assignments.Count == 4,
            $"servers={split.UniqueValidServers}, assignments={split.Assignments.Count}");

        // 3. Live Server Radar API
        var radar = await RobloxApiService.FetchServerRadarAsync("2753915549");
        Check("LiveServerRadarAPI", radar.Count > 0, $"fetched {radar.Count} live server(s) err={RobloxApiService.LastRadarError}");

        // 4. Proxy Bridge Routing + Start/Stop
        bool routeAuth = ProxyBridgeService.ShouldRouteViaProxy("auth.roblox.com");
        bool skipCdn = !ProxyBridgeService.ShouldRouteViaProxy("rbxcdn.com");
        var proxy = new ProxyBridgeService(logger);
        proxy.Start(18899);
        bool proxyRunning = proxy.IsRunning;
        proxy.Stop();
        Check("ProxyBridgeService", routeAuth && skipCdn && proxyRunning, $"port={proxy.Port}");

        // 5. Win32 Native System Metrics & Mutex
        var metrics = native.GetSystemMetrics(0, 0);
        bool mutexOk = native.EnsureMultiInstanceMutex(logger);
        Check("Win32Native (Metrics + Mutex)", metrics.TotalRamGb > 0 && metrics.Drives.Count > 0 && mutexOk,
            $"RAM={metrics.UsedRamGb}/{metrics.TotalRamGb}GB, Drives={metrics.Drives.Count}");

        File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "selftest.log"), lines);
        return failed == 0 ? 0 : 1;
    }
}
