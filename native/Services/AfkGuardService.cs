using RoMultiPro.Models;

namespace RoMultiPro.Services;

public sealed class AfkGuardService
{
    private readonly VaultService _vault;
    private readonly LauncherService _launcher;
    private readonly Win32Native _native;
    private readonly LoggerService _logger;
    private CancellationTokenSource? _cts;
    private int _batchOffset;

    public bool IsRunning => _cts != null && !_cts.IsCancellationRequested;
    public event Action? OnAccountsUpdated;

    public AfkGuardService(VaultService vault, LauncherService launcher, Win32Native native, LoggerService logger)
    {
        _vault = vault;
        _launcher = launcher;
        _native = native;
        _logger = logger;
    }

    public void Start()
    {
        if (IsRunning) return;
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        _native.SetPcAntiSleep(true);
        _logger.Log("success", "afk", "24/7 AFK Guard, PC Anti-Sleep & Dual-Sensor Watchdog started");

        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                int rotMin = Math.Max(5, _vault.GetSettings().AfkGuard.RotationIntervalMin);
                await Task.Delay(rotMin * 60 * 1000, ct).ConfigureAwait(false);
                if (!ct.IsCancellationRequested && _vault.GetSettings().AfkGuard.BatchRotationEnabled && IsWithinSchedule(_vault.GetSettings().AfkGuard))
                    await RotateNextBatchAsync();
            }
        }, ct);

        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                int pollSec = Math.Max(15, _vault.GetSettings().AfkGuard.PresencePollIntervalSec);
                await Task.Delay(pollSec * 1000, ct).ConfigureAwait(false);
                if (!ct.IsCancellationRequested) await RunWatchdogTickAsync();
            }
        }, ct);

        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                int afkSec = Math.Max(30, _vault.GetSettings().AfkGuard.AntiAfkIntervalSec);
                await Task.Delay(afkSec * 1000, ct).ConfigureAwait(false);
                if (!ct.IsCancellationRequested) RunAntiAfkTick();
            }
        }, ct);

        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                int sweepMin = Math.Max(1, _vault.GetSettings().Eco.StandbyRamSweepIntervalMin);
                await Task.Delay(sweepMin * 60 * 1000, ct).ConfigureAwait(false);
                if (!ct.IsCancellationRequested) _native.SweepStandbyRam(_logger);
            }
        }, ct);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts = null;
        _native.SetPcAntiSleep(false);
        _logger.Log("info", "afk", "24/7 AFK Guard stopped");
    }

    private static bool IsWithinSchedule(AfkGuardSettings s)
    {
        if (!s.Schedule24hEnabled) return true;
        int hour = DateTime.Now.Hour;
        return s.ScheduleStartHour <= s.ScheduleEndHour
            ? (hour >= s.ScheduleStartHour && hour < s.ScheduleEndHour)
            : (hour >= s.ScheduleStartHour || hour < s.ScheduleEndHour);
    }

    private async Task RunWatchdogTickAsync()
    {
        var settings = _vault.GetSettings();
        if (!settings.AfkGuard.Enabled) return;

        var active = _vault.GetAccounts().Where(a => a.Presence is "in_game" or "frozen").ToList();
        if (active.Count == 0) return;

        var osProcs = _native.ListRobloxProcesses().ToDictionary(p => p.Pid, p => p);
        var sampleCookie = active[0].Cookie;
        var presenceMap = !string.IsNullOrEmpty(sampleCookie)
            ? await RobloxApiService.FetchPresenceBatchAsync(sampleCookie, active.Select(a => a.UserId).ToList())
            : new Dictionary<long, string>();

        foreach (var acc in active)
        {
            RunningRobloxProc? osProc = acc.Pid.HasValue && osProcs.TryGetValue(acc.Pid.Value, out var found) ? found : null;
            if (osProc != null) acc.MemoryMb = osProc.MemoryMb;

            bool dead = acc.Pid.HasValue && osProc == null;
            bool frozen = osProc != null && !osProc.Responding;
            bool apiOffline = presenceMap.TryGetValue(acc.UserId, out var apiState) && apiState == "offline";

            if ((dead || frozen || apiOffline) && settings.AfkGuard.AutoRejoinOnError && !string.IsNullOrEmpty(acc.LastPlaceId))
            {
                string reason = dead ? "process exited" : frozen ? "window frozen" : "presence offline";
                _logger.Log("warn", "afk", $"Dual-Sensor detected {acc.Username} {reason} — rejoining...");
                await _launcher.LaunchSingleAsync(acc, acc.LastPlaceId, acc.LastJobId, acc.PrivateServerLink);
            }
        }
        _vault.Save();
        OnAccountsUpdated?.Invoke();
    }

    private void RunAntiAfkTick()
    {
        var settings = _vault.GetSettings();
        if (!settings.AfkGuard.Enabled || !settings.AfkGuard.AntiAfkEngineV3) return;
        var pids = _vault.GetAccounts().Where(a => a.Presence == "in_game" && a.Pid.HasValue).Select(a => a.Pid!.Value).ToList();
        if (pids.Count > 0)
        {
            _native.SendAntiAfkPulse(pids);
            _logger.Log("info", "afk", $"Anti-AFK Engine v3 pulse sent to {pids.Count} instance(s)");
        }
    }

    public async Task RotateNextBatchAsync()
    {
        var settings = _vault.GetSettings();
        var accounts = _vault.GetAccounts();
        if (accounts.Count == 0) return;

        int batchSize = Math.Max(1, settings.AfkGuard.BatchSize);
        _launcher.CloseAll();
        _batchOffset = (_batchOffset + batchSize) % accounts.Count;
        var batch = new List<RobloxAccount>();
        for (int i = 0; i < Math.Min(batchSize, accounts.Count); i++)
            batch.Add(accounts[(_batchOffset + i) % accounts.Count]);

        var placeId = batch.FirstOrDefault(a => !string.IsNullOrEmpty(a.LastPlaceId))?.LastPlaceId;
        if (string.IsNullOrEmpty(placeId))
        {
            _logger.Log("warn", "afk", "Batch rotation skipped: no saved PlaceId on accounts");
            return;
        }
        _logger.Log("info", "afk", $"Rotating to next batch of {batch.Count} account(s)");
        await _launcher.LaunchWaveAsync(batch, new LaunchWaveConfig { PlaceId = placeId });
    }
}
