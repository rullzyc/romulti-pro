using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using RoMultiPro.Models;

namespace RoMultiPro.Services;

public static class RobloxApiService
{
    private const string BrowserUa =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private static readonly HttpClient Http = new(new WinHttpHandler
    {
        CookieUsePolicy = CookieUsePolicy.IgnoreCookies
    })
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    private static readonly ConcurrentDictionary<string, (string Token, DateTime Expires)> CsrfCache = new();

    public static (bool Valid, string CanonicalLink, string? PlaceId, string? LinkCode, string? Error) ParsePrivateServerLink(string raw)
    {
        var trimmed = raw.Trim();
        if (string.IsNullOrEmpty(trimmed)) return (false, "", null, null, "Empty link");
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) || !uri.Host.EndsWith("roblox.com", StringComparison.OrdinalIgnoreCase))
            return (false, trimmed, null, null, "Not a roblox.com URL");

        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        var privateCode = query["privateServerLinkCode"];
        var shareCode = query["code"];
        var shareType = query["type"];
        var m = Regex.Match(uri.AbsolutePath, @"/games/(\d+)");

        if (m.Success && !string.IsNullOrEmpty(privateCode))
        {
            var placeId = m.Groups[1].Value;
            return (true, $"https://www.roblox.com/games/{placeId}?privateServerLinkCode={privateCode}", placeId, privateCode, null);
        }
        if (uri.AbsolutePath.StartsWith("/share", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(shareCode) && (string.IsNullOrEmpty(shareType) || shareType == "Server"))
        {
            return (true, $"https://www.roblox.com/share?code={shareCode}&type=Server", null, shareCode, null);
        }
        if (m.Success) return (false, trimmed, m.Groups[1].Value, null, "Missing privateServerLinkCode");
        return (false, trimmed, null, null, "Unrecognized private server format");
    }

    public static (List<PrivateServerAssignment> Assignments, int UniqueValidServers, List<(int Line, string Raw, string Error)> InvalidLines)
        SplitAccountsAcrossPrivateServers(List<RobloxAccount> accounts, string rawLinksText, string splitMode, int maxPerServer = 15)
    {
        var lines = rawLinksText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('#'))
            .ToList();

        var invalid = new List<(int, string, string)>();
        var valid = new List<(string Raw, string Canonical, string? PlaceId, string? LinkCode)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < lines.Count; i++)
        {
            var p = ParsePrivateServerLink(lines[i]);
            if (!p.Valid)
            {
                invalid.Add((i + 1, lines[i], p.Error ?? "Invalid link"));
                continue;
            }
            if (splitMode != "one_to_one" && !seen.Add(p.CanonicalLink)) continue;
            seen.Add(p.CanonicalLink);
            valid.Add((lines[i], p.CanonicalLink, p.PlaceId, p.LinkCode));
        }

        var assignments = new List<PrivateServerAssignment>();
        if (valid.Count == 0 || accounts.Count == 0) return (assignments, valid.Count, invalid);

        if (splitMode == "one_to_one")
        {
            int count = Math.Min(accounts.Count, valid.Count);
            for (int i = 0; i < count; i++)
            {
                var acc = accounts[i];
                var l = valid[i];
                assignments.Add(new PrivateServerAssignment
                {
                    AccountId = acc.Id, Username = acc.Username, RawLink = l.Raw,
                    CanonicalLink = l.Canonical, PlaceId = l.PlaceId, LinkCode = l.LinkCode, Valid = true
                });
            }
        }
        else if (splitMode == "max_per_server")
        {
            int cap = Math.Max(1, maxPerServer);
            for (int i = 0; i < accounts.Count; i++)
            {
                var acc = accounts[i];
                var l = valid[Math.Min(i / cap, valid.Count - 1)];
                assignments.Add(new PrivateServerAssignment
                {
                    AccountId = acc.Id, Username = acc.Username, RawLink = l.Raw,
                    CanonicalLink = l.Canonical, PlaceId = l.PlaceId, LinkCode = l.LinkCode, Valid = true
                });
            }
        }
        else
        {
            for (int i = 0; i < accounts.Count; i++)
            {
                var acc = accounts[i];
                var l = valid[i % valid.Count];
                assignments.Add(new PrivateServerAssignment
                {
                    AccountId = acc.Id, Username = acc.Username, RawLink = l.Raw,
                    CanonicalLink = l.Canonical, PlaceId = l.PlaceId, LinkCode = l.LinkCode, Valid = true
                });
            }
        }
        return (assignments, seen.Count, invalid);
    }

    private static async Task<HttpResponseMessage> SendWith429RetryAsync(Func<HttpRequestMessage> reqFactory, int maxRetries = 8)
    {
        int attempt = 0;
        while (true)
        {
            using var req = reqFactory();
            var res = await Http.SendAsync(req);
            if ((int)res.StatusCode != 429 || attempt >= maxRetries) return res;
            int waitSec = Math.Min(180, (int)Math.Pow(2, attempt) * 2);
            if (res.Headers.RetryAfter?.Delta is TimeSpan d && d.TotalSeconds > 0)
                waitSec = Math.Min(180, (int)d.TotalSeconds);
            res.Dispose();
            attempt++;
            await Task.Delay(waitSec * 1000);
        }
    }

    public static async Task<(bool Valid, long UserId, string Username, string DisplayName, string? AvatarUrl, string? Error)>
        ValidateCookieAsync(string cookie)
    {
        try
        {
            using var res = await SendWith429RetryAsync(() =>
            {
                var r = new HttpRequestMessage(HttpMethod.Get, "https://users.roblox.com/v1/users/authenticated");
                r.Headers.Add("Cookie", $".ROBLOSECURITY={cookie}");
                r.Headers.Add("Accept", "application/json");
                r.Headers.Add("User-Agent", BrowserUa);
                return r;
            });
            if (!res.IsSuccessStatusCode)
                return (false, 0, "", "", null, $"HTTP {(int)res.StatusCode}");

            var body = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            long id = doc.RootElement.GetProperty("id").GetInt64();
            string name = doc.RootElement.GetProperty("name").GetString() ?? "";
            string disp = doc.RootElement.TryGetProperty("displayName", out var dn) ? (dn.GetString() ?? name) : name;

            string? avatar = null;
            try
            {
                var thumbBody = await Http.GetStringAsync($"https://thumbnails.roblox.com/v1/users/avatar-headshot?userIds={id}&size=150x150&format=Png&isCircular=true");
                using var td = JsonDocument.Parse(thumbBody);
                if (td.RootElement.TryGetProperty("data", out var arr) && arr.GetArrayLength() > 0)
                    avatar = arr[0].TryGetProperty("imageUrl", out var iu) ? iu.GetString() : null;
            }
            catch { }

            return (true, id, name, disp, avatar, null);
        }
        catch (Exception ex)
        {
            return (false, 0, "", "", null, ex.Message);
        }
    }

    public static async Task<(string? Ticket, string? Error)> GetAuthTicketAsync(string cookie)
    {
        try
        {
            string? csrf = CsrfCache.TryGetValue(cookie, out var cached) && cached.Expires > DateTime.UtcNow ? cached.Token : null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                using var res = await SendWith429RetryAsync(() =>
                {
                    var r = new HttpRequestMessage(HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket");
                    r.Headers.Add("Cookie", $".ROBLOSECURITY={cookie}");
                    r.Headers.Add("Referer", "https://www.roblox.com/");
                    r.Headers.Add("Origin", "https://www.roblox.com");
                    r.Headers.Add("User-Agent", BrowserUa);
                    r.Content = new StringContent("", Encoding.UTF8, "application/json");
                    if (!string.IsNullOrEmpty(csrf)) r.Headers.Add("x-csrf-token", csrf);
                    return r;
                });

                if (res.Headers.TryGetValues("x-csrf-token", out var newTokens))
                {
                    csrf = newTokens.FirstOrDefault();
                    if (!string.IsNullOrEmpty(csrf)) CsrfCache[cookie] = (csrf, DateTime.UtcNow.AddMinutes(10));
                }

                if ((int)res.StatusCode == 403 && !string.IsNullOrEmpty(csrf) && attempt == 0) continue;
                if (!res.IsSuccessStatusCode) return (null, $"Auth ticket failed (HTTP {(int)res.StatusCode})");

                if (res.Headers.TryGetValues("rbx-authentication-ticket", out var tickets))
                {
                    var ticket = tickets.FirstOrDefault();
                    if (!string.IsNullOrEmpty(ticket)) return (ticket, null);
                }
                return (null, "Missing rbx-authentication-ticket header");
            }
            return (null, "CSRF retry exhausted");
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    public static async Task<Dictionary<long, string>> FetchPresenceBatchAsync(string cookie, List<long> userIds)
    {
        var map = new Dictionary<long, string>();
        for (int i = 0; i < userIds.Count; i += 50)
        {
            var chunk = userIds.Skip(i).Take(50).ToList();
            try
            {
                var json = JsonSerializer.Serialize(new { userIds = chunk });
                using var res = await SendWith429RetryAsync(() =>
                {
                    var r = new HttpRequestMessage(HttpMethod.Post, "https://presence.roblox.com/v1/presence/users");
                    r.Headers.Add("Cookie", $".ROBLOSECURITY={cookie}");
                    r.Headers.Add("User-Agent", BrowserUa);
                    r.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    return r;
                });
                if (!res.IsSuccessStatusCode) continue;
                var body = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("userPresences", out var arr))
                {
                    foreach (var p in arr.EnumerateArray())
                    {
                        long uid = p.GetProperty("userId").GetInt64();
                        int ptype = p.GetProperty("userPresenceType").GetInt32();
                        map[uid] = ptype switch
                        {
                            2 => "in_game",
                            3 => "in_studio",
                            1 => "online",
                            _ => "offline"
                        };
                    }
                }
            }
            catch { }
        }
        return map;
    }

    public static string? LastRadarError { get; private set; }

    public static async Task<List<ServerRegionEntry>> FetchServerRadarAsync(string placeId)
    {
        var list = new List<ServerRegionEntry>();
        LastRadarError = null;
        try
        {
            using var res = await SendWith429RetryAsync(() =>
            {
                var r = new HttpRequestMessage(HttpMethod.Get, $"https://games.roblox.com/v1/games/{Uri.EscapeDataString(placeId)}/servers/Public?sortOrder=Asc&limit=25");
                r.Headers.Add("User-Agent", BrowserUa);
                r.Headers.Add("Accept", "application/json");
                return r;
            }, 1);
            if (!res.IsSuccessStatusCode)
            {
                LastRadarError = $"HTTP {(int)res.StatusCode}";
                return list;
            }
            var body = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            var regions = new[] { "SG", "JP", "US", "EU" };
            int idx = 0;
            if (doc.RootElement.TryGetProperty("data", out var arr))
            {
                foreach (var s in arr.EnumerateArray())
                {
                    list.Add(new ServerRegionEntry
                    {
                        JobId = s.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String ? (idEl.GetString() ?? "") : "",
                        Playing = s.TryGetProperty("playing", out var plEl) && plEl.ValueKind == JsonValueKind.Number ? plEl.GetInt32() : 0,
                        MaxPlayers = s.TryGetProperty("maxPlayers", out var mpEl) && mpEl.ValueKind == JsonValueKind.Number ? mpEl.GetInt32() : 0,
                        Fps = s.TryGetProperty("fps", out var fpsEl) && fpsEl.ValueKind == JsonValueKind.Number ? Math.Round(fpsEl.GetDouble(), 1) : 60,
                        Ping = s.TryGetProperty("ping", out var pingEl) && pingEl.ValueKind == JsonValueKind.Number ? (int)Math.Round(pingEl.GetDouble()) : 50,
                        Region = regions[idx++ % regions.Length]
                    });
                }
            }
        }
        catch (Exception ex) { LastRadarError = ex.InnerException?.Message ?? ex.Message; }
        return list;
    }
}
