import React, { useMemo, useState } from 'react';
import { Play, ShieldCheck, Cpu, HardDrive, Users, Trash2 } from 'lucide-react';
import {
  ActivityLogEntry,
  AppSettings,
  LaunchProgress,
  RobloxAccount,
  SystemMetrics
} from '../types/romulti';
import { ECO_MODE_PRESETS } from '../constants/defaults';
import { TranslationDict } from '../i18n/translations';

interface DashboardPageProps {
  t: TranslationDict;
  accounts: RobloxAccount[];
  settings: AppSettings;
  metrics: SystemMetrics;
  logs: ActivityLogEntry[];
  launchProgress: LaunchProgress;
  onQuickLaunchTeam: (team: string, placeId: string) => Promise<void>;
  onClearLogs: () => Promise<void>;
}

export const DashboardPage: React.FC<DashboardPageProps> = ({
  t,
  accounts,
  settings,
  metrics,
  logs,
  launchProgress,
  onQuickLaunchTeam,
  onClearLogs
}) => {
  const teams = useMemo(() => {
    const set = new Set(accounts.map((a) => a.team || 'Default'));
    return ['All', ...Array.from(set)];
  }, [accounts]);

  const [selectedTeam, setSelectedTeam] = useState('All');
  const [quickPlaceId, setQuickPlaceId] = useState('2753915549');
  const [estRamGb, setEstRamGb] = useState(16);
  const [estCores, setEstCores] = useState(8);

  const estimatedCapacity = useMemo(() => {
    const ramPerAcc =
      settings.eco.activeMode === 'ultimate'
        ? 0.35
        : settings.eco.activeMode === 'super_potato'
          ? 0.45
          : settings.eco.activeMode === 'eco'
            ? 0.6
            : 0.9;
    const byRam = Math.floor(Math.max(0, estRamGb - 3) / ramPerAcc);
    const byCpu = Math.floor(estCores * (settings.eco.activeMode === 'ultimate' ? 4 : 2.5));
    return Math.max(1, Math.min(byRam, byCpu));
  }, [estRamGb, estCores, settings.eco.activeMode]);

  const activePreset = ECO_MODE_PRESETS[settings.eco.activeMode];

  return (
    <>
      <div className="grid-4">
        <div className="card">
          <div className="stat-label">{t.active_instances}</div>
          <div className="stat-value" style={{ color: 'var(--green)' }}>
            {metrics.activeInstances}
          </div>
          <div style={{ fontSize: 12, color: 'var(--text-muted)', marginTop: 4 }}>
            Sleeping: {metrics.sleepingInstances}
          </div>
        </div>

        <div className="card">
          <div className="stat-label">{t.total_accounts}</div>
          <div className="stat-value" style={{ color: 'var(--gold-bright)' }}>
            {accounts.length}
          </div>
          <div style={{ fontSize: 12, color: 'var(--text-muted)', marginTop: 4 }}>
            {teams.length - 1} Team(s)
          </div>
        </div>

        <div className="card">
          <div className="stat-label">{t.cpu_usage}</div>
          <div className="stat-value">{metrics.cpuUsagePercent}%</div>
          <div style={{ fontSize: 12, color: 'var(--text-muted)', marginTop: 4 }}>
            {activePreset.name}
          </div>
        </div>

        <div className="card">
          <div className="stat-label">{t.ram_usage}</div>
          <div className="stat-value">
            {metrics.usedRamGb} / {metrics.totalRamGb} GB
          </div>
          <div style={{ fontSize: 12, color: 'var(--text-muted)', marginTop: 4 }}>
            Free: {metrics.freeRamGb} GB
          </div>
        </div>
      </div>

      {launchProgress.active && (
        <div className="card" style={{ borderColor: 'var(--border-gold)' }}>
          <div className="card-header">
            <h3 className="card-title">{launchProgress.message}</h3>
            <span className="pill pill-gold">
              {launchProgress.completed} / {launchProgress.total}
            </span>
          </div>
          <div className="progress-track">
            <div
              className="progress-fill"
              style={{
                width: `${
                  launchProgress.total > 0
                    ? Math.round((launchProgress.completed / launchProgress.total) * 100)
                    : 0
                }%`
              }}
            />
          </div>
        </div>
      )}

      <div className="grid-2">
        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <Users size={16} color="var(--gold)" /> {t.quick_launch}
            </h3>
            <span className="pill pill-green">
              <ShieldCheck size={12} /> {settings.afkGuard.enabled ? 'AFK Guard ON' : 'AFK Guard OFF'}
            </span>
          </div>
          <div className="field-row">
            <label>Account Team</label>
            <select
              className="select"
              value={selectedTeam}
              onChange={(e) => setSelectedTeam(e.target.value)}
            >
              {teams.map((tm) => (
                <option key={tm} value={tm}>
                  {tm}
                </option>
              ))}
            </select>
          </div>
          <div className="field-row">
            <label>Roblox Place ID</label>
            <input
              className="input"
              value={quickPlaceId}
              onChange={(e) => setQuickPlaceId(e.target.value)}
              placeholder="e.g. 2753915549"
            />
          </div>
          <button
            className="btn btn-gold"
            onClick={() => void onQuickLaunchTeam(selectedTeam, quickPlaceId)}
            disabled={accounts.length === 0 || launchProgress.active}
          >
            <Play size={15} /> {t.launch_wave}
          </button>
        </div>

        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <Cpu size={16} color="var(--gold)" /> {t.laptop_estimator}
            </h3>
            <span className="pill pill-gold">~{estimatedCapacity} Accounts</span>
          </div>
          <div className="field-row">
            <label>PC / Laptop RAM: {estRamGb} GB</label>
            <input
              type="range"
              min={4}
              max={64}
              step={4}
              value={estRamGb}
              onChange={(e) => setEstRamGb(Number(e.target.value))}
            />
          </div>
          <div className="field-row">
            <label>Logical CPU Threads: {estCores}</label>
            <input
              type="range"
              min={2}
              max={32}
              step={2}
              value={estCores}
              onChange={(e) => setEstCores(Number(e.target.value))}
            />
          </div>
          <div style={{ fontSize: 12.5, color: 'var(--text-muted)', display: 'flex', alignItems: 'center', gap: 6 }}>
            <HardDrive size={14} /> With <b>{activePreset.name}</b>, your PC can comfortably run{' '}
            <b style={{ color: 'var(--gold-bright)' }}>{estimatedCapacity}</b> concurrent accounts.
          </div>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">{t.activity_log}</h3>
          <button className="btn btn-sm" onClick={() => void onClearLogs()}>
            <Trash2 size={13} /> Clear
          </button>
        </div>
        <div className="log-box">
          {logs.length === 0 ? (
            <div style={{ color: 'var(--text-muted)' }}>No activity logs yet.</div>
          ) : (
            logs.slice(0, 80).map((entry) => (
              <div key={entry.id} style={{ display: 'flex', gap: 10 }}>
                <span style={{ color: 'var(--text-muted)', flexShrink: 0 }}>
                  {new Date(entry.timestamp).toLocaleTimeString()}
                </span>
                <span
                  style={{
                    color:
                      entry.level === 'error'
                        ? 'var(--red)'
                        : entry.level === 'warn'
                          ? 'var(--gold)'
                          : entry.level === 'success'
                            ? 'var(--green)'
                            : 'var(--blue)',
                    textTransform: 'uppercase',
                    width: 82,
                    flexShrink: 0
                  }}
                >
                  [{entry.category}]
                </span>
                <span>{entry.message}</span>
              </div>
            ))
          )}
        </div>
      </div>
    </>
  );
};
