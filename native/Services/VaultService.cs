using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RoMultiPro.Models;

namespace RoMultiPro.Services;

public sealed class VaultPayload
{
    public int Version { get; set; } = 3;
    public List<RobloxAccount> Accounts { get; set; } = new();
    public List<ProxyEndpoint> Proxies { get; set; } = new();
    public AppSettings Settings { get; set; } = new();
}

public sealed class EncryptedFileEnvelope
{
    public string Format { get; set; } = "rmp-local-v3";
    public string Iv { get; set; } = "";
    public string Tag { get; set; } = "";
    public string Data { get; set; } = "";
}

public sealed class RmpBackupEnvelope
{
    public string Format { get; set; } = "rmpvault-v3";
    public string Salt { get; set; } = "";
    public string Iv { get; set; } = "";
    public string Tag { get; set; } = "";
    public int Iterations { get; set; } = 150000;
    public string Data { get; set; } = "";
}

public sealed class VaultService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _dataDir;
    private readonly string _vaultPath;
    private readonly string _keyPath;
    private readonly byte[] _masterKey;
    private readonly object _lock = new();
    private VaultPayload _payload = new();

    private const int MaxBackups = 7;

    public VaultService(string? dataDir = null)
    {
        _dataDir = dataDir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RoMultiProOpen");
        Directory.CreateDirectory(_dataDir);
        _vaultPath = Path.Combine(_dataDir, "vault.enc.json");
        _keyPath = Path.Combine(_dataDir, "vault.key");
        _masterKey = LoadOrCreateMasterKey();
        Load();
    }

    private byte[] LoadOrCreateMasterKey()
    {
        if (File.Exists(_keyPath))
        {
            var hex = File.ReadAllText(_keyPath, Encoding.UTF8).Trim();
            if (hex.Length == 64) return Convert.FromHexString(hex);
        }
        var key = RandomNumberGenerator.GetBytes(32);
        File.WriteAllText(_keyPath, Convert.ToHexString(key).ToLowerInvariant(), Encoding.UTF8);
        return key;
    }

    private string BackupDir => Path.Combine(_dataDir, "backups");

    private IEnumerable<string> BackupsNewestFirst() => Directory.Exists(BackupDir)
        ? Directory.GetFiles(BackupDir, "vault-*.enc.json").OrderByDescending(f => f, StringComparer.Ordinal)
        : Enumerable.Empty<string>();

    // One copy of the vault per day; only called while the file on disk is known to be readable
    private void BackupDaily()
    {
        try
        {
            if (!File.Exists(_vaultPath)) return;
            var target = Path.Combine(BackupDir, $"vault-{DateTime.Now:yyyyMMdd}.enc.json");
            if (File.Exists(target)) return;
            Directory.CreateDirectory(BackupDir);
            File.Copy(_vaultPath, target);
            foreach (var old in BackupsNewestFirst().Skip(MaxBackups)) File.Delete(old);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A failed backup must not block saving
        }
    }

    private VaultPayload? TryRead(string path)
    {
        try
        {
            var env = JsonSerializer.Deserialize<EncryptedFileEnvelope>(File.ReadAllText(path, Encoding.UTF8), JsonOpts);
            if (env == null || string.IsNullOrEmpty(env.Data)) return null;
            var cipher = Convert.FromBase64String(env.Data);
            var plain = new byte[cipher.Length];
            using var aes = new AesGcm(_masterKey, 16);
            aes.Decrypt(Convert.FromBase64String(env.Iv), cipher, Convert.FromBase64String(env.Tag), plain);
            var p = JsonSerializer.Deserialize<VaultPayload>(Encoding.UTF8.GetString(plain), JsonOpts);
            if (p == null) return null;
            p.Settings ??= new AppSettings();
            p.Settings.Eco ??= new EcoSettings();
            p.Settings.AfkGuard ??= new AfkGuardSettings();
            p.Settings.Automation ??= new AutomationSettings();
            p.Settings.Remote ??= new RemoteSettings();
            p.Settings.CustomClients ??= new List<RobloxClientInfo>();
            p.Accounts ??= new List<RobloxAccount>();
            p.Proxies ??= new List<ProxyEndpoint>();
            return p;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or CryptographicException or ArgumentException)
        {
            return null;
        }
    }

    private void Load()
    {
        lock (_lock)
        {
            if (File.Exists(_vaultPath))
            {
                var current = TryRead(_vaultPath);
                if (current != null)
                {
                    _payload = current;
                    BackupDaily();
                    return;
                }
                // Keep the unreadable file for manual recovery before anything overwrites it
                File.Copy(_vaultPath, $"{_vaultPath}.corrupt-{DateTime.Now:yyyyMMdd-HHmmssfff}");
            }
            _payload = BackupsNewestFirst().Select(TryRead).FirstOrDefault(x => x != null) ?? new VaultPayload();
            Save(backup: false);
        }
    }

    public void Save(bool backup = true)
    {
        lock (_lock)
        {
            if (backup) BackupDaily();
            var plain = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(_payload, JsonOpts));
            var iv = RandomNumberGenerator.GetBytes(12);
            var cipher = new byte[plain.Length];
            var tag = new byte[16];
            using var aes = new AesGcm(_masterKey, 16);
            aes.Encrypt(iv, plain, cipher, tag);

            var env = new EncryptedFileEnvelope
            {
                Iv = Convert.ToBase64String(iv),
                Tag = Convert.ToBase64String(tag),
                Data = Convert.ToBase64String(cipher)
            };
            // Write to a temp file first so a crash mid-write cannot truncate the vault
            var tmp = _vaultPath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(env, JsonOpts), Encoding.UTF8);
            File.Move(tmp, _vaultPath, overwrite: true);
        }
    }

    public List<RobloxAccount> GetAccounts()
    {
        lock (_lock) return _payload.Accounts.ToList();
    }

    public RobloxAccount? GetAccountById(string id)
    {
        lock (_lock) return _payload.Accounts.FirstOrDefault(a => a.Id == id);
    }

    public RobloxAccount UpsertAccount(RobloxAccount acc)
    {
        lock (_lock)
        {
            var idx = _payload.Accounts.FindIndex(a => a.Id == acc.Id || (acc.UserId > 0 && a.UserId == acc.UserId));
            if (idx >= 0)
            {
                // Re-login / re-import of a known user: keep its ID and per-account settings
                var old = _payload.Accounts[idx];
                if (old.Id != acc.Id)
                {
                    acc.Id = old.Id;
                    acc.AddedAt = old.AddedAt;
                    acc.Notes ??= old.Notes;
                    acc.ProxyId ??= old.ProxyId;
                    acc.CustomClientId ??= old.CustomClientId;
                    acc.PrivateServerLink ??= old.PrivateServerLink;
                    acc.LastPlaceId ??= old.LastPlaceId;
                    acc.LastJobId ??= old.LastJobId;
                    acc.AvatarUrl ??= old.AvatarUrl;
                    acc.Pid ??= old.Pid;
                    if (old.Pid.HasValue) acc.Presence = old.Presence;
                }
                _payload.Accounts[idx] = acc;
            }
            else _payload.Accounts.Add(acc);
            Save();
            return acc;
        }
    }

    public bool RemoveAccount(string id)
    {
        lock (_lock)
        {
            var removed = _payload.Accounts.RemoveAll(a => a.Id == id) > 0;
            if (removed) Save();
            return removed;
        }
    }

    public List<ProxyEndpoint> GetProxies()
    {
        lock (_lock) return _payload.Proxies.ToList();
    }

    public ProxyEndpoint UpsertProxy(ProxyEndpoint proxy)
    {
        lock (_lock)
        {
            var idx = _payload.Proxies.FindIndex(p => p.Id == proxy.Id);
            if (idx >= 0) _payload.Proxies[idx] = proxy;
            else _payload.Proxies.Add(proxy);
            Save();
            return proxy;
        }
    }

    public bool RemoveProxy(string id)
    {
        lock (_lock)
        {
            var removed = _payload.Proxies.RemoveAll(p => p.Id == id) > 0;
            if (removed) Save();
            return removed;
        }
    }

    public AppSettings GetSettings()
    {
        lock (_lock) return _payload.Settings;
    }

    public AppSettings UpdateSettings(JsonElement partial)
    {
        lock (_lock)
        {
            var curJson = JsonSerializer.Serialize(_payload.Settings, JsonOpts);
            var merged = MergeJson(JsonDocument.Parse(curJson).RootElement, partial);
            _payload.Settings = JsonSerializer.Deserialize<AppSettings>(merged, JsonOpts) ?? _payload.Settings;
            Save();
            return _payload.Settings;
        }
    }

    private static string MergeJson(JsonElement target, JsonElement patch)
    {
        using var ms = new MemoryStream();
        using (var writer = new Utf8JsonWriter(ms))
        {
            WriteMerged(writer, target, patch);
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static void WriteMerged(Utf8JsonWriter writer, JsonElement target, JsonElement patch)
    {
        if (target.ValueKind != JsonValueKind.Object || patch.ValueKind != JsonValueKind.Object)
        {
            patch.WriteTo(writer);
            return;
        }
        writer.WriteStartObject();
        var patchProps = patch.EnumerateObject().ToDictionary(p => p.Name, p => p.Value);
        foreach (var prop in target.EnumerateObject())
        {
            writer.WritePropertyName(prop.Name);
            if (patchProps.TryGetValue(prop.Name, out var patchVal))
            {
                WriteMerged(writer, prop.Value, patchVal);
                patchProps.Remove(prop.Name);
            }
            else
            {
                prop.Value.WriteTo(writer);
            }
        }
        foreach (var kv in patchProps)
        {
            writer.WritePropertyName(kv.Key);
            kv.Value.WriteTo(writer);
        }
        writer.WriteEndObject();
    }

    public byte[] ExportRmpVault(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 4)
            throw new ArgumentException("Backup password must be at least 4 characters.");
        lock (_lock)
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            var iv = RandomNumberGenerator.GetBytes(12);
            var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 150000, HashAlgorithmName.SHA256, 32);
            var plain = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(_payload, JsonOpts));
            var cipher = new byte[plain.Length];
            var tag = new byte[16];
            using var aes = new AesGcm(key, 16);
            aes.Encrypt(iv, plain, cipher, tag);

            var env = new RmpBackupEnvelope
            {
                Salt = Convert.ToBase64String(salt),
                Iv = Convert.ToBase64String(iv),
                Tag = Convert.ToBase64String(tag),
                Data = Convert.ToBase64String(cipher)
            };
            return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(env, JsonOpts));
        }
    }

    public int ImportRmpVault(byte[] buf, string password, bool merge)
    {
        var env = JsonSerializer.Deserialize<RmpBackupEnvelope>(Encoding.UTF8.GetString(buf), JsonOpts)
            ?? throw new InvalidDataException("Invalid .rmpvault file");
        var salt = Convert.FromBase64String(env.Salt);
        var iv = Convert.FromBase64String(env.Iv);
        var tag = Convert.FromBase64String(env.Tag);
        var cipher = Convert.FromBase64String(env.Data);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, env.Iterations > 0 ? env.Iterations : 150000, HashAlgorithmName.SHA256, 32);
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(iv, cipher, tag, plain);
        var imported = JsonSerializer.Deserialize<VaultPayload>(Encoding.UTF8.GetString(plain), JsonOpts)
            ?? throw new InvalidDataException("Invalid vault payload");

        lock (_lock)
        {
            if (!merge)
            {
                _payload.Accounts = imported.Accounts;
                _payload.Proxies = imported.Proxies;
            }
            else
            {
                foreach (var acc in imported.Accounts) UpsertAccount(acc);
                foreach (var prx in imported.Proxies) UpsertProxy(prx);
            }
            Save();
            return imported.Accounts.Count;
        }
    }

    public static (List<(string Cookie, string? Hint)> Entries, int DuplicatesRemoved, int InvalidLines) ParseBulkCookies(string rawText)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var entries = new List<(string, string?)>();
        int dups = 0, invalid = 0;
        foreach (var line in rawText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
        {
            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#')) continue;
            string cookie = trimmed;
            string? hint = null;
            var warnIdx = trimmed.IndexOf("_|WARNING:-DO-NOT-SHARE-THIS.", StringComparison.Ordinal);
            if (warnIdx >= 0)
            {
                cookie = trimmed[warnIdx..].Trim();
                var prefix = trimmed[..warnIdx].Trim(':', ' ', '|', ';');
                if (!string.IsNullOrEmpty(prefix)) hint = prefix.Split(':')[0];
            }
            else if (trimmed.Contains(':'))
            {
                var parts = trimmed.Split(':');
                cookie = parts[^1].Trim();
                hint = parts[0].Trim();
            }
            if (cookie.Length < 40) { invalid++; continue; }
            if (!seen.Add(cookie)) { dups++; continue; }
            entries.Add((cookie, hint));
        }
        return (entries, dups, invalid);
    }
}
