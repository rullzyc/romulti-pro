import React, { useCallback, useEffect, useState } from 'react';
import {
  Bot,
  Cpu,
  LayoutDashboard,
  Monitor,
  Network,
  Power,
  Rocket,
  Settings,
  ShieldCheck,
  Users
} from 'lucide-react';
import { DEFAULT_APP_SETTINGS } from './constants/defaults';
import { TRANSLATIONS } from './i18n/translations';
import { AccountsPage } from './pages/AccountsPage';
import { AfkAutomationPage } from './pages/AfkAutomationPage';
import { DashboardPage } from './pages/DashboardPage';
import { EcoPage } from './pages/EcoPage';
import { LauncherPage } from './pages/LauncherPage';
import { LiveScreensPage } from './pages/LiveScreensPage';
import { ProxyPage } from './pages/ProxyPage';
import { RemotePage } from './pages/RemotePage';
import { SettingsGuidePage } from './pages/SettingsGuidePage';
import { getRoMultiClient } from './services/romultiClient';
import {
  ActivityLogEntry,
  AppSettings,
  LaunchProgress,
  ProxyEndpoint,
  RobloxAccount,
  RobloxClientInfo,
  SystemMetrics
} from './types/romulti';

type TabId =
  | 'dashboard'
  | 'accounts'
  | 'launcher'
  | 'live'
  | 'eco'
  | 'afk'
  | 'proxy'
  | 'remote'
  | 'settings';

function normalizeSettings(raw?: Partial<AppSettings>): AppSettings {
  return {
    ...DEFAULT_APP_SETTINGS,
    ...raw,
    eco: { ...DEFAULT_APP_SETTINGS.eco, ...(raw?.eco || {}) },
    afkGuard: { ...DEFAULT_APP_SETTINGS.afkGuard, ...(raw?.afkGuard || {}) },
    automation: {
      ...DEFAULT_APP_SETTINGS.automation,
      ...(raw?.automation || {}),
      macroSteps: raw?.automation?.macroSteps || DEFAULT_APP_SETTINGS.automation.macroSteps,
      focusSyncSelectedAccountIds: raw?.automation?.focusSyncSelectedAccountIds || []
    },
    remote: { ...DEFAULT_APP_SETTINGS.remote, ...(raw?.remote || {}) },
    customClients: raw?.customClients || []
  };
}

class TabErrorBoundary extends React.Component<
  { tabKey: string; children: React.ReactNode },
  { error: Error | null }
> {
  state = { error: null as Error | null };
  static getDerivedStateFromError(error: Error) {
    return { error };
  }
  componentDidUpdate(prevProps: { tabKey: string }) {
    if (prevProps.tabKey !== this.props.tabKey && this.state.error) {
      this.setState({ error: null });
    }
  }
  render() {
    if (this.state.error) {
      return (
        <div className="card" style={{ borderColor: '#ef4444' }}>
          <h3 style={{ marginTop: 0, color: '#fca5a5' }}>Tab Render Error</h3>
          <pre style={{ whiteSpace: 'pre-wrap', fontSize: 12, color: 'var(--muted)' }}>
            {this.state.error.message}
          </pre>
        </div>
      );
    }
    return this.props.children;
  }
}

export const App: React.FC = () => {
  const api = getRoMultiClient();
  const [tab, setTab] = useState<TabId>('dashboard');
  const [accounts, setAccounts] = useState<RobloxAccount[]>([]);
  const [proxies, setProxies] = useState<ProxyEndpoint[]>([]);
  const [clients, setClients] = useState<RobloxClientInfo[]>([]);
  const [settings, setSettings] = useState<AppSettings>(DEFAULT_APP_SETTINGS);
  const [logs, setLogs] = useState<ActivityLogEntry[]>([]);
  const [metrics, setMetrics] = useState<SystemMetrics>({
    cpuUsagePercent: 0,
    totalRamGb: 16,
    usedRamGb: 0,
    freeRamGb: 16,
    activeInstances: 0,
    sleepingInstances: 0,
    platform: 'win32',
    uptimeSec: 0,
    drives: [{ letter: 'C', label: 'System SSD', freeGb: 64, totalGb: 256, safeMaxPagefileGb: 52 }]
  });
  const [launchProgress, setLaunchProgress] = useState<LaunchProgress>({
    active: false,
    total: 0,
    completed: 0,
    breatherRemainingSec: 0,
    cancelled: false,
    message: 'Idle'
  });

  const refreshAll = useCallback(async () => {
    const [accs, prx, st, cl, lg, mt] = await Promise.all([
      api.getAccounts(),
      api.getProxies(),
      api.getSettings(),
      api.detectClients(),
      api.getLogs(),
      api.getSystemMetrics()
    ]);
    setAccounts(accs);
    setProxies(prx);
    setSettings(normalizeSettings(st));
    setClients(cl);
    setLogs(lg);
    setMetrics(mt);
  }, [api]);

  useEffect(() => {
    void refreshAll();
    const unsubLog = api.onLog((entry) => setLogs((prev) => [entry, ...prev].slice(0, 500)));
    const unsubAcc = api.onAccountsUpdated((accs) => setAccounts(accs));
    const unsubProg = api.onLaunchProgress((p) => setLaunchProgress(p));
    const timer = setInterval(() => {
      void api.getSystemMetrics().then(setMetrics);
    }, 3000);
    return () => {
      unsubLog();
      unsubAcc();
      unsubProg();
      clearInterval(timer);
    };
  }, [api, refreshAll]);

  const handleUpdateSettings = async (partial: Partial<AppSettings>) => {
    const updated = await api.updateSettings(partial);
    setSettings(normalizeSettings(updated));
  };

  const handleQuickLaunchTeam = async (team: string, placeId: string) => {
    const targetIds = accounts
      .filter((a) => team === 'All' || (a.team || 'Default') === team)
      .map((a) => a.id);
    await api.launchWave(targetIds, {
      placeId,
      privateServerLinksRaw: '',
      splitMode: 'balanced',
      maxPerServer: 15,
      waveSize: 20,
      waveBreatherSec: 45,
      adaptiveSpacingMs: 4500,
      antiLauncherSpamBrake: true
    });
  };

  const t = TRANSLATIONS[settings.language] || TRANSLATIONS.en;

  const navItems: Array<{ id: TabId; label: string; icon: React.ReactNode }> = [
    { id: 'dashboard', label: t.nav_dashboard, icon: <LayoutDashboard size={16} /> },
    { id: 'accounts', label: t.nav_accounts, icon: <Users size={16} /> },
    { id: 'launcher', label: t.nav_launcher, icon: <Rocket size={16} /> },
    { id: 'live', label: t.nav_live, icon: <Monitor size={16} /> },
    { id: 'eco', label: t.nav_eco, icon: <Cpu size={16} /> },
    { id: 'afk', label: t.nav_afk, icon: <ShieldCheck size={16} /> },
    { id: 'proxy', label: t.nav_proxy, icon: <Network size={16} /> },
    { id: 'remote', label: t.nav_remote, icon: <Bot size={16} /> },
    { id: 'settings', label: t.nav_settings, icon: <Settings size={16} /> }
  ];

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-badge">RM</div>
          <div>
            <div className="brand-title">RoMulti Pro Open</div>
            <div className="brand-sub">{t.status_free_open}</div>
          </div>
        </div>

        <nav className="nav-list">
          {navItems.map((item) => (
            <React.Fragment key={item.id}>
              {item.id === 'dashboard' && <div className="nav-section">Overview</div>}
              {item.id === 'accounts' && <div className="nav-section">Manage</div>}
              {item.id === 'eco' && <div className="nav-section">Automation</div>}
              {item.id === 'remote' && <div className="nav-section">System</div>}
              <button
                className={`nav-item ${tab === item.id ? 'active' : ''}`}
                onClick={() => setTab(item.id)}
              >
                {item.icon}
                <span>{item.label}</span>
              </button>
            </React.Fragment>
          ))}
        </nav>

        <button className="btn btn-danger" onClick={() => {
          if (window.confirm('Close all Roblox instances?')) void api.closeAll();
        }}>
          <Power size={15} /> {t.close_all}
        </button>
      </aside>

      <main className="main-area">
        <header className="topbar">
          <h1 className="page-title">
            {navItems.find((n) => n.id === tab)?.label}
          </h1>
          <div className="topbar-metrics">
            <span>
              Active <b>{metrics.activeInstances}</b>
            </span>
            <span>
              CPU <b>{metrics.cpuUsagePercent}%</b>
            </span>
            <span>
              RAM <b>{metrics.usedRamGb}/{metrics.totalRamGb} GB</b>
            </span>
            <span className="pill pill-gold">{settings.eco.activeMode.toUpperCase()}</span>
          </div>
        </header>

        <div className="content-scroll">
          <TabErrorBoundary tabKey={tab}>
          {tab === 'dashboard' && (
            <DashboardPage
              t={t}
              accounts={accounts}
              settings={settings}
              metrics={metrics}
              logs={logs}
              launchProgress={launchProgress}
              onQuickLaunchTeam={handleQuickLaunchTeam}
              onClearLogs={async () => {
                await api.clearLogs();
                setLogs([]);
              }}
            />
          )}
          {tab === 'accounts' && (
            <AccountsPage
              t={t}
              accounts={accounts}
              proxies={proxies}
              clients={clients}
              onRefresh={async () => setAccounts(await api.getAccounts())}
            />
          )}
          {tab === 'launcher' && (
            <LauncherPage t={t} accounts={accounts} launchProgress={launchProgress} />
          )}
          {tab === 'live' && <LiveScreensPage />}
          {tab === 'eco' && (
            <EcoPage
              t={t}
              settings={settings}
              accounts={accounts}
              metrics={metrics}
              onUpdateSettings={handleUpdateSettings}
            />
          )}
          {tab === 'afk' && (
            <AfkAutomationPage
              settings={settings}
              accounts={accounts}
              onUpdateSettings={handleUpdateSettings}
            />
          )}
          {tab === 'proxy' && (
            <ProxyPage
              proxies={proxies}
              settings={settings}
              onRefreshProxies={async () => setProxies(await api.getProxies())}
              onUpdateSettings={handleUpdateSettings}
            />
          )}
          {tab === 'remote' && (
            <RemotePage settings={settings} onUpdateSettings={handleUpdateSettings} />
          )}
          {tab === 'settings' && (
            <SettingsGuidePage
              settings={settings}
              clients={clients}
              onUpdateSettings={handleUpdateSettings}
              onRefreshClients={async () => setClients(await api.detectClients())}
            />
          )}
          </TabErrorBoundary>
        </div>
      </main>
    </div>
  );
};
