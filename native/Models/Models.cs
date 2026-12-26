namespace RoMultiPro.Models;

public sealed class RobloxAccount
{
    public string Id { get; set; } = "";
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public long UserId { get; set; }
    public string Cookie { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public string Team { get; set; } = "Default";
    public string? Notes { get; set; }
    public string? CustomClientId { get; set; }
    public string? ProxyId { get; set; }
    public string? PrivateServerLink { get; set; }
    public string? LastPlaceId { get; set; }
    public string? LastJobId { get; set; }
    public string Presence { get; set; } = "offline";
    public int? Pid { get; set; }
    public double? MemoryMb { get; set; }
    public double? CpuPercent { get; set; }
    public bool? Sleeping { get; set; }
    public long? LastHeartbeat { get; set; }
    public long AddedAt { get; set; }
    public string? CookieStatus { get; set; } // "ok" | "expired"
}

public sealed class ProxyEndpoint
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string Protocol { get; set; } = "http";
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string LastStatus { get; set; } = "untested";
    public int? LastPingMs { get; set; }
    public long? LastCheckedAt { get; set; }
}

public sealed class EcoSettings
{
    public string ActiveMode { get; set; } = "ultimate";
    public int FpsCap { get; set; } = 10;
    public int CpuCapPercent { get; set; } = 80;
    public bool CoolMode { get; set; } = true;
    public bool SleepMode { get; set; } = true;
    public string? SmartPeekAccountId { get; set; }
    public bool SmoothWorkCoreSplit { get; set; } = true;
    public bool AutoMuteAudio { get; set; } = true;
    public bool VramMipmapFlags { get; set; } = true;
    public int StandbyRamSweepIntervalMin { get; set; } = 5;
    public string BackupRamDrive { get; set; } = "C";
    public int BackupRamSizeGb { get; set; } = 0;
}

public sealed class AfkGuardSettings
{
    public bool Enabled { get; set; } = true;
    public bool DualSensorWatchdog { get; set; } = true;
    public bool AntiAfkEngineV3 { get; set; } = true;
    public int AntiAfkIntervalSec { get; set; } = 480;
    public int PresencePollIntervalSec { get; set; } = 30;
    public int FreezeTimeoutSec { get; set; } = 60;
    public bool AutoRejoinOnError { get; set; } = true;
    public int RejoinDelaySec { get; set; } = 8;
    public List<int> HandledErrorCodes { get; set; } = new() { 267, 277, 278, 279, 529, 772 };
    public bool BatchRotationEnabled { get; set; }
    public int BatchSize { get; set; } = 10;
    public int RotationIntervalMin { get; set; } = 120;
    public bool Schedule24hEnabled { get; set; }
    public int ScheduleStartHour { get; set; } = 0;
    public int ScheduleEndHour { get; set; } = 24;
}

public sealed class MacroStep
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "wait_pixel_color";
    public string? Key { get; set; }
    public int? X { get; set; }
    public int? Y { get; set; }
    public string? Button { get; set; }
    public int? DelayMs { get; set; }
    public string? TargetHex { get; set; }
    public int? Tolerance { get; set; }
    public int? TimeoutMs { get; set; }
}

public sealed class AutomationSettings
{
    public bool FocusSyncEnabled { get; set; }
    public string FocusSyncHotkey { get; set; } = "F8";
    public string FocusSyncScope { get; set; } = "all_active";
    public List<string> FocusSyncSelectedAccountIds { get; set; } = new();
    public bool FocusShieldCurtain { get; set; }
    public bool AutoClickerEnabled { get; set; }
    public string AutoClickerHotkey { get; set; } = "F6";
    public int AutoClickerCps { get; set; } = 5;
    public string AutoClickerButton { get; set; } = "left";
    public string MacroHotkeyRecord { get; set; } = "F9";
    public string MacroHotkeyPlay { get; set; } = "F10";
    public bool MacroLoop { get; set; } = true;
    public List<MacroStep> MacroSteps { get; set; } = new();
}

public sealed class RemoteSettings
{
    public bool TelegramEnabled { get; set; }
    public string TelegramBotToken { get; set; } = "";
    public string TelegramAllowedChatIds { get; set; } = "";
    public bool DiscordEnabled { get; set; }
    public string DiscordWebhookUrl { get; set; } = "";
    public int DiscordAlertIntervalMin { get; set; } = 60;
    public bool DiscordAlertOnDisconnect { get; set; } = true;
}

public sealed class RobloxClientInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "custom";
    public string ExePath { get; set; } = "";
    public string? Version { get; set; }
    public bool Detected { get; set; }
}

public sealed class AppSettings
{
    public string Language { get; set; } = "en";
    public bool MinimizeToTray { get; set; } = true;
    public bool StartMinimized { get; set; }
    public string SelectedClientId { get; set; } = "official";
    public List<RobloxClientInfo> CustomClients { get; set; } = new();
    public EcoSettings Eco { get; set; } = new();
    public AfkGuardSettings AfkGuard { get; set; } = new();
    public AutomationSettings Automation { get; set; } = new();
    public RemoteSettings Remote { get; set; } = new();
    public bool AuthOnlyProxyBridge { get; set; } = true;
    public int ProxyBridgePort { get; set; } = 8899;
}

public sealed class LaunchWaveConfig
{
    public string PlaceId { get; set; } = "";
    public string? JobId { get; set; }
    public string PrivateServerLinksRaw { get; set; } = "";
    public string SplitMode { get; set; } = "balanced";
    public int MaxPerServer { get; set; } = 15;
    public int WaveSize { get; set; } = 20;
    public int WaveBreatherSec { get; set; } = 45;
    public int AdaptiveSpacingMs { get; set; } = 4500;
    public bool AntiLauncherSpamBrake { get; set; } = true;
}

public sealed class LaunchProgress
{
    public bool Active { get; set; }
    public int Total { get; set; }
    public int Completed { get; set; }
    public string? CurrentAccount { get; set; }
    public int BreatherRemainingSec { get; set; }
    public bool Cancelled { get; set; }
    public string Message { get; set; } = "Idle";
}

public sealed class LiveScreenFrame
{
    public string AccountId { get; set; } = "";
    public string Username { get; set; } = "";
    public int Pid { get; set; }
    public string Title { get; set; } = "";
    public double MemoryMb { get; set; }
    public bool Responding { get; set; }
    public bool Sleeping { get; set; }
    public string? ImageBase64 { get; set; }
}

public sealed class ActivityLogEntry
{
    public string Id { get; set; } = "";
    public long Timestamp { get; set; }
    public string Level { get; set; } = "info";
    public string Category { get; set; } = "system";
    public string Message { get; set; } = "";
}

public sealed class DriveInfoDto
{
    public string Letter { get; set; } = "C";
    public string Label { get; set; } = "";
    public double FreeGb { get; set; }
    public double TotalGb { get; set; }
    public int SafeMaxPagefileGb { get; set; }
}

public sealed class SystemMetrics
{
    public double CpuUsagePercent { get; set; }
    public double TotalRamGb { get; set; }
    public double UsedRamGb { get; set; }
    public double FreeRamGb { get; set; }
    public int ActiveInstances { get; set; }
    public int SleepingInstances { get; set; }
    public string Platform { get; set; } = "win32";
    public long UptimeSec { get; set; }
    public List<DriveInfoDto> Drives { get; set; } = new();
}

public sealed class ServerRegionEntry
{
    public string JobId { get; set; } = "";
    public int Playing { get; set; }
    public int MaxPlayers { get; set; }
    public double Fps { get; set; }
    public int Ping { get; set; }
    public string Region { get; set; } = "SG";
}

public sealed class PrivateServerAssignment
{
    public string AccountId { get; set; } = "";
    public string Username { get; set; } = "";
    public string RawLink { get; set; } = "";
    public string CanonicalLink { get; set; } = "";
    public string? PlaceId { get; set; }
    public string? LinkCode { get; set; }
    public bool Valid { get; set; }
    public string? Error { get; set; }
}
