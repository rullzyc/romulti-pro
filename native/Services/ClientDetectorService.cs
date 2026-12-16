using RoMultiPro.Models;

namespace RoMultiPro.Services;

public static class ClientDetectorService
{
    private static (string ExePath, string Version)? FindLatestVersionExe(string versionsDir, string exeName)
    {
        if (!Directory.Exists(versionsDir)) return null;
        try
        {
            var dirs = Directory.GetDirectories(versionsDir, "version-*")
                .Select(d => new { Dir = d, Exe = Path.Combine(d, exeName), Mtime = Directory.GetLastWriteTimeUtc(d) })
                .Where(x => File.Exists(x.Exe))
                .OrderByDescending(x => x.Mtime)
                .ToList();
            if (dirs.Count > 0)
            {
                return (dirs[0].Exe, Path.GetFileName(dirs[0].Dir));
            }
        }
        catch { }
        return null;
    }

    public static List<RobloxClientInfo> DetectInstalledClients(List<RobloxClientInfo> customClients)
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var list = new List<RobloxClientInfo>();

        var official = FindLatestVersionExe(Path.Combine(local, "Roblox", "Versions"), "RobloxPlayerBeta.exe");
        list.Add(new RobloxClientInfo
        {
            Id = "official",
            Name = "Official Roblox Player",
            Type = "official",
            ExePath = official?.ExePath ?? Path.Combine(local, "Roblox", "Versions", "RobloxPlayerBeta.exe"),
            Version = official?.Version,
            Detected = official != null
        });

        void AddStrap(string id, string name, string type, params string[] paths)
        {
            var found = paths.FirstOrDefault(File.Exists);
            list.Add(new RobloxClientInfo
            {
                Id = id,
                Name = name,
                Type = type,
                ExePath = found ?? paths[0],
                Detected = found != null
            });
        }

        AddStrap("bloxstrap", "Bloxstrap", "bloxstrap", Path.Combine(local, "Bloxstrap", "Bloxstrap.exe"));
        AddStrap("corestrap", "Corestrap", "corestrap",
            Path.Combine(local, "Bloxstrap", "Corestrap.exe"),
            Path.Combine(local, "Corestrap", "Corestrap.exe"));
        AddStrap("fishstrap", "Fishstrap", "fishstrap", Path.Combine(local, "Fishstrap", "Fishstrap.exe"));
        AddStrap("voidstrap", "Voidstrap", "voidstrap", Path.Combine(local, "Voidstrap", "Voidstrap.exe"));
        AddStrap("froststrap", "Froststrap", "froststrap", Path.Combine(local, "Froststrap", "Froststrap.exe"));

        foreach (var c in customClients)
        {
            list.Add(new RobloxClientInfo
            {
                Id = c.Id,
                Name = c.Name,
                Type = "custom",
                ExePath = c.ExePath,
                Detected = !string.IsNullOrEmpty(c.ExePath) && File.Exists(c.ExePath)
            });
        }

        return list;
    }
}
