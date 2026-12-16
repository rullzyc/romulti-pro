import React from 'react';
import { BookOpen, FolderOpen, Globe, RefreshCw } from 'lucide-react';
import { getRoMultiClient } from '../services/romultiClient';
import { AppSettings, LanguageCode, RobloxClientInfo } from '../types/romulti';

interface SettingsGuidePageProps {
  settings: AppSettings;
  clients: RobloxClientInfo[];
  onUpdateSettings: (partial: Partial<AppSettings>) => Promise<void>;
  onRefreshClients: () => Promise<void>;
}

const GUIDE_ITEMS = [
  {
    step: '1. Accounts & .rmpvault',
    detail:
      'Add accounts via Official Roblox Login, single .ROBLOSECURITY cookie, or Bulk Import (500+ lines). Everything is encrypted locally with AES-256-GCM. Export .rmpvault anytime to migrate PCs.'
  },
  {
    step: '2. Multi-Private Server Auto-Split',
    detail:
      'Paste 2–200 Private Server links in Launcher & Servers. Choose Balanced Split, Max/Server, or 1-to-1. Canonical deduplication prevents HTTP 429 rate limits.'
  },
  {
    step: '3. Eco Modes & Sleep Mode (~0% GPU)',
    detail:
      'Pick Mode 4 (Super Potato, 80% safe CPU cap) or Mode 5 (Ultimate: Sleep Mode + Cool Mode + Smooth Work Core Split). Use Smart Peek to keep 1 window visible while others sleep.'
  },
  {
    step: '4. 24/7 AFK Guard & Focus Sync [F8]',
    detail:
      'Dual-Sensor Watchdog checks both OS responsiveness and Roblox Presence API (batch 50) to auto-rejoin frozen/disconnected accounts. Anti-AFK v3 prevents 20-min Error 278 kicks.'
  },
  {
    step: '5. Auth-Only Multi-Proxy Bridge',
    detail:
      'Wave #1 uses your real IP (up to 20 accounts), Wave #2+ rotates through configured proxies for auth/gamejoin (~5 KB/account) while gameplay stays 100% direct.'
  }
];

export const SettingsGuidePage: React.FC<SettingsGuidePageProps> = ({
  settings,
  clients,
  onUpdateSettings,
  onRefreshClients
}) => {
  const api = getRoMultiClient();

  const handleBrowseCustom = async () => {
    const added = await api.browseCustomClient();
    if (added) {
      await onRefreshClients();
      await onUpdateSettings({ selectedClientId: added.id });
    }
  };

  return (
    <>
      <div className="grid-2">
        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <Globe size={16} color="var(--gold)" /> Language &amp; Tray Behavior
            </h3>
          </div>
          <div className="field-row">
            <label>UI Language (English / Indonesian / Tagalog)</label>
            <select
              className="select"
              value={settings.language}
              onChange={(e) =>
                void onUpdateSettings({ language: e.target.value as LanguageCode })
              }
            >
              <option value="en">English</option>
              <option value="id">Bahasa Indonesia</option>
              <option value="tl">Tagalog</option>
            </select>
          </div>
          <div className="toggle-row">
            <span>Minimize to System Tray on Close (0 MB Idle)</span>
            <input
              type="checkbox"
              checked={settings.minimizeToTray}
              onChange={(e) => void onUpdateSettings({ minimizeToTray: e.target.checked })}
            />
          </div>
        </div>

        <div className="card">
          <div className="card-header">
            <h3 className="card-title">Multi-Client Roblox Selector &amp; Custom .exe</h3>
            <div style={{ display: 'flex', gap: 6 }}>
              <button className="btn btn-sm" onClick={() => void onRefreshClients()}>
                <RefreshCw size={12} /> Scan
              </button>
              <button className="btn btn-gold btn-sm" onClick={() => void handleBrowseCustom()}>
                <FolderOpen size={12} /> + Browse .exe
              </button>
            </div>
          </div>
          <div className="field-row">
            <label>Default Roblox Client</label>
            <select
              className="select"
              value={settings.selectedClientId}
              onChange={(e) => void onUpdateSettings({ selectedClientId: e.target.value })}
            >
              {clients.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name} {c.detected ? '(Detected)' : '(Not found)'}
                </option>
              ))}
            </select>
          </div>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <BookOpen size={16} color="var(--gold)" /> Built-In A–Z Feature Guide
          </h3>
          <span className="pill pill-green">100% Free &amp; Open</span>
        </div>
        <div style={{ display: 'grid', gap: 10 }}>
          {GUIDE_ITEMS.map((item) => (
            <div key={item.step} className="card" style={{ background: 'var(--bg)', padding: 12 }}>
              <div style={{ fontWeight: 700, color: 'var(--gold-bright)', marginBottom: 4 }}>
                {item.step}
              </div>
              <div style={{ fontSize: 12.5, color: 'var(--text-muted)', lineHeight: 1.5 }}>
                {item.detail}
              </div>
            </div>
          ))}
        </div>
      </div>
    </>
  );
};
