using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using RoMultiPro.Models;
using RoMultiPro.Services;

namespace RoMultiPro;

public sealed class MainForm : Form
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly LoggerService _logger = new();
    private readonly Win32Native _native = new();
    private readonly VaultService _vault = new();
    private readonly ProxyBridgeService _proxyBridge;
    private readonly LauncherService _launcher;
    private readonly AfkGuardService _afkGuard;
    private readonly RemoteService _remote;
    private readonly WebView2 _webView = new() { Dock = DockStyle.Fill };
    private readonly NotifyIcon _tray;
    private bool _isQuitting;
    private bool _autoClickerActive;
    private System.Threading.Timer? _clickerTimer;
    private bool _macroPlaying;
    private CancellationTokenSource? _macroCts;
    private readonly List<(int X, int Y, Color ExpectedColor)> _macroSteps = new();

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_F6 = 1001;
    private const int HOTKEY_F8 = 1002;
    private const int HOTKEY_F9 = 1003;
    private const int HOTKEY_F10 = 1004;

    public MainForm()
    {
        Text = "RoMulti Pro Open v3.0 (Native x64)";
        Width = 1320;
        Height = 840;
        MinimumSize = new Size(1020, 680);
        BackColor = Color.FromArgb(6, 7, 10);
        StartPosition = FormStartPosition.CenterScreen;

        _proxyBridge = new ProxyBridgeService(_logger);
        _launcher = new LauncherService(_vault, _native, _proxyBridge, _logger);
        _afkGuard = new AfkGuardService(_vault, _launcher, _native, _logger);
        _remote = new RemoteService(_vault, _launcher, _afkGuard, _native, _logger);

        _logger.OnLog += entry => BroadcastEvent("event:log", entry);
        _launcher.OnAccountsUpdated += () => BroadcastEvent("event:accounts-updated", _vault.GetAccounts());
        _launcher.OnProgress += prog => BroadcastEvent("event:launch-progress", prog);
        _afkGuard.OnAccountsUpdated += () => BroadcastEvent("event:accounts-updated", _vault.GetAccounts());

        Controls.Add(_webView);

        var trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Open RoMulti Pro", null, (_, _) => { Show(); WindowState = FormWindowState.Normal; Activate(); });
        trayMenu.Items.Add("Close All Roblox", null, (_, _) => _launcher.CloseAll());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Quit", null, (_, _) => { _isQuitting = true; Close(); });

        _tray = new NotifyIcon
        {
            Text = "RoMulti Pro Open",
            Icon = SystemIcons.Application,
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        _tray.DoubleClick += (_, _) => { Show(); WindowState = FormWindowState.Normal; Activate(); };

        Load += async (_, _) => await InitAsync();
        FormClosing += OnFormClosing;
    }

    private async Task InitAsync()
    {
        var userDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RoMultiProOpen", "WebView2");
        var env = await CoreWebView2Environment.CreateAsync(null, userDataDir);
        await _webView.EnsureCoreWebView2Async(env);

        _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
        _webView.CoreWebView2.AddWebResourceRequestedFilter("https://app.romulti.local/*", CoreWebView2WebResourceContext.All);
        _webView.CoreWebView2.WebResourceRequested += OnWebResourceRequested;
        _webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
        _webView.CoreWebView2.Navigate("https://app.romulti.local/index.html");

        RegisterHotKey(Handle, HOTKEY_F6, 0, (uint)Keys.F6);
        RegisterHotKey(Handle, HOTKEY_F8, 0, (uint)Keys.F8);
        RegisterHotKey(Handle, HOTKEY_F9, 0, (uint)Keys.F9);
        RegisterHotKey(Handle, HOTKEY_F10, 0, (uint)Keys.F10);

        var settings = _vault.GetSettings();
        if (settings.AuthOnlyProxyBridge) _proxyBridge.Start(settings.ProxyBridgePort);
        if (settings.AfkGuard.Enabled) _afkGuard.Start();
        _remote.Start();
        _logger.Log("success", "system", "RoMulti Pro Open v3.0 (Native x64) initialized");
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (id == HOTKEY_F6) ToggleAutoClicker();
            else if (id == HOTKEY_F8)
            {
                if (_vault.GetSettings().Automation.FocusSyncEnabled)
                {
                    int synced = _native.SyncClickAcrossRobloxWindows();
                    _logger.Log("info", "afk", $"Focus Sync [F8] broadcast click to {synced} Roblox window(s)");
                }
                else
                {
                    _native.TileRobloxWindows("grid", _logger);
                }
            }
            else if (id == HOTKEY_F9) RecordMacroStep();
            else if (id == HOTKEY_F10) ToggleMacroPlayback();
        }
        base.WndProc(ref m);
    }

    private void ToggleAutoClicker()
    {
        var s = _vault.GetSettings().Automation;
        if (!s.AutoClickerEnabled) return;
        _autoClickerActive = !_autoClickerActive;
        _clickerTimer?.Dispose();
        _clickerTimer = null;
        if (_autoClickerActive)
        {
            int cps = Math.Clamp(s.AutoClickerCps, 1, 50);
            int ms = Math.Max(20, 1000 / cps);
            _clickerTimer = new System.Threading.Timer(_ => _native.SendAutoClickPulse(), null, 0, ms);
            _logger.Log("info", "afk", $"Auto Clicker [F6] STARTED ({cps} CPS)");
        }
        else
        {
            _logger.Log("info", "afk", "Auto Clicker [F6] STOPPED");
        }
    }

    private void RecordMacroStep()
    {
        var pt = _native.GetMouseScreenPos();
        var col = _native.GetScreenPixelColor(pt.X, pt.Y);
        _macroSteps.Add((pt.X, pt.Y, col));
        _logger.Log("info", "afk", $"Macro [F9] recorded step #{_macroSteps.Count} at ({pt.X},{pt.Y}) RGB({col.R},{col.G},{col.B})");
    }

    private void ToggleMacroPlayback()
    {
        if (_macroPlaying)
        {
            _macroPlaying = false;
            _macroCts?.Cancel();
            _logger.Log("info", "afk", "Macro [F10] STOPPED");
            return;
        }
        if (_macroSteps.Count == 0)
        {
            _logger.Log("warn", "afk", "Macro [F10]: press F9 over target positions first to record steps");
            return;
        }
        _macroPlaying = true;
        _macroCts = new CancellationTokenSource();
        var ct = _macroCts.Token;
        _logger.Log("success", "afk", $"Macro [F10] STARTED ({_macroSteps.Count} step(s))");
        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                foreach (var step in _macroSteps.ToList())
                {
                    if (ct.IsCancellationRequested) break;
                    _native.ClickAt(step.X, step.Y);
                    await Task.Delay(600, ct).ConfigureAwait(false);
                }
                await Task.Delay(1000, ct).ConfigureAwait(false);
            }
        }, ct);
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_isQuitting && _vault.GetSettings().MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        _clickerTimer?.Dispose();
        _macroCts?.Cancel();
        UnregisterHotKey(Handle, HOTKEY_F6);
        UnregisterHotKey(Handle, HOTKEY_F8);
        UnregisterHotKey(Handle, HOTKEY_F9);
        UnregisterHotKey(Handle, HOTKEY_F10);
        _afkGuard.Stop();
        _proxyBridge.Stop();
        _remote.Stop();
        _tray.Visible = false;
        _tray.Dispose();
    }

    private void OnWebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var uri = new Uri(e.Request.Uri);
        var rel = uri.AbsolutePath.TrimStart('/');
        if (string.IsNullOrEmpty(rel)) rel = "index.html";
        var targetKey = ("dist/" + rel).Replace('\\', '/');

        var asm = Assembly.GetExecutingAssembly();
        var actualName = asm.GetManifestResourceNames()
            .FirstOrDefault(n => string.Equals(n.Replace('\\', '/'), targetKey, StringComparison.OrdinalIgnoreCase));
        var stream = actualName != null ? asm.GetManifestResourceStream(actualName) : null;
        if (stream == null)
        {
            var diskPath = Path.Combine(AppContext.BaseDirectory, "dist", rel.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(diskPath)) stream = File.OpenRead(diskPath);
        }
        if (stream == null) return;

        string mime = Path.GetExtension(rel).ToLowerInvariant() switch
        {
            ".html" => "text/html; charset=utf-8",
            ".js" => "application/javascript; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".svg" => "image/svg+xml",
            ".png" => "image/png",
            ".json" => "application/json",
            _ => "application/octet-stream"
        };
        e.Response = _webView.CoreWebView2.Environment.CreateWebResourceResponse(stream, 200, "OK", $"Content-Type: {mime}");
    }

    private void BroadcastEvent(string eventName, object payload)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            var json = JsonSerializer.Serialize(new { @event = eventName, payload }, JsonOpts);
            BeginInvoke(() =>
            {
                if (!IsDisposed && _webView.CoreWebView2 != null)
                    _webView.CoreWebView2.PostWebMessageAsJson(json);
            });
        }
        catch { }
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        int id = 0;
        try
        {
            using var doc = JsonDocument.Parse(e.TryGetWebMessageAsString());
            id = doc.RootElement.GetProperty("id").GetInt32();
            string method = doc.RootElement.GetProperty("method").GetString() ?? "";
            var args = doc.RootElement.GetProperty("args");

            object? result = await DispatchAsync(method, args);
            var respJson = JsonSerializer.Serialize(new { id, result }, JsonOpts);
            _webView.CoreWebView2.PostWebMessageAsJson(respJson);
        }
        catch (Exception ex)
        {
            if (id > 0 && _webView.CoreWebView2 != null)
            {
                var errJson = JsonSerializer.Serialize(new { id, error = ex.Message }, JsonOpts);
                _webView.CoreWebView2.PostWebMessageAsJson(errJson);
            }
        }
    }

    private string ArgStr(JsonElement args, int idx, string fallback = "") =>
        args.GetArrayLength() > idx && args[idx].ValueKind == JsonValueKind.String ? (args[idx].GetString() ?? fallback) : fallback;

    private int ArgInt(JsonElement args, int idx, int fallback = 0) =>
        args.GetArrayLength() > idx && args[idx].ValueKind == JsonValueKind.Number ? args[idx].GetInt32() : fallback;

    private bool ArgBool(JsonElement args, int idx, bool fallback = false) =>
        args.GetArrayLength() > idx && args[idx].ValueKind is JsonValueKind.True or JsonValueKind.False ? args[idx].GetBoolean() : fallback;

    private async Task<object?> DispatchAsync(string method, JsonElement args)
    {
        switch (method)
        {
            case "getAccounts": return _vault.GetAccounts();
            case "addAccountByCookie":
            {
                string cookie = ArgStr(args, 0).Trim();
                string team = ArgStr(args, 1, "Default");
                var check = await RobloxApiService.ValidateCookieAsync(cookie);
                if (!check.Valid) return new { ok = false, error = check.Error ?? "Invalid cookie" };
                var acc = _vault.UpsertAccount(new RobloxAccount
                {
                    Id = Guid.NewGuid().ToString(),
                    Username = check.Username,
                    DisplayName = check.DisplayName,
                    UserId = check.UserId,
                    Cookie = cookie,
                    AvatarUrl = check.AvatarUrl,
                    Team = team,
                    Presence = "offline",
                    AddedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                });
                BroadcastEvent("event:accounts-updated", _vault.GetAccounts());
                _logger.Log("success", "vault", $"Added account: {acc.Username}");
                return new { ok = true, account = acc };
            }
            case "bulkImportCookies":
            {
                string raw = ArgStr(args, 0);
                string team = ArgStr(args, 1, "Default");
                var (entries, dups, invalid) = VaultService.ParseBulkCookies(raw);
                int added = 0, failed = 0;
                foreach (var (cookie, _) in entries)
                {
                    var check = await RobloxApiService.ValidateCookieAsync(cookie);
                    if (check.Valid)
                    {
                        _vault.UpsertAccount(new RobloxAccount
                        {
                            Id = Guid.NewGuid().ToString(),
                            Username = check.Username,
                            DisplayName = check.DisplayName,
                            UserId = check.UserId,
                            Cookie = cookie,
                            AvatarUrl = check.AvatarUrl,
                            Team = team,
                            Presence = "offline",
                            AddedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                        });
                        added++;
                    }
                    else failed++;
                }
                BroadcastEvent("event:accounts-updated", _vault.GetAccounts());
                return new { added, failed, duplicatesRemoved = dups, invalidLines = invalid };
            }
            case "openOfficialRobloxLogin":
                return await OpenOfficialRobloxLoginAsync(ArgStr(args, 0, "Default"));
            case "openRobloxSignup":
                // Same window and capture as login; the user fills the form and passes verification
                return await OpenOfficialRobloxLoginAsync(ArgStr(args, 0, "Default"), "https://www.roblox.com/CreateAccount",
                    BuildSignupFillScript(ArgStr(args, 1), ArgStr(args, 2), ArgStr(args, 3)));
            case "updateAccount":
            {
                var acc = JsonSerializer.Deserialize<RobloxAccount>(args[0].GetRawText(), JsonOpts)!;
                var updated = _vault.UpsertAccount(acc);
                BroadcastEvent("event:accounts-updated", _vault.GetAccounts());
                return updated;
            }
            case "checkCookies":
            {
                int ok = 0, expired = 0, unknown = 0;
                var ids = _vault.GetAccounts().Select(a => a.Id).ToList();
                foreach (var id in ids)
                {
                    var target = _vault.GetAccountById(id);
                    if (target == null) continue;
                    var cookie = target.Cookie;
                    var check = await RobloxApiService.ValidateCookieAsync(cookie);
                    // Only 401 means dead cookie; network errors, 403 and 429 are inconclusive
                    string? status = check.Valid ? "ok" : check.Error == "HTTP 401" ? "expired" : null;
                    if (status == null) unknown++;
                    else
                    {
                        // Re-read: account may have been edited or removed while waiting
                        var current = _vault.GetAccountById(id);
                        if (current != null && current.Cookie == cookie)
                        {
                            current.CookieStatus = status;
                            _vault.UpsertAccount(current);
                            BroadcastEvent("event:accounts-updated", _vault.GetAccounts());
                        }
                        if (check.Valid) ok++; else expired++;
                    }
                    await Task.Delay(300);
                }
                _logger.Log("info", "vault", $"Cookie check: {ok} ok, {expired} expired, {unknown} unknown");
                return new { ok, expired, unknown };
            }
            case "copyCookie":
            {
                var acc = _vault.GetAccountById(ArgStr(args, 0));
                if (acc == null || string.IsNullOrEmpty(acc.Cookie)) return false;
                // Native dialog: the confirmation cannot be skipped by page script
                var answer = MessageBox.Show(this,
                    $"Copy the cookie for {acc.Username}?\n\nAnyone who has this cookie can take over the account without a password or 2FA. Never send it to anyone or paste it into a website.\n\nThe clipboard is cleared after 60 seconds.",
                    "Copy Cookie", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes) return false;

                var cookie = acc.Cookie;
                var data = new DataObject();
                data.SetText(cookie);
                // Keep it out of Windows clipboard history and cloud sync
                data.SetData("CanIncludeInClipboardHistory", new MemoryStream(new byte[4]));
                data.SetData("CanUploadToCloudClipboard", new MemoryStream(new byte[4]));
                Clipboard.SetDataObject(data, true);

                var timer = new System.Windows.Forms.Timer { Interval = 60_000 };
                timer.Tick += (_, _) =>
                {
                    timer.Dispose();
                    try { if (Clipboard.GetText() == cookie) Clipboard.Clear(); }
                    catch (System.Runtime.InteropServices.ExternalException) { }
                };
                timer.Start();
                _logger.Log("warn", "vault", $"Cookie copied to clipboard: {acc.Username}");
                return true;
            }
            case "removeAccount":
            {
                bool ok = _vault.RemoveAccount(ArgStr(args, 0));
                BroadcastEvent("event:accounts-updated", _vault.GetAccounts());
                return ok;
            }
            case "exportRmpVault":
            {
                var buf = _vault.ExportRmpVault(ArgStr(args, 0));
                using var dlg = new SaveFileDialog
                {
                    Title = "Export Encrypted .rmpvault Backup",
                    FileName = $"romulti-backup-{DateTime.Now:yyyy-MM-dd}.rmpvault",
                    Filter = "RoMulti Vault (*.rmpvault)|*.rmpvault"
                };
                if (dlg.ShowDialog(this) != DialogResult.OK) return new { ok = false, error = "Cancelled" };
                await File.WriteAllBytesAsync(dlg.FileName, buf);
                return new { ok = true, filePath = dlg.FileName };
            }
            case "importRmpVault":
            {
                using var dlg = new OpenFileDialog
                {
                    Title = "Import .rmpvault Backup",
                    Filter = "RoMulti Vault (*.rmpvault)|*.rmpvault"
                };
                if (dlg.ShowDialog(this) != DialogResult.OK) return new { ok = false, error = "Cancelled" };
                int count = _vault.ImportRmpVault(await File.ReadAllBytesAsync(dlg.FileName), ArgStr(args, 0), ArgBool(args, 1, true));
                BroadcastEvent("event:accounts-updated", _vault.GetAccounts());
                return new { ok = true, count };
            }
            case "getProxies": return _vault.GetProxies();
            case "upsertProxy": return _vault.UpsertProxy(JsonSerializer.Deserialize<ProxyEndpoint>(args[0].GetRawText(), JsonOpts)!);
            case "removeProxy": return _vault.RemoveProxy(ArgStr(args, 0));
            case "testProxy":
            {
                var prx = JsonSerializer.Deserialize<ProxyEndpoint>(args[0].GetRawText(), JsonOpts)!;
                var (status, ping) = await _proxyBridge.TestProxyAsync(prx);
                return new { status, pingMs = ping };
            }
            case "getSettings": return _vault.GetSettings();
            case "updateSettings":
            {
                var updated = _vault.UpdateSettings(args[0]);
                if (updated.AuthOnlyProxyBridge) _proxyBridge.Start(updated.ProxyBridgePort);
                else _proxyBridge.Stop();
                if (updated.AfkGuard.Enabled) _afkGuard.Start();
                else _afkGuard.Stop();
                return updated;
            }
            case "detectClients": return ClientDetectorService.DetectInstalledClients(_vault.GetSettings().CustomClients);
            case "browseCustomClient":
            {
                using var dlg = new OpenFileDialog
                {
                    Title = "Select Custom Roblox Client Executable",
                    Filter = "Executable (*.exe)|*.exe"
                };
                if (dlg.ShowDialog(this) != DialogResult.OK) return null;
                var info = new RobloxClientInfo
                {
                    Id = $"custom-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    Name = Path.GetFileNameWithoutExtension(dlg.FileName),
                    Type = "custom",
                    ExePath = dlg.FileName,
                    Detected = true
                };
                var s = _vault.GetSettings();
                s.CustomClients.Add(info);
                _vault.Save();
                return info;
            }
            case "previewPrivateServerSplit":
            {
                var ids = JsonSerializer.Deserialize<List<string>>(args[0].GetRawText(), JsonOpts) ?? new();
                var selected = _vault.GetAccounts().Where(a => ids.Contains(a.Id)).ToList();
                var split = RobloxApiService.SplitAccountsAcrossPrivateServers(selected, ArgStr(args, 1), ArgStr(args, 2, "balanced"), ArgInt(args, 3, 15));
                return new
                {
                    assignments = split.Assignments,
                    uniqueValidServers = split.UniqueValidServers,
                    invalidLines = split.InvalidLines.Select(x => new { line = x.Line, raw = x.Raw, error = x.Error })
                };
            }
            case "fetchServerRadar": return await RobloxApiService.FetchServerRadarAsync(ArgStr(args, 0));
            case "launchSingle":
            {
                var acc = _vault.GetAccountById(ArgStr(args, 0));
                if (acc == null) return new { ok = false, error = "Account not found" };
                var (ok, err) = await _launcher.LaunchSingleAsync(acc, ArgStr(args, 1), ArgStr(args, 2, null!), ArgStr(args, 3, null!));
                return new { ok, error = err };
            }
            case "launchWave":
            {
                var ids = JsonSerializer.Deserialize<List<string>>(args[0].GetRawText(), JsonOpts) ?? new();
                var cfg = JsonSerializer.Deserialize<LaunchWaveConfig>(args[1].GetRawText(), JsonOpts)!;
                var selected = _vault.GetAccounts().Where(a => ids.Contains(a.Id)).ToList();
                await _launcher.LaunchWaveAsync(selected, cfg);
                return new { ok = true };
            }
            case "cancelWave": _launcher.CancelWave(); return null;
            case "closeAll": return _launcher.CloseAll();
            case "closeSingle":
            {
                string accId = ArgStr(args, 0);
                int pid = ArgInt(args, 1, 0);
                return _launcher.CloseSingle(string.IsNullOrEmpty(accId) ? null : accId, pid > 0 ? pid : null);
            }
            case "applyEcoTuning":
            {
                var settings = _vault.GetSettings();
                var eco = settings.Eco;
                var peekId = ArgStr(args, 0);
                var peekAcc = string.IsNullOrEmpty(peekId) ? null : _vault.GetAccountById(peekId);
                var clients = ClientDetectorService.DetectInstalledClients(settings.CustomClients);
                var chosen = clients.FirstOrDefault(c => c.Id == settings.SelectedClientId && c.Detected)
                    ?? clients.FirstOrDefault(c => c.Detected);
                if (chosen != null) _native.ApplyClientAppSettingsFFlags(chosen.ExePath, eco, _logger);
                _native.ApplyProcessEcoTuning(eco, peekAcc?.Pid, _logger);
                return null;
            }
            case "tileWindows": _native.TileRobloxWindows(ArgStr(args, 0, "grid"), _logger); return null;
            case "sweepStandbyRam": _native.SweepStandbyRam(_logger); return null;
            case "applyBackupRamPagefile":
            {
                var (ok, msg) = _native.ConfigureBackupRamPagefile(ArgStr(args, 0, "C"), ArgInt(args, 1, 16), _logger);
                return new { ok, message = msg };
            }
            case "captureLiveScreens":
            {
                var procs = _native.ListRobloxProcesses();
                var accByPid = _vault.GetAccounts().Where(a => a.Pid.HasValue).GroupBy(a => a.Pid!.Value).ToDictionary(g => g.Key, g => g.First());
                var frames = new List<LiveScreenFrame>();
                foreach (var p in procs)
                {
                    accByPid.TryGetValue(p.Pid, out var acc);
                    frames.Add(new LiveScreenFrame
                    {
                        AccountId = acc?.Id ?? p.Pid.ToString(),
                        Username = acc?.Username ?? $"Roblox-{p.Pid}",
                        Pid = p.Pid,
                        Title = p.WindowTitle,
                        MemoryMb = p.MemoryMb,
                        Responding = p.Responding,
                        Sleeping = acc?.Sleeping == true,
                        ImageBase64 = _native.CaptureWindowBase64(p.MainWindowHandle)
                    });
                }
                return frames;
            }
            case "focusAccountWindow": return _native.FocusWindow(ArgInt(args, 0));
            case "toggleAfkGuard":
            {
                bool en = ArgBool(args, 0);
                if (en) _afkGuard.Start();
                else _afkGuard.Stop();
                return _afkGuard.IsRunning;
            }
            case "rotateNextBatch": await _afkGuard.RotateNextBatchAsync(); return null;
            case "testDiscordWebhook": return await _remote.SendDiscordStatusAsync();
            case "getSystemMetrics":
            {
                var osProcs = _native.ListRobloxProcesses();
                var livePids = osProcs.Select(p => p.Pid).ToHashSet();
                var accs = _vault.GetAccounts();
                bool changed = false;
                foreach (var a in accs)
                {
                    if (a.Pid.HasValue && !livePids.Contains(a.Pid.Value))
                    {
                        a.Pid = null;
                        a.Presence = "offline";
                        a.Sleeping = false;
                        changed = true;
                    }
                }
                if (changed)
                {
                    _vault.Save();
                    BroadcastEvent("event:accounts-updated", _vault.GetAccounts());
                }
                return _native.GetSystemMetrics(osProcs.Count, accs.Count(a => a.Sleeping == true));
            }
            case "getLogs": return _logger.GetAll();
            case "clearLogs": _logger.Clear(); return null;
            default: throw new InvalidOperationException($"Unknown method: {method}");
        }
    }

    // Prefills the signup form. Verification and submit stay with the user.
    private static string BuildSignupFillScript(string username, string password, string birthDate)
    {
        var data = JsonSerializer.Serialize(new { username, password, birthDate });
        return """
            (() => {
              if (location.hostname !== 'www.roblox.com') return;
              const data = __DATA__;
              const fill = (el, value) => {
                const proto = el.tagName === 'SELECT' ? HTMLSelectElement.prototype : HTMLInputElement.prototype;
                Object.getOwnPropertyDescriptor(proto, 'value').set.call(el, value);
                for (const type of ['input', 'change', 'blur']) el.dispatchEvent(new Event(type, { bubbles: true }));
              };
              if (window.__rmpFilling) return;
              window.__rmpFilling = true;
              const all = css => Array.from(document.querySelectorAll(css));
              const pending = {
                username: () => document.getElementById('signup-username') || document.querySelector('input[autocomplete*="username"], input[name*="username" i]'),
                password: () => document.getElementById('signup-password') || document.querySelector('input[type="password"]')
              };
              const values = { username: data.username, password: data.password };
              const dates = {};
              const date = /^(\d{4})-(\d{2})-(\d{2})$/.exec(data.birthDate);
              if (date) {
                const [year, month, day] = date.slice(1).map(Number);
                const name = ['jan', 'feb', 'mar', 'apr', 'may', 'jun', 'jul', 'aug', 'sep', 'oct', 'nov', 'dec'][month - 1];
                const clean = s => String(s || '').trim().toLowerCase();
                dates.Year = s => clean(s) === String(year);
                dates.Month = s => clean(s).startsWith(name) || Number(clean(s)) === month;
                dates.Day = s => Number(clean(s)) === day;
              }
              const press = el => {
                el.focus();
                el.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', code: 'Enter', bubbles: true, cancelable: true }));
              };
              // Newer signup form uses custom dropdowns, the older one native selects. One action per tick.
              const fillDate = () => {
                for (const [part, matches] of Object.entries(dates)) {
                  const combo = document.querySelector('button[role="combobox"][aria-label="' + part + '"]');
                  if (combo) {
                    // Done once the button no longer shows its placeholder
                    if (!combo.textContent.trim().startsWith(part)) { delete dates[part]; continue; }
                    const menu = document.getElementById(combo.getAttribute('aria-controls'));
                    const options = menu ? Array.from(menu.querySelectorAll('[role="option"], [data-radix-collection-item]')) : [];
                    const option = options.find(o => matches(o.textContent));
                    if (combo.getAttribute('aria-expanded') !== 'true') press(combo);
                    else if (option) press(option);
                    return;
                  }
                  const select = document.getElementById(part + 'Dropdown');
                  if (!select) continue;
                  const found = Array.from(select.options).find(o => matches(o.value) || matches(o.text));
                  if (!found) continue;
                  fill(select, found.value);
                  delete dates[part];
                }
              };
              // Gender is optional on the form, picked at random once
              const gender = Math.random() < 0.5 ? 'Female' : 'Male';
              let genderDone = false;
              const pickGender = () => {
                if (genderDone) return;
                const button = document.getElementById(gender + 'Button') || all('button').find(b => (b.textContent || '').trim() === gender || b.title === gender);
                if (!button) return;
                button.click();
                genderDone = true;
              };
              let tries = 0;
              // Runs for 10 minutes because the password can appear on a later step
              const timer = setInterval(() => {
                for (const [key, locate] of Object.entries(pending)) {
                  const el = locate();
                  if (!el) continue;
                  if (!el.value) fill(el, values[key]);
                  delete pending[key];
                }
                fillDate();
                // Waits for the birthday: the newer form ignores it before that
                if (!Object.keys(dates).length) pickGender();
                window.__rmpMissing = [...Object.keys(pending), ...Object.keys(dates).map(k => k.toLowerCase())];
                if ((!window.__rmpMissing.length && genderDone) || ++tries > 1200) clearInterval(timer);
              }, 500);
            })()
            """.Replace("__DATA__", data);
    }

    // When the birthday could not be filled, record the form's structure (never field values) for troubleshooting
    private static async Task SaveSignupFormReportAsync(WebView2 wv)
    {
        if (wv.IsDisposed || wv.CoreWebView2 == null) return;
        const string js = """
            (() => {
              const missing = window.__rmpMissing || [];
              if (!missing.some(k => k === 'year' || k === 'month' || k === 'day')) return '';
              const nodes = document.querySelectorAll('select, input, button, [role="combobox"], [role="listbox"], [aria-haspopup]');
              return 'missing: ' + missing.join(',') + '\n' + Array.from(nodes).map(e => [e.tagName,
                ...['id', 'name', 'type', 'role', 'aria-label', 'data-testid', 'class'].map(a => e.getAttribute(a) ? a + '=' + e.getAttribute(a) : ''),
                e.tagName === 'INPUT' ? '' : (e.textContent || '').trim().slice(0, 60)].filter(Boolean).join(' | ')).join('\n');
            })()
            """;
        var report = JsonSerializer.Deserialize<string>(await wv.CoreWebView2.ExecuteScriptAsync(js));
        if (string.IsNullOrEmpty(report)) return;
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RoMultiProOpen");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "signup-form.txt"), report);
    }

    private Task<object> OpenOfficialRobloxLoginAsync(string team, string startUrl = "https://www.roblox.com/login", string? fillScript = null)
    {
        var tcs = new TaskCompletionSource<object>();
        var loginForm = new Form
        {
            Text = "Official Roblox Sign In",
            Width = 520,
            Height = 700,
            StartPosition = FormStartPosition.CenterParent
        };
        var wv = new WebView2 { Dock = DockStyle.Fill };
        loginForm.Controls.Add(wv);

        var sessionDir = Path.Combine(Path.GetTempPath(), $"rmp-login-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");
        bool done = false;
        bool checking = false;
        System.Windows.Forms.Timer? pollTimer = null;

        async Task TryCompleteLoginAsync()
        {
            if (done || checking || wv.CoreWebView2 == null) return;
            checking = true;
            try
            {
                var cookies = await wv.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com");
                var sec = cookies.FirstOrDefault(c => c.Name == ".ROBLOSECURITY");
                if (sec == null || string.IsNullOrEmpty(sec.Value)) return;

                // Validate directly inside WebView2 Chromium session (avoids HTTP 403 from HBA / TLS mismatch)
                long userId = 0;
                string username = "";
                string displayName = "";
                string? avatarUrl = null;
                bool verified = false;

                try
                {
                    var js = "(async () => { try { const r = await fetch('https://users.roblox.com/v1/users/authenticated', { credentials: 'include' }); if (!r.ok) return JSON.stringify({ ok: false, status: r.status }); const d = await r.json(); return JSON.stringify({ ok: true, id: d.id, name: d.name, displayName: d.displayName }); } catch (e) { return JSON.stringify({ ok: false, err: String(e) }); } })()";
                    var rawRes = await wv.CoreWebView2.ExecuteScriptAsync(js);
                    var unwrapped = JsonSerializer.Deserialize<string>(rawRes);
                    if (!string.IsNullOrEmpty(unwrapped))
                    {
                        using var doc = JsonDocument.Parse(unwrapped);
                        if (doc.RootElement.TryGetProperty("ok", out var okEl) && okEl.GetBoolean())
                        {
                            userId = doc.RootElement.GetProperty("id").GetInt64();
                            username = doc.RootElement.GetProperty("name").GetString() ?? "";
                            displayName = doc.RootElement.TryGetProperty("displayName", out var dn) ? (dn.GetString() ?? username) : username;
                            verified = userId > 0 && !string.IsNullOrEmpty(username);
                        }
                    }
                }
                catch { }

                if (!verified)
                {
                    var fallback = await RobloxApiService.ValidateCookieAsync(sec.Value);
                    if (fallback.Valid)
                    {
                        verified = true;
                        userId = fallback.UserId;
                        username = fallback.Username;
                        displayName = fallback.DisplayName;
                        avatarUrl = fallback.AvatarUrl;
                    }
                }

                if (!verified) return;

                done = true;
                pollTimer?.Stop();
                var saved = _vault.UpsertAccount(new RobloxAccount
                {
                    Id = Guid.NewGuid().ToString(),
                    Username = username,
                    DisplayName = displayName,
                    UserId = userId,
                    Cookie = sec.Value,
                    AvatarUrl = avatarUrl,
                    Team = team,
                    Presence = "offline",
                    AddedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                });
                BroadcastEvent("event:accounts-updated", _vault.GetAccounts());
                _logger.Log("success", "vault", $"Signed in via Official Roblox Web: {saved.Username}");
                tcs.TrySetResult(new { ok = true, account = saved });
                loginForm.Close();
            }
            finally
            {
                checking = false;
            }
        }

        loginForm.Load += async (_, _) =>
        {
            var env = await CoreWebView2Environment.CreateAsync(null, sessionDir);
            await wv.EnsureCoreWebView2Async(env);
            wv.CoreWebView2.NavigationCompleted += async (_, _) => await TryCompleteLoginAsync();
            wv.CoreWebView2.HistoryChanged += async (_, _) => await TryCompleteLoginAsync();
            pollTimer = new System.Windows.Forms.Timer { Interval = 1500 };
            pollTimer.Tick += async (_, _) => await TryCompleteLoginAsync();
            pollTimer.Start();
            if (fillScript != null)
            {
                wv.CoreWebView2.NavigationCompleted += async (_, _) =>
                {
                    try
                    {
                        await wv.CoreWebView2.ExecuteScriptAsync(fillScript);
                        await Task.Delay(12000);
                        await SaveSignupFormReportAsync(wv);
                    }
                    catch { }
                };
            }
            wv.CoreWebView2.Navigate(startUrl);
        };

        loginForm.FormClosed += (_, _) =>
        {
            pollTimer?.Stop();
            pollTimer?.Dispose();
            if (!done) tcs.TrySetResult(new { ok = false, error = "Login window closed before completion" });
            try { Directory.Delete(sessionDir, true); } catch { }
        };

        loginForm.Show(this);
        return tcs.Task;
    }
}
