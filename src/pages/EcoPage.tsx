import React, { useState } from 'react';
import { Cpu, Grid, HardDrive, Layers, Moon, ThermometerSnowflake, Zap } from 'lucide-react';
import { ECO_MODE_PRESETS } from '../constants/defaults';
import { TranslationDict } from '../i18n/translations';
import { getRoMultiClient } from '../services/romultiClient';
import { AppSettings, EcoModeId, RobloxAccount, SystemMetrics } from '../types/romulti';

interface EcoPageProps {
  t: TranslationDict;
  settings: AppSettings;
  accounts: RobloxAccount[];
  metrics: SystemMetrics;
  onUpdateSettings: (partial: Partial<AppSettings>) => Promise<void>;
}

export const EcoPage: React.FC<EcoPageProps> = ({
  t,
  settings,
  accounts,
  metrics,
  onUpdateSettings
}) => {
  const api = getRoMultiClient();
  const eco = settings.eco;
  const activePreset = ECO_MODE_PRESETS[eco.activeMode];
  const [ecoStatus, setEcoStatus] = useState<string>('');

  const selectMode = async (modeId: EcoModeId) => {
    const preset = ECO_MODE_PRESETS[modeId];
    await onUpdateSettings({
      eco: {
        ...eco,
        activeMode: modeId,
        fpsCap: preset.defaultFpsCap,
        cpuCapPercent: preset.defaultCpuCap,
        autoMuteAudio: preset.autoMute,
        vramMipmapFlags: preset.vramMipmap,
        coolMode: preset.coolMode,
        sleepMode: preset.sleepMode,
        smoothWorkCoreSplit: preset.smoothWorkSplit
      }
    });
  };

  const selectedDrive = metrics.drives.find((d) => d.letter === eco.backupRamDrive) || metrics.drives[0];

  return (
    <>
      <div className="card">
        <div className="card-header">
          <h3 className="card-title">5 Eco Modes — Pick How Light Roblox Runs</h3>
          <button
            className="btn btn-gold btn-sm"
            onClick={async () => {
              await api.applyEcoTuning(eco.smartPeekAccountId);
              setEcoStatus(
                `Applied ${activePreset.name} (FPS=${eco.fpsCap}, CPU=${eco.cpuCapPercent}%, Sleep=${eco.sleepMode ? 'ON' : 'OFF'})`
              );
            }}
          >
            <Zap size={13} /> {t.apply_eco}
          </button>
        </div>
        {ecoStatus && (
          <div style={{ marginBottom: 10, fontSize: 12.5, color: 'var(--gold-bright)' }}>{ecoStatus}</div>
        )}
        <div className="mode-grid">
          {(Object.keys(ECO_MODE_PRESETS) as EcoModeId[]).map((id) => {
            const p = ECO_MODE_PRESETS[id];
            const active = eco.activeMode === id;
            return (
              <button
                key={id}
                className={`mode-card ${active ? 'active' : ''}`}
                onClick={() => void selectMode(id)}
              >
                <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 6 }}>
                  <span style={{ fontWeight: 800, fontSize: 13.5 }}>{p.name}</span>
                  <span className="pill pill-gold">{p.defaultFpsCap} FPS</span>
                </div>
                <div style={{ fontSize: 11.5, color: 'var(--text-muted)', lineHeight: 1.45 }}>
                  {p.description}
                </div>
              </button>
            );
          })}
        </div>
        <div style={{ marginTop: 14, display: 'grid', gridTemplateColumns: 'repeat(4, 1fr)', gap: 10 }}>
          <div className="card" style={{ padding: 10 }}>
            <div className="stat-label">Window</div>
            <div style={{ fontWeight: 700, fontSize: 13, marginTop: 2 }}>{activePreset.windowLabel}</div>
          </div>
          <div className="card" style={{ padding: 10 }}>
            <div className="stat-label">Visuals</div>
            <div style={{ fontWeight: 700, fontSize: 13, marginTop: 2 }}>{activePreset.visualsLabel}</div>
          </div>
          <div className="card" style={{ padding: 10 }}>
            <div className="stat-label">Audio &amp; Heat</div>
            <div style={{ fontWeight: 700, fontSize: 13, marginTop: 2 }}>{activePreset.audioHeatLabel}</div>
          </div>
          <div className="card" style={{ padding: 10 }}>
            <div className="stat-label">PC Feel</div>
            <div style={{ fontWeight: 700, fontSize: 13, marginTop: 2 }}>{activePreset.feelLabel}</div>
          </div>
        </div>
      </div>

      <div className="grid-2">
        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <ThermometerSnowflake size={16} color="var(--gold)" /> Cool Mode, Sleep Mode (~0% GPU) &amp; CPU Cap
            </h3>
          </div>

          <div className="field-row">
            <label>Target FPS Cap: {eco.fpsCap} FPS</label>
            <input
              type="range"
              min={5}
              max={60}
              step={5}
              value={eco.fpsCap}
              onChange={(e) =>
                void onUpdateSettings({ eco: { ...eco, fpsCap: Number(e.target.value) } })
              }
            />
          </div>

          <div className="field-row">
            <label>CPU Cap (Mode 4 Safe Default: 80%): {eco.cpuCapPercent}%</label>
            <input
              type="range"
              min={20}
              max={100}
              step={5}
              value={eco.cpuCapPercent}
              onChange={(e) =>
                void onUpdateSettings({ eco: { ...eco, cpuCapPercent: Number(e.target.value) } })
              }
            />
          </div>

          <div className="toggle-row">
            <span>
              <Moon size={13} /> Sleep Mode (~0% GPU)
            </span>
            <input
              type="checkbox"
              checked={eco.sleepMode}
              onChange={(e) =>
                void onUpdateSettings({ eco: { ...eco, sleepMode: e.target.checked } })
              }
            />
          </div>
          <div className="toggle-row">
            <span>Cool Mode (Idle Priority + -15 to -30°C)</span>
            <input
              type="checkbox"
              checked={eco.coolMode}
              onChange={(e) =>
                void onUpdateSettings({ eco: { ...eco, coolMode: e.target.checked } })
              }
            />
          </div>
          <div className="toggle-row">
            <span>Smooth Work Core Split (Reserve 2 Cores for PC)</span>
            <input
              type="checkbox"
              checked={eco.smoothWorkCoreSplit}
              onChange={(e) =>
                void onUpdateSettings({ eco: { ...eco, smoothWorkCoreSplit: e.target.checked } })
              }
            />
          </div>
          <div className="toggle-row">
            <span>2026 VRAM Mipmap Flags &amp; Auto Mute</span>
            <input
              type="checkbox"
              checked={eco.vramMipmapFlags}
              onChange={(e) =>
                void onUpdateSettings({ eco: { ...eco, vramMipmapFlags: e.target.checked } })
              }
            />
          </div>

          <div className="field-row" style={{ marginTop: 10 }}>
            <label>Smart Peek Account (Keep 1 Visible While Others Sleep)</label>
            <select
              className="select"
              value={eco.smartPeekAccountId || ''}
              onChange={(e) =>
                void onUpdateSettings({
                  eco: { ...eco, smartPeekAccountId: e.target.value || undefined }
                })
              }
            >
              <option value="">None (Sleep all)</option>
              {accounts.map((a) => (
                <option key={a.id} value={a.id}>
                  {a.username}
                </option>
              ))}
            </select>
          </div>
        </div>

        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <HardDrive size={16} color="var(--gold)" /> Window Tiling, RAM Sweep &amp; Backup RAM (SSD)
            </h3>
          </div>

          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginBottom: 14 }}>
            <button className="btn btn-sm" onClick={() => void api.tileWindows('grid')}>
              <Grid size={13} /> Grid Tile
            </button>
            <button className="btn btn-sm" onClick={() => void api.tileWindows('mini')}>
              <Grid size={13} /> Mini 4-Col
            </button>
            <button className="btn btn-sm" onClick={() => void api.tileWindows('stack_behind_first')}>
              <Layers size={13} /> Stack Behind #1
            </button>
            <button className="btn btn-green btn-sm" onClick={() => void api.sweepStandbyRam()}>
              <Cpu size={13} /> {t.sweep_ram}
            </button>
          </div>

          <div className="field-row">
            <label>Backup RAM (SSD Virtual Memory) Drive Picker</label>
            <select
              className="select"
              value={eco.backupRamDrive}
              onChange={(e) =>
                void onUpdateSettings({ eco: { ...eco, backupRamDrive: e.target.value } })
              }
            >
              {metrics.drives.map((d) => (
                <option key={d.letter} value={d.letter}>
                  {d.letter}: ({d.label} — Free {d.freeGb} GB / Safe Max {d.safeMaxPagefileGb} GB)
                </option>
              ))}
            </select>
          </div>

          <div className="field-row">
            <label>Allocate SSD Pagefile (Preserves ≥12 GB Free Space)</label>
            <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
              {[0, 16, 32, 48, 64].map((gb) => (
                <button
                  key={gb}
                  className={`btn btn-sm ${eco.backupRamSizeGb === gb ? 'btn-gold' : ''}`}
                  onClick={() =>
                    void onUpdateSettings({ eco: { ...eco, backupRamSizeGb: gb } })
                  }
                >
                  {gb === 0 ? 'Auto' : `${gb} GB`}
                </button>
              ))}
            </div>
            {selectedDrive && (
              <div style={{ fontSize: 11.5, color: 'var(--text-muted)', marginTop: 4 }}>
                Safe max on {selectedDrive.letter}: drive is {selectedDrive.safeMaxPagefileGb} GB.
              </div>
            )}
            <div style={{ marginTop: 8 }}>
              <button
                className="btn btn-sm btn-gold"
                onClick={() => void api.applyBackupRamPagefile(eco.backupRamDrive, eco.backupRamSizeGb || 16)}
              >
                <HardDrive size={13} /> Apply {eco.backupRamSizeGb || 16} GB Pagefile on {eco.backupRamDrive}:
              </button>
            </div>
          </div>
        </div>
      </div>
    </>
  );
};
