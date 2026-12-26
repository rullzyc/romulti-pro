using System.Diagnostics;
using System.Web;
using RoMultiPro.Models;

namespace RoMultiPro.Services;

public sealed class LauncherService
{
    private readonly VaultService _vault;
    private readonly Win32Native _native;
    private readonly ProxyBridgeService _proxyBridge;
    private readonly LoggerService _logger;
    private bool _cancelRequested;
    private LaunchProgress _progress = new();

    public event Action<LaunchProgress>? OnProgress;
    public event Action? OnAccountsUpdated;

    public LauncherService(VaultService vault, Win32Native native, ProxyBridgeService proxyBridge, LoggerService logger)
    {
        _vault = vault;
        _native = native;
        _proxyBridge = proxyBridge;
        _logger = logger;
    }

    public LaunchProgress GetProgress() => new()
    {
        Active = _progress.Active,
        Total = _progress.Total,
        Completed = _progress.Completed,
        CurrentAccount = _progress.CurrentAccount,
        BreatherRemainingSec = _progress.BreatherRemainingSec,
        Cancelled = _progress.Cancelled,
        Message = _progress.Message
    };

    public void CancelWave()
    {
        if (!_progress.Active) return;
        _cancelRequested = true;
        _progress.Cancelled = true;
        _progress.Message = "Cancelling launch wave...";
        OnProgress?.Invoke(GetProgress());
        _logger.Log("warn", "launcher", "Launch wave cancellation requested");
    }

    private string ResolveClientExe(RobloxAccount acc)
    {
        var settings = _vault.GetSettings();
        var clients = ClientDetectorService.DetectInstalledClients(settings.CustomClients);
        var chosenId = !string.IsNullOrEmpty(acc.CustomClientId) ? acc.CustomClientId : settings.SelectedClientId;
        var match = clients.FirstOrDefault(c => c.Id == chosenId && c.Detected)
            ?? clients.FirstOrDefault(c => c.Detected);
        var exe = match?.ExePath ?? "RobloxPlayerBeta.exe";

        // If a bootstrapper (Corestrap/Bloxstrap/Fishstrap) is selected, prefer its installed RobloxPlayerBeta.exe
        // so multi-instance mutex & PID tracking work directly without bootstrapper single-instance locks.
        var dir = Path.GetDirectoryName(exe);
        if (!string.IsNullOrEmpty(dir) && !Path.GetFileName(exe).Equals("RobloxPlayerBeta.exe", StringComparison.OrdinalIgnoreCase))
        {
            var versionsDir = Path.Combine(dir, "Versions");
            if (Directory.Exists(versionsDir))
            {
                var latest = Directory.GetDirectories(versionsDir, "version-*")
                    .Select(d => new { Exe = Path.Combine(d, "RobloxPlayerBeta.exe"), Mtime = Directory.GetLastWriteTimeUtc(d) })
                    .Where(x => File.Exists(x.Exe))
                    .OrderByDescending(x => x.Mtime)
                    .FirstOrDefault();
                if (latest != null) return latest.Exe;
            }
        }
        return exe;
    }

    private static string BuildLaunchUri(string ticket, string? placeId, string? jobId, string? privateServerLink)
    {
        long launchTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        int tracker = Random.Shared.Next(100000000, 999999999);

        if (string.IsNullOrWhiteSpace(placeId))
        {
            return $"roblox-player:1+launchmode:app+gameinfo:{ticket}+launchtime:{launchTime}" +
                   $"+browsertrackerid:{tracker}+robloxLocale:en_us+gameLocale:en_us+channel:production";
        }

        string placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request=RequestGame&placeId={placeId.Trim()}&isPlayTogetherGame=false";

        if (!string.IsNullOrWhiteSpace(privateServerLink) && Uri.TryCreate(privateServerLink, UriKind.Absolute, out var uri))
        {
            var q = HttpUtility.ParseQueryString(uri.Query);
            var accessCode = q["privateServerLinkCode"];
            var linkCode = q["code"];
            if (!string.IsNullOrEmpty(accessCode))
                placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request=RequestPrivateGame&placeId={placeId.Trim()}&accessCode={Uri.EscapeDataString(accessCode)}";
            else if (!string.IsNullOrEmpty(linkCode))
                placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request=RequestPrivateGame&placeId={placeId.Trim()}&linkCode={Uri.EscapeDataString(linkCode)}";
        }
        else if (!string.IsNullOrEmpty(jobId))
        {
            placeLauncherUrl = $"https://assetgame.roblox.com/game/PlaceLauncher.ashx?request=RequestGameJob&placeId={placeId.Trim()}&gameId={Uri.EscapeDataString(jobId)}";
        }

        return $"roblox-player:1+launchmode:play+gameinfo:{ticket}+launchtime:{launchTime}" +
               $"+placelauncherurl:{Uri.EscapeDataString(placeLauncherUrl)}+browsertrackerid:{tracker}" +
               "+robloxLocale:en_us+gameLocale:en_us+channel:production";
    }

    public async Task<(bool Ok, string? Error)> LaunchSingleAsync(RobloxAccount acc, string placeId, string? jobId = null, string? privateServerLink = null)
    {
        var settings = _vault.GetSettings();
        if (_native.IsRobloxUpdating())
        {
            const string msg = "Anti-Launcher-Spam Brake: Roblox is currently updating. Launch paused.";
            _logger.Log("warn", "launcher", msg);
            return (false, msg);
        }

        _native.EnsureMultiInstanceMutex(_logger);
        acc.Presence = "launching";
        acc.LastPlaceId = string.IsNullOrWhiteSpace(placeId) ? null : placeId.Trim();
        acc.LastJobId = jobId;
        _vault.UpsertAccount(acc);
        OnAccountsUpdated?.Invoke();

        var (ticket, err) = await RobloxApiService.GetAuthTicketAsync(acc.Cookie);
        if (string.IsNullOrEmpty(ticket))
        {
            acc.Presence = "offline";
            _vault.UpsertAccount(acc);
            OnAccountsUpdated?.Invoke();
            _logger.Log("error", "launcher", $"Failed auth ticket for {acc.Username}: {err}");
            return (false, err);
        }

        var clientExe = ResolveClientExe(acc);
        _native.ApplyClientAppSettingsFFlags(clientExe, settings.Eco, _logger);
        var uri = BuildLaunchUri(ticket, placeId, jobId, privateServerLink ?? acc.PrivateServerLink);

        try
        {
            var psi = new ProcessStartInfo(clientExe, uri) { UseShellExecute = false };
            var proc = Process.Start(psi);
            acc.Presence = string.IsNullOrWhiteSpace(placeId) ? "online" : "in_game";
            acc.Pid = proc?.Id;
            acc.LastHeartbeat = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            _vault.UpsertAccount(acc);
            OnAccountsUpdated?.Invoke();
            _logger.Log("success", "launcher", $"Launched {acc.Username} via {Path.GetFileName(clientExe)} (PID={proc?.Id})");
            return (true, null);
        }
        catch (Exception ex)
        {
            acc.Presence = "offline";
            _vault.UpsertAccount(acc);
            OnAccountsUpdated?.Invoke();
            _logger.Log("error", "launcher", $"Failed spawning {acc.Username}: {ex.Message}");
            return (false, ex.Message);
        }
    }

    public async Task LaunchWaveAsync(List<RobloxAccount> accounts, LaunchWaveConfig config)
    {
        if (_progress.Active) throw new InvalidOperationException("A launch wave is already running.");
        _cancelRequested = false;
        var proxies = _vault.GetProxies();
        var splitMap = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(config.PrivateServerLinksRaw))
        {
            var split = RobloxApiService.SplitAccountsAcrossPrivateServers(accounts, config.PrivateServerLinksRaw, config.SplitMode, config.MaxPerServer);
            foreach (var a in split.Assignments) splitMap[a.AccountId] = a.CanonicalLink;
        }

        _progress = new LaunchProgress { Active = true, Total = accounts.Count, Message = $"Starting wave for {accounts.Count} account(s)..." };
        OnProgress?.Invoke(GetProgress());

        int waveSize = Math.Max(1, config.WaveSize);
        int spacingMs = Math.Max(500, config.AdaptiveSpacingMs);

        for (int i = 0; i < accounts.Count; i++)
        {
            if (_cancelRequested) break;
            if (config.AntiLauncherSpamBrake && _native.IsRobloxUpdating())
            {
                _progress.Message = "Paused by Anti-Launcher-Spam Brake (Roblox updating)...";
                OnProgress?.Invoke(GetProgress());
                await Task.Delay(5000);
                i--;
                continue;
            }

            var acc = accounts[i];
            if (!string.IsNullOrEmpty(acc.ProxyId))
                _proxyBridge.SetActiveUpstream(proxies.FirstOrDefault(p => p.Id == acc.ProxyId), proxies);
            else if (proxies.Count > 0)
                _proxyBridge.SetActiveUpstream(proxies[i % proxies.Count], proxies);

            _progress.CurrentAccount = acc.Username;
            _progress.Message = $"Launching {acc.Username} ({i + 1}/{accounts.Count})...";
            OnProgress?.Invoke(GetProgress());

            splitMap.TryGetValue(acc.Id, out var psLink);
            await LaunchSingleAsync(acc, config.PlaceId, config.JobId, psLink);
            _progress.Completed = i + 1;
            OnProgress?.Invoke(GetProgress());

            if (i + 1 < accounts.Count && !_cancelRequested)
            {
                if ((i + 1) % waveSize == 0 && config.WaveBreatherSec > 0)
                {
                    for (int sec = config.WaveBreatherSec; sec > 0 && !_cancelRequested; sec--)
                    {
                        _progress.BreatherRemainingSec = sec;
                        _progress.Message = $"45s IP Wave Breather: {sec}s remaining...";
                        OnProgress?.Invoke(GetProgress());
                        await Task.Delay(1000);
                    }
                    _progress.BreatherRemainingSec = 0;
                }
                else
                {
                    await Task.Delay(spacingMs);
                }
            }
        }

        _progress.Active = false;
        _progress.CurrentAccount = null;
        _progress.Message = _cancelRequested ? "Wave cancelled." : $"Wave complete ({_progress.Completed}/{_progress.Total}).";
        OnProgress?.Invoke(GetProgress());
    }

    public int CloseAll()
    {
        int closed = _native.CloseAllRobloxProcesses(_logger);
        foreach (var acc in _vault.GetAccounts())
        {
            if (acc.Presence != "offline")
            {
                acc.Presence = "offline";
                acc.Pid = null;
                acc.Sleeping = false;
                _vault.UpsertAccount(acc);
            }
        }
        OnAccountsUpdated?.Invoke();
        return closed;
    }

    public bool CloseSingle(string? accountId, int? pid)
    {
        var acc = !string.IsNullOrEmpty(accountId) ? _vault.GetAccountById(accountId) : null;
        int? targetPid = pid is > 0 ? pid : acc?.Pid;
        if (!targetPid.HasValue) return false;

        bool ok = _native.CloseProcessByPid(targetPid.Value, _logger);
        if (acc == null)
            acc = _vault.GetAccounts().FirstOrDefault(a => a.Pid == targetPid.Value);

        if (acc != null)
        {
            acc.Presence = "offline";
            acc.Pid = null;
            acc.Sleeping = false;
            _vault.UpsertAccount(acc);
            OnAccountsUpdated?.Invoke();
        }
        return ok;
    }
}
