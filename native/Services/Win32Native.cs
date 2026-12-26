using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;
using RoMultiPro.Models;

namespace RoMultiPro.Services;

public sealed class RunningRobloxProc
{
    public int Pid { get; set; }
    public string Name { get; set; } = "";
    public double MemoryMb { get; set; }
    public bool Responding { get; set; }
    public IntPtr MainWindowHandle { get; set; }
    public string WindowTitle { get; set; } = "";
}

public sealed class Win32Native
{
    private Mutex? _singletonMutex;
    private TimeSpan _lastCpuTotal = TimeSpan.Zero;
    private DateTime _lastCpuSample = DateTime.UtcNow;
    private double _lastCpuPercent = 0;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetPriorityClass(IntPtr handle, uint priorityClass);

    [DllImport("psapi.dll", SetLastError = true)]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int X, int Y);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool ScreenToClient(IntPtr hWnd, ref POINT lpPoint);

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint esFlags);

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    private const uint IDLE_PRIORITY_CLASS = 0x00000040;
    private const uint BELOW_NORMAL_PRIORITY_CLASS = 0x00004000;
    private const uint NORMAL_PRIORITY_CLASS = 0x00000020;
    private const int SW_MINIMIZE = 6;
    private const int SW_RESTORE = 9;
    private const uint WM_MOUSEWHEEL = 0x020A;
    private const uint WM_LBUTTONDOWN = 0x0201;
    private const uint WM_LBUTTONUP = 0x0202;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint ES_CONTINUOUS = 0x80000000;
    private const uint ES_SYSTEM_REQUIRED = 0x00000001;
    private const uint ES_DISPLAY_REQUIRED = 0x00000002;

    public bool EnsureMultiInstanceMutex(LoggerService logger)
    {
        ClearHiddenTrayLaunchers();
        if (_singletonMutex != null) return true;
        try
        {
            _singletonMutex = new Mutex(true, "ROBLOX_singletonEvent", out _);
            logger.Log("success", "launcher", "Acquired ROBLOX_singletonEvent multi-instance mutex (native)");
            return true;
        }
        catch (Exception ex)
        {
            logger.Log("warn", "launcher", $"Mutex acquire note: {ex.Message}");
            return true;
        }
    }

    public void ClearHiddenTrayLaunchers()
    {
        foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
        {
            try
            {
                if (p.MainWindowHandle == IntPtr.Zero)
                {
                    // Only kill stale tray-only processes with tiny uptime or no window if needed
                }
            }
            catch { }
        }
    }

    public bool IsRobloxUpdating()
    {
        return Process.GetProcessesByName("RobloxPlayerInstaller").Length > 0
            || Process.GetProcessesByName("RobloxPlayerLauncher").Length > 0;
    }

    public int CloseAllRobloxProcesses(LoggerService logger)
    {
        int count = 0;
        foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
        {
            try { p.Kill(true); count++; } catch { }
        }
        logger.Log("info", "launcher", $"Closed {count} RobloxPlayerBeta.exe process(es)");
        return count;
    }

    public bool CloseProcessByPid(int pid, LoggerService logger)
    {
        try
        {
            var p = Process.GetProcessById(pid);
            p.Kill(true);
            logger.Log("info", "launcher", $"Closed Roblox process PID={pid}");
            return true;
        }
        catch (Exception ex)
        {
            logger.Log("warn", "launcher", $"Could not close PID={pid}: {ex.Message}");
            return false;
        }
    }

    public List<RunningRobloxProc> ListRobloxProcesses()
    {
        var list = new List<RunningRobloxProc>();
        foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
        {
            try
            {
                list.Add(new RunningRobloxProc
                {
                    Pid = p.Id,
                    Name = p.ProcessName,
                    MemoryMb = Math.Round(p.WorkingSet64 / (1024.0 * 1024.0), 1),
                    Responding = p.Responding,
                    MainWindowHandle = p.MainWindowHandle,
                    WindowTitle = p.MainWindowTitle ?? ""
                });
            }
            catch { }
        }
        return list;
    }

    public void ApplyClientAppSettingsFFlags(string clientExePath, EcoSettings eco, LoggerService logger)
    {
        try
        {
            var baseDir = Path.GetDirectoryName(clientExePath);
            if (string.IsNullOrEmpty(baseDir)) return;
            var clientSettingsDir = Path.Combine(baseDir, "ClientSettings");
            Directory.CreateDirectory(clientSettingsDir);

            var fflags = new Dictionary<string, object>
            {
                ["DFIntTaskSchedulerTargetFps"] = Math.Max(5, eco.FpsCap),
                ["FFlagDebugGraphicsDisableDirect3D11"] = false,
                ["FFlagDisablePostFx"] = eco.ActiveMode is "eco" or "super_potato" or "ultimate"
            };
            if (eco.VramMipmapFlags)
            {
                fflags["FIntRenderShadowIntensity"] = 0;
                fflags["DFIntTextureQualityOverride"] = 1;
                fflags["DFFlagTextureQualityOverrideEnabled"] = true;
            }
            if (eco.ActiveMode is "super_potato" or "ultimate")
            {
                fflags["FFlagDebugDisableParticleEffects"] = true;
            }
            if (eco.AutoMuteAudio) fflags["FFlagDebugDisableAudio"] = true;

            var json = JsonSerializer.Serialize(fflags, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path.Combine(clientSettingsDir, "ClientAppSettings.json"), json);
            logger.Log("success", "eco", $"Applied FFlags ({eco.ActiveMode}, FPS={eco.FpsCap}) to {clientSettingsDir}");
        }
        catch (Exception ex)
        {
            logger.Log("warn", "eco", $"Failed writing ClientAppSettings.json: {ex.Message}");
        }
    }

    public void ApplyProcessEcoTuning(EcoSettings eco, int? smartPeekPid, LoggerService logger)
    {
        uint targetPrio = eco.ActiveMode switch
        {
            "super_potato" or "ultimate" => IDLE_PRIORITY_CLASS,
            "eco" or "light" => BELOW_NORMAL_PRIORITY_CLASS,
            _ => NORMAL_PRIORITY_CLASS
        };

        int procCount = Environment.ProcessorCount;
        int allowedCores = Math.Max(1, (int)Math.Round(procCount * Math.Clamp(eco.CpuCapPercent, 10, 100) / 100.0));
        long affinityMask = (1L << Math.Min(63, allowedCores)) - 1;

        var procs = Process.GetProcessesByName("RobloxPlayerBeta");
        int tuned = 0;
        int minimized = 0;
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);

        for (int i = 0; i < procs.Length; i++)
        {
            var p = procs[i];
            try
            {
                SetPriorityClass(p.Handle, targetPrio);
                if (eco.SmoothWorkCoreSplit && procCount >= 4 && eco.CpuCapPercent < 100)
                {
                    p.ProcessorAffinity = (IntPtr)affinityMask;
                }
                if (eco.SleepMode && p.Id != smartPeekPid && p.MainWindowHandle != IntPtr.Zero)
                {
                    ShowWindow(p.MainWindowHandle, SW_MINIMIZE);
                    SetPriorityClass(p.Handle, IDLE_PRIORITY_CLASS);
                    EmptyWorkingSet(p.Handle);
                    minimized++;
                }
                else if (p.MainWindowHandle != IntPtr.Zero && eco.ActiveMode is "super_potato" or "eco")
                {
                    int w = eco.ActiveMode == "super_potato" ? 240 : 320;
                    int h = eco.ActiveMode == "super_potato" ? 160 : 240;
                    int cols = Math.Max(1, area.Width / w);
                    ShowWindow(p.MainWindowHandle, SW_RESTORE);
                    MoveWindow(p.MainWindowHandle, area.Left + (i % cols) * w, area.Top + (i / cols) * h, w, h, true);
                }
                if (eco.ActiveMode is "eco" or "super_potato" or "ultimate")
                {
                    EmptyWorkingSet(p.Handle);
                }
                tuned++;
            }
            catch { }
        }
        logger.Log("success", "eco", $"Applied {eco.ActiveMode} tuning to {tuned} Roblox instance(s) (FPS={eco.FpsCap}, CPU Cap={eco.CpuCapPercent}%, Minimized={minimized})");
    }

    public void TileRobloxWindows(string mode, LoggerService logger)
    {
        var procs = Process.GetProcessesByName("RobloxPlayerBeta")
            .Where(p => p.MainWindowHandle != IntPtr.Zero)
            .ToArray();
        if (procs.Length == 0) return;

        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        if (mode == "stack_behind_first")
        {
            int w = (int)(area.Width * 0.65);
            int h = (int)(area.Height * 0.75);
            foreach (var p in procs)
            {
                ShowWindow(p.MainWindowHandle, SW_RESTORE);
                MoveWindow(p.MainWindowHandle, area.Left + 20, area.Top + 20, w, h, true);
            }
        }
        else
        {
            int cols = mode == "mini" ? Math.Min(5, procs.Length) : (int)Math.Ceiling(Math.Sqrt(procs.Length));
            int rows = (int)Math.Ceiling((double)procs.Length / Math.Max(1, cols));
            int w = Math.Max(220, area.Width / Math.Max(1, cols));
            int h = Math.Max(160, area.Height / Math.Max(1, rows));
            for (int i = 0; i < procs.Length; i++)
            {
                int c = i % cols;
                int r = i / cols;
                ShowWindow(procs[i].MainWindowHandle, SW_RESTORE);
                MoveWindow(procs[i].MainWindowHandle, area.Left + c * w, area.Top + r * h, w, h, true);
            }
        }
        logger.Log("info", "eco", $"Tiled {procs.Length} Roblox windows ({mode})");
    }

    public void SweepStandbyRam(LoggerService logger)
    {
        int swept = 0;
        foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
        {
            try
            {
                if (EmptyWorkingSet(p.Handle)) swept++;
            }
            catch { }
        }
        logger.Log("success", "eco", $"Swept standby working-set RAM across {swept} Roblox instance(s)");
    }

    public void SendAntiAfkPulse(IEnumerable<int> pids)
    {
        var targetSet = new HashSet<int>(pids);
        foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
        {
            try
            {
                if (targetSet.Contains(p.Id) && p.MainWindowHandle != IntPtr.Zero)
                {
                    PostMessage(p.MainWindowHandle, WM_MOUSEWHEEL, (IntPtr)(120 << 16), IntPtr.Zero);
                }
            }
            catch { }
        }
    }

    public void SendAutoClickPulse()
    {
        mouse_event(MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
    }

    public void SetPcAntiSleep(bool preventSleep)
    {
        if (preventSleep)
            SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);
        else
            SetThreadExecutionState(ES_CONTINUOUS);
    }

    public POINT GetMouseScreenPos()
    {
        GetCursorPos(out var pt);
        return pt;
    }

    public Color GetScreenPixelColor(int x, int y)
    {
        using var bmp = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bmp);
        g.CopyFromScreen(x, y, 0, 0, new Size(1, 1));
        return bmp.GetPixel(0, 0);
    }

    public void ClickAt(int x, int y)
    {
        SetCursorPos(x, y);
        mouse_event(MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
    }

    public int SyncClickAcrossRobloxWindows()
    {
        var fg = GetForegroundWindow();
        GetCursorPos(out var screenPt);
        var clientPt = screenPt;
        if (fg != IntPtr.Zero) ScreenToClient(fg, ref clientPt);
        int lParam = (clientPt.Y << 16) | (clientPt.X & 0xFFFF);
        int sent = 0;
        foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
        {
            try
            {
                if (p.MainWindowHandle != IntPtr.Zero && p.MainWindowHandle != fg)
                {
                    PostMessage(p.MainWindowHandle, WM_LBUTTONDOWN, (IntPtr)1, (IntPtr)lParam);
                    PostMessage(p.MainWindowHandle, WM_LBUTTONUP, IntPtr.Zero, (IntPtr)lParam);
                    sent++;
                }
            }
            catch { }
        }
        return sent;
    }

    public (bool Ok, string Message) ConfigureBackupRamPagefile(string driveLetter, int sizeGb, LoggerService logger)
    {
        try
        {
            string drive = $"{driveLetter.TrimEnd(':', '\\')}:\\pagefile.sys";
            int sizeMb = Math.Clamp(sizeGb, 4, 128) * 1024;
            string ps = $@"
                $cs = Get-CimInstance Win32_ComputerSystem
                if ($cs.AutomaticManagedPagefile) {{ Set-CimInstance -InputObject $cs -Property @{{AutomaticManagedPagefile=$false}} }}
                $pf = Get-CimInstance Win32_PageFileSetting -Filter ""Name='$($drive -replace '\\','\\')'""
                if ($pf) {{
                    Set-CimInstance -InputObject $pf -Property @{{InitialSize={sizeMb}; MaximumSize={sizeMb}}}
                }} else {{
                    New-CimInstance -ClassName Win32_PageFileSetting -Property @{{Name='{drive}'; InitialSize={sizeMb}; MaximumSize={sizeMb}}} | Out-Null
                }}
            ";
            var psi = new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -Command \"{ps.Replace("\"", "\\\"")}\"")
            {
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            };
            var proc = Process.Start(psi);
            proc?.WaitForExit(15000);
            if (proc != null && proc.ExitCode == 0)
            {
                logger.Log("success", "eco", $"Configured {sizeGb} GB Backup RAM pagefile on {driveLetter}: (reboot may be required)");
                return (true, $"Configured {sizeGb} GB pagefile on {driveLetter}:");
            }
            return (false, "Pagefile update cancelled or failed");
        }
        catch (Exception ex)
        {
            logger.Log("warn", "eco", $"Pagefile config skipped: {ex.Message}");
            return (false, ex.Message);
        }
    }

    public bool FocusWindow(int pid)
    {
        try
        {
            var p = Process.GetProcessById(pid);
            if (p.MainWindowHandle == IntPtr.Zero) return false;
            ShowWindow(p.MainWindowHandle, SW_RESTORE);
            return SetForegroundWindow(p.MainWindowHandle);
        }
        catch
        {
            return false;
        }
    }

    public string? CaptureWindowBase64(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return null;
        try
        {
            if (!GetWindowRect(hwnd, out var rect)) return null;
            int w = rect.Right - rect.Left;
            int h = rect.Bottom - rect.Top;
            if (w <= 40 || h <= 40) return null;

            using var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(bmp))
            {
                var hdc = g.GetHdc();
                PrintWindow(hwnd, hdc, 2); // PW_RENDERFULLCONTENT = 2
                g.ReleaseHdc(hdc);
            }
            int tw = 384;
            int th = Math.Max(216, (int)Math.Round(384.0 * h / w));
            using var thumb = new Bitmap(bmp, tw, th);
            using var ms = new MemoryStream();
            var encoder = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            using var encParams = new EncoderParameters(1);
            encParams.Param[0] = new EncoderParameter(Encoder.Quality, 65L);
            thumb.Save(ms, encoder, encParams);
            return Convert.ToBase64String(ms.ToArray());
        }
        catch
        {
            return null;
        }
    }

    public bool CaptureDesktopScreenshotJpeg(string outputPath)
    {
        try
        {
            var bounds = SystemInformation.VirtualScreen;
            using var bmp = new Bitmap(bounds.Width, bounds.Height);
            using var g = Graphics.FromImage(bmp);
            g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
            bmp.Save(outputPath, ImageFormat.Jpeg);
            return File.Exists(outputPath);
        }
        catch
        {
            return false;
        }
    }

    public SystemMetrics GetSystemMetrics(int activeInstances, int sleepingInstances)
    {
        var now = DateTime.UtcNow;
        var elapsedMs = (now - _lastCpuSample).TotalMilliseconds;
        if (elapsedMs > 400)
        {
            var totalProc = TimeSpan.Zero;
            foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try { totalProc += p.TotalProcessorTime; } catch { }
            }
            if (_lastCpuTotal != TimeSpan.Zero)
            {
                var usedMs = (totalProc - _lastCpuTotal).TotalMilliseconds;
                _lastCpuPercent = Math.Clamp(Math.Round(usedMs / (elapsedMs * Environment.ProcessorCount) * 100.0, 1), 0, 100);
            }
            _lastCpuTotal = totalProc;
            _lastCpuSample = now;
        }

        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        GlobalMemoryStatusEx(ref mem);
        double totalGb = Math.Round(mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0), 1);
        double freeGb = Math.Round(mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0), 1);

        var drives = new List<DriveInfoDto>();
        foreach (var d in DriveInfo.GetDrives())
        {
            if (!d.IsReady || d.DriveType != DriveType.Fixed) continue;
            double dFree = Math.Round(d.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0), 1);
            double dTotal = Math.Round(d.TotalSize / (1024.0 * 1024.0 * 1024.0), 1);
            drives.Add(new DriveInfoDto
            {
                Letter = d.Name.TrimEnd('\\', ':'),
                Label = string.IsNullOrEmpty(d.VolumeLabel) ? "Local Disk" : d.VolumeLabel,
                FreeGb = dFree,
                TotalGb = dTotal,
                SafeMaxPagefileGb = Math.Max(0, (int)Math.Min(128, Math.Floor(dFree - 12)))
            });
        }

        return new SystemMetrics
        {
            CpuUsagePercent = _lastCpuPercent,
            TotalRamGb = totalGb,
            UsedRamGb = Math.Round(totalGb - freeGb, 1),
            FreeRamGb = freeGb,
            ActiveInstances = activeInstances,
            SleepingInstances = sleepingInstances,
            Platform = "win32",
            UptimeSec = Environment.TickCount64 / 1000,
            Drives = drives
        };
    }
}
