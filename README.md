# RoMulti Pro Open v3.0 (Native x64)

Open, free rebuild of **RoMulti Pro** built with **C# (.NET 8 + WebView2 + Win32 APIs) + React + TypeScript + Vite**.  
100% free & open for personal use (no license keys, trials, or paywalls).

## Features Included
- **Encrypted Account Vault**: AES-256-GCM local vault, Official Roblox Web Login (isolated WebView2 session per account), Bulk Cookie Import (500+), and PBKDF2-SHA256 `.rmpvault` portable backup export/import.
- **Wave Launcher, Multi-Client & Anti-25 Engine**: Native `ROBLOX_singletonEvent` mutex holder, auto-detection for **Official Roblox, Corestrap, Bloxstrap, Fishstrap, Voidstrap, Froststrap**, custom `.exe` support, Launch-to-Home (when Place ID is empty), Anti-Launcher-Spam Brake, 45s IP Wave Breather, and 8-retry HTTP 429 recovery.
- **Live Screens Wall**: Non-overlapping live window preview grid (`Auto`, `5x2`, `4x3`, `4x4`, `5x4`) using native Win32 `PrintWindow` capture, drag-and-drop slot reordering (auto-saved), and click-to-focus.
- **Multi-Private Server Auto-Split & Server Radar**: Balanced, Max/Server, and 1-to-1 split modes with canonical link deduplication + Live Server Radar & Sniper (`SG/JP/US/EU`).
- **5 Eco Modes**: Mode 1 (Standard) through Mode 5 (Ultimate) with `ClientAppSettings.json` FFlags, Sleep Mode (~0% GPU) + Smart Peek, Cool Mode, Smooth Work Core Split (`ProcessorAffinity`), Standby RAM Sweep (`EmptyWorkingSet`), Window Tiling, and Custom Backup RAM (SSD Pagefile) configuration.
- **24/7 AFK Guard & Automation**: PC Anti-Sleep (`SetThreadExecutionState`), Dual-Sensor Watchdog (Presence API batch 50 + OS process check), Anti-AFK Engine v3, Auto-Rejoin, Batch Account Rotation & 24h Schedule, Focus Sync `[F8]`, Auto Clicker `[F6]`, and Macro Recorder `[F9/F10]`.
- **Smart Auth-Only Multi-Proxy Bridge**: Built-in loopback HTTP/HTTPS proxy bridge with automatic Circuit Breaker failover, routing only Roblox auth/gamejoin requests through proxies while keeping gameplay direct.
- **Telegram & Discord Remote**: Telegram Bot (`/menu`, `/status`, `/ss`, `/sleep`, `/wake`, `/rotate_next`, `/close_all`) and scheduled Discord Webhook alerts.
- **Multi-Language UI**: English, Bahasa Indonesia, and Tagalog.

## Requirements
- Windows 10/11 (x64) with Microsoft Edge WebView2 Runtime
- Node.js 20+ & .NET 8 SDK (to build from source)

## Development & Build
```powershell
npm install
npm run typecheck
npm test
npm run build
```

After building, run the native executable at:
```powershell
release-native\RoMultiPro.exe
```

Or double-click `update-dan-buka.bat` to rebuild the UI + `.exe` and launch it in one step.

## Self-Test
```powershell
release-native\RoMultiPro.exe --self-test
```
