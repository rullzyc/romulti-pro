using System.Text;
using System.Text.Json;
using RoMultiPro.Models;

namespace RoMultiPro.Services;

public sealed class RemoteService
{
    private static readonly HttpClient Http = new(new WinHttpHandler()) { Timeout = TimeSpan.FromSeconds(35) };
    private readonly VaultService _vault;
    private readonly LauncherService _launcher;
    private readonly AfkGuardService _afkGuard;
    private readonly Win32Native _native;
    private readonly LoggerService _logger;
    private CancellationTokenSource? _cts;
    private long _lastUpdateId;

    public RemoteService(VaultService vault, LauncherService launcher, AfkGuardService afkGuard, Win32Native native, LoggerService logger)
    {
        _vault = vault;
        _launcher = launcher;
        _afkGuard = afkGuard;
        _native = native;
        _logger = logger;
    }

    public void Start()
    {
        if (_cts != null) return;
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                var remote = _vault.GetSettings().Remote;
                if (remote.TelegramEnabled && !string.IsNullOrWhiteSpace(remote.TelegramBotToken))
                {
                    await PollTelegramOnceAsync(remote.TelegramBotToken.Trim(), remote.TelegramAllowedChatIds.Trim());
                }
                await Task.Delay(3500, ct).ConfigureAwait(false);
            }
        }, ct);

        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                var remote = _vault.GetSettings().Remote;
                int mins = Math.Max(5, remote.DiscordAlertIntervalMin);
                await Task.Delay(mins * 60 * 1000, ct).ConfigureAwait(false);
                if (!ct.IsCancellationRequested && remote.DiscordEnabled && !string.IsNullOrWhiteSpace(remote.DiscordWebhookUrl))
                {
                    await SendDiscordStatusAsync();
                }
            }
        }, ct);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts = null;
    }

    private async Task PollTelegramOnceAsync(string token, string allowedChatId)
    {
        try
        {
            var body = await Http.GetStringAsync($"https://api.telegram.org/bot{token}/getUpdates?offset={_lastUpdateId + 1}&timeout=10");
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("ok", out var okEl) || !okEl.GetBoolean()) return;
            foreach (var upd in doc.RootElement.GetProperty("result").EnumerateArray())
            {
                _lastUpdateId = upd.GetProperty("update_id").GetInt64();
                if (!upd.TryGetProperty("message", out var msg)) continue;
                string chatId = msg.GetProperty("chat").GetProperty("id").GetInt64().ToString();
                if (!string.IsNullOrEmpty(allowedChatId) && chatId != allowedChatId) continue;
                string text = (msg.TryGetProperty("text", out var t) ? t.GetString() : "")?.Trim() ?? "";
                if (text.StartsWith('/')) await HandleCommandAsync(token, chatId, text.Split(' ')[0].ToLowerInvariant());
            }
        }
        catch { }
    }

    private async Task HandleCommandAsync(string token, string chatId, string cmd)
    {
        if (cmd is "/start" or "/menu")
        {
            await SendTelegramTextAsync(token, chatId,
                "RoMulti Pro Open Remote:\n/status — Live stats\n/ss — Desktop screenshot\n/sleep — Sleep Mode\n/wake — Wake & Tile\n/rotate_next — Rotate batch\n/close_all — Close all Roblox");
        }
        else if (cmd == "/status")
        {
            var accs = _vault.GetAccounts();
            var m = _native.GetSystemMetrics(accs.Count(a => a.Presence == "in_game"), accs.Count(a => a.Sleeping == true));
            await SendTelegramTextAsync(token, chatId,
                $"Accounts: {accs.Count} | In-Game: {m.ActiveInstances}\nCPU: {m.CpuUsagePercent}% | RAM: {m.UsedRamGb}/{m.TotalRamGb} GB");
        }
        else if (cmd == "/ss")
        {
            var ssPath = Path.Combine(Path.GetTempPath(), $"romulti-ss-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}.jpg");
            if (!_native.CaptureDesktopScreenshotJpeg(ssPath))
            {
                await SendTelegramTextAsync(token, chatId, "Screenshot failed.");
                return;
            }
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(chatId), "chat_id");
            form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(ssPath)), "photo", "screenshot.jpg");
            await Http.PostAsync($"https://api.telegram.org/bot{token}/sendPhoto", form);
            try { File.Delete(ssPath); } catch { }
        }
        else if (cmd == "/sleep")
        {
            var s = _vault.GetSettings();
            s.Eco.SleepMode = true;
            _vault.Save();
            _native.ApplyProcessEcoTuning(s.Eco, null, _logger);
            await SendTelegramTextAsync(token, chatId, "Sleep Mode (~0% GPU) enabled.");
        }
        else if (cmd == "/wake")
        {
            var s = _vault.GetSettings();
            s.Eco.SleepMode = false;
            _vault.Save();
            _native.TileRobloxWindows("grid", _logger);
            await SendTelegramTextAsync(token, chatId, "Woke up and tiled Roblox windows.");
        }
        else if (cmd == "/rotate_next")
        {
            await SendTelegramTextAsync(token, chatId, "Rotating to next account batch...");
            await _afkGuard.RotateNextBatchAsync();
        }
        else if (cmd == "/close_all")
        {
            int count = _launcher.CloseAll();
            await SendTelegramTextAsync(token, chatId, $"Closed {count} Roblox process(es).");
        }
    }

    private static async Task SendTelegramTextAsync(string token, string chatId, string text)
    {
        var json = JsonSerializer.Serialize(new { chat_id = chatId, text });
        await Http.PostAsync($"https://api.telegram.org/bot{token}/sendMessage", new StringContent(json, Encoding.UTF8, "application/json"));
    }

    public async Task<bool> SendDiscordStatusAsync()
    {
        var remote = _vault.GetSettings().Remote;
        if (string.IsNullOrWhiteSpace(remote.DiscordWebhookUrl)) return false;
        try
        {
            var accs = _vault.GetAccounts();
            var m = _native.GetSystemMetrics(accs.Count(a => a.Presence == "in_game"), accs.Count(a => a.Sleeping == true));
            var payload = new
            {
                embeds = new[]
                {
                    new
                    {
                        title = "RoMulti Pro Open — Status",
                        color = 15844367,
                        fields = new[]
                        {
                            new { name = "Active Instances", value = $"{m.ActiveInstances}/{accs.Count}", inline = true },
                            new { name = "CPU / RAM", value = $"{m.CpuUsagePercent}% | {m.UsedRamGb}/{m.TotalRamGb} GB", inline = true }
                        }
                    }
                }
            };
            var res = await Http.PostAsync(remote.DiscordWebhookUrl.Trim(), new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
            return res.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
