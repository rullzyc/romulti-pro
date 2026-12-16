# RoMulti Pro Open v3.0

Open, bug-free rebuild of **RoMulti Pro** built with **Electron + React + TypeScript + Vite**.
100% free & open for personal use (no license keys, trials, or paywalls).

## Features Included
- **Encrypted Account Vault**: AES-256-GCM local vault, Official Roblox Web Login, Bulk Cookie Import (500+), and PBKDF2-SHA256 `.rmpvault` portable backup export/import.
- **Wave Launcher & Anti-25 Engine**: Multi-instance `ROBLOX_singletonEvent` mutex holder, hidden `--launch-to-tray` cleanup, Anti-Launcher-Spam Brake, 45s IP Wave Breather, and 8-retry HTTP 429 recovery.
- **Multi-Private Server Auto-Split & Server Radar**: Balanced, Max/Server, and 1-to-1 split modes with canonical link deduplication + SG/JP/US/EU Live Server Radar & Sniper.
- **5 Eco Modes**: Mode 1 (Standard) through Mode 5 (Ultimate) with `ClientAppSettings.json` FFlags, Sleep Mode (~0% GPU) + Smart Peek, Cool Mode, Smooth Work Core Split, Standby RAM Sweep, Window Tiling, and SSD Backup RAM drive picker.
- **24/7 AFK Guard & Automation**: Dual-Sensor Watchdog (Presence API batch 50 + OS process check), Anti-AFK Engine v3, 30 Roblox error codes auto-rejoin, Batch Account Rotation & 24h Schedule, Focus Sync `[F8]`, Auto Clicker `[F6]`, and Macro Recorder `[F9/F10]` with Smart Pixel Color steps.
- **Smart Auth-Only Multi-Proxy Bridge**: Built-in loopback HTTP/HTTPS proxy bridge routing only Roblox auth/gamejoin through proxies while keeping gameplay direct.
- **Telegram & Discord Remote**: Telegram Bot (`/menu`, `/status`, `/ss`, `/sleep`, `/wake`, `/rotate_next`, `/close_all`) and scheduled Discord Webhook alerts.
- **Multi-Language UI**: English, Bahasa Indonesia, and Tagalog.

## Development & Packaging
```bash
npm install
npm run typecheck
npm test
npm run build
```

To build a Windows installer (`.exe`) and portable build:
```bash
npm run package:win
```
