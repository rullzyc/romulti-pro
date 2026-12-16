import React, { useState } from 'react';
import { Clock, Crosshair, Keyboard, MousePointerClick, Plus, RotateCw, Shield, Trash2 } from 'lucide-react';
import { ROBLOX_AFK_ERROR_CODES } from '../constants/defaults';
import { getRoMultiClient } from '../services/romultiClient';
import { AppSettings, MacroStep, RobloxAccount } from '../types/romulti';

interface AfkAutomationPageProps {
  settings: AppSettings;
  accounts: RobloxAccount[];
  onUpdateSettings: (partial: Partial<AppSettings>) => Promise<void>;
}

export const AfkAutomationPage: React.FC<AfkAutomationPageProps> = ({
  settings,
  accounts,
  onUpdateSettings
}) => {
  const api = getRoMultiClient();
  const { afkGuard, automation } = settings;
  const [newStepType, setNewStepType] = useState<MacroStep['type']>('wait_pixel_color');
  const [newStepHex, setNewStepHex] = useState('#34D399');
  const [newStepKey, setNewStepKey] = useState('E');

  const addMacroStep = async () => {
    const step: MacroStep = {
      id: `${Date.now()}`,
      type: newStepType,
      key: newStepType === 'key' ? newStepKey : undefined,
      targetHex: newStepType === 'wait_pixel_color' ? newStepHex : undefined,
      tolerance: newStepType === 'wait_pixel_color' ? 15 : undefined,
      delayMs: newStepType === 'delay' ? 1000 : 250
    };
    await onUpdateSettings({
      automation: {
        ...automation,
        macroSteps: [...automation.macroSteps, step]
      }
    });
  };

  const removeMacroStep = async (id: string) => {
    await onUpdateSettings({
      automation: {
        ...automation,
        macroSteps: automation.macroSteps.filter((s) => s.id !== id)
      }
    });
  };

  return (
    <>
      <div className="grid-2">
        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <Shield size={16} color="var(--gold)" /> 24/7 AFK Guard &amp; Dual-Sensor Watchdog
            </h3>
            <span className="pill pill-green">{ROBLOX_AFK_ERROR_CODES.length} Error Codes</span>
          </div>

          <div className="toggle-row">
            <span>Enable 24/7 AFK Guard</span>
            <input
              type="checkbox"
              checked={afkGuard.enabled}
              onChange={(e) => {
                void api.toggleAfkGuard(e.target.checked);
                void onUpdateSettings({ afkGuard: { ...afkGuard, enabled: e.target.checked } });
              }}
            />
          </div>
          <div className="toggle-row">
            <span>Dual-Sensor Anti-Freeze (Presence API + OS Hang Check)</span>
            <input
              type="checkbox"
              checked={afkGuard.dualSensorWatchdog}
              onChange={(e) =>
                void onUpdateSettings({
                  afkGuard: { ...afkGuard, dualSensorWatchdog: e.target.checked }
                })
              }
            />
          </div>
          <div className="toggle-row">
            <span>Anti-AFK Engine v3 (Zero-Move 20-Min Disconnect Prevention)</span>
            <input
              type="checkbox"
              checked={afkGuard.antiAfkEngineV3}
              onChange={(e) =>
                void onUpdateSettings({
                  afkGuard: { ...afkGuard, antiAfkEngineV3: e.target.checked }
                })
              }
            />
          </div>
          <div className="toggle-row">
            <span>Auto-Rejoin on Error (267, 277, 278, 279, 529, 772...)</span>
            <input
              type="checkbox"
              checked={afkGuard.autoRejoinOnError}
              onChange={(e) =>
                void onUpdateSettings({
                  afkGuard: { ...afkGuard, autoRejoinOnError: e.target.checked }
                })
              }
            />
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10, marginTop: 12 }}>
            <div className="field-row">
              <label>Anti-AFK Pulse (sec)</label>
              <input
                className="input"
                type="number"
                min={30}
                max={900}
                value={afkGuard.antiAfkIntervalSec}
                onChange={(e) =>
                  void onUpdateSettings({
                    afkGuard: { ...afkGuard, antiAfkIntervalSec: Number(e.target.value) }
                  })
                }
              />
            </div>
            <div className="field-row">
              <label>Presence Poll (sec)</label>
              <input
                className="input"
                type="number"
                min={15}
                max={300}
                value={afkGuard.presencePollIntervalSec}
                onChange={(e) =>
                  void onUpdateSettings({
                    afkGuard: { ...afkGuard, presencePollIntervalSec: Number(e.target.value) }
                  })
                }
              />
            </div>
          </div>
        </div>

        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <Clock size={16} color="var(--gold)" /> Batch Account Rotation &amp; 24h Schedule
            </h3>
            <button className="btn btn-sm" onClick={() => void api.rotateNextBatch()}>
              <RotateCw size={13} /> Rotate Now
            </button>
          </div>

          <div className="toggle-row">
            <span>Enable Batch Account Rotation</span>
            <input
              type="checkbox"
              checked={afkGuard.batchRotationEnabled}
              onChange={(e) =>
                void onUpdateSettings({
                  afkGuard: { ...afkGuard, batchRotationEnabled: e.target.checked }
                })
              }
            />
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10, marginTop: 10 }}>
            <div className="field-row">
              <label>Accounts / Batch</label>
              <input
                className="input"
                type="number"
                min={1}
                max={50}
                value={afkGuard.batchSize}
                onChange={(e) =>
                  void onUpdateSettings({
                    afkGuard: { ...afkGuard, batchSize: Number(e.target.value) }
                  })
                }
              />
            </div>
            <div className="field-row">
              <label>Rotate Every (min)</label>
              <input
                className="input"
                type="number"
                min={5}
                max={1440}
                value={afkGuard.rotationIntervalMin}
                onChange={(e) =>
                  void onUpdateSettings({
                    afkGuard: { ...afkGuard, rotationIntervalMin: Number(e.target.value) }
                  })
                }
              />
            </div>
          </div>

          <div className="toggle-row">
            <span>24h Daily Schedule Window</span>
            <input
              type="checkbox"
              checked={afkGuard.schedule24hEnabled}
              onChange={(e) =>
                void onUpdateSettings({
                  afkGuard: { ...afkGuard, schedule24hEnabled: e.target.checked }
                })
              }
            />
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10, marginTop: 8 }}>
            <div className="field-row">
              <label>Start Hour (0–23)</label>
              <input
                className="input"
                type="number"
                min={0}
                max={23}
                value={afkGuard.scheduleStartHour}
                onChange={(e) =>
                  void onUpdateSettings({
                    afkGuard: { ...afkGuard, scheduleStartHour: Number(e.target.value) }
                  })
                }
              />
            </div>
            <div className="field-row">
              <label>End Hour (1–24)</label>
              <input
                className="input"
                type="number"
                min={1}
                max={24}
                value={afkGuard.scheduleEndHour}
                onChange={(e) =>
                  void onUpdateSettings({
                    afkGuard: { ...afkGuard, scheduleEndHour: Number(e.target.value) }
                  })
                }
              />
            </div>
          </div>
        </div>
      </div>

      <div className="grid-2">
        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <Crosshair size={16} color="var(--gold)" /> 1-Screen Focus Sync [F8] &amp; Auto Clicker [F6]
            </h3>
          </div>

          <div className="toggle-row">
            <span>1-Screen Focus Sync [F8]</span>
            <input
              type="checkbox"
              checked={automation.focusSyncEnabled}
              onChange={(e) =>
                void onUpdateSettings({
                  automation: { ...automation, focusSyncEnabled: e.target.checked }
                })
              }
            />
          </div>
          <div className="toggle-row">
            <span>Focus Shield Live Curtain (No Tab Switching)</span>
            <input
              type="checkbox"
              checked={automation.focusShieldCurtain}
              onChange={(e) =>
                void onUpdateSettings({
                  automation: { ...automation, focusShieldCurtain: e.target.checked }
                })
              }
            />
          </div>

          <div className="field-row" style={{ marginTop: 10 }}>
            <label>Sync Target Scope</label>
            <select
              className="select"
              value={automation.focusSyncScope}
              onChange={(e) =>
                void onUpdateSettings({
                  automation: {
                    ...automation,
                    focusSyncScope: e.target.value as 'all_active' | 'checked_only'
                  }
                })
              }
            >
              <option value="all_active">All Active Accounts</option>
              <option value="checked_only">Only Checked Accounts ({accounts.length} available)</option>
            </select>
          </div>

          <div className="toggle-row">
            <span>
              <MousePointerClick size={13} /> Auto Clicker [F6] ({automation.autoClickerCps} CPS)
            </span>
            <input
              type="checkbox"
              checked={automation.autoClickerEnabled}
              onChange={(e) =>
                void onUpdateSettings({
                  automation: { ...automation, autoClickerEnabled: e.target.checked }
                })
              }
            />
          </div>
          <div className="field-row" style={{ marginTop: 8 }}>
            <label>Auto Clicker CPS: {automation.autoClickerCps}</label>
            <input
              type="range"
              min={1}
              max={30}
              value={automation.autoClickerCps}
              onChange={(e) =>
                void onUpdateSettings({
                  automation: { ...automation, autoClickerCps: Number(e.target.value) }
                })
              }
            />
          </div>
        </div>

        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <Keyboard size={16} color="var(--gold)" /> Macro Recorder [F9/F10] &amp; Smart Pixel Color
            </h3>
          </div>

          <div style={{ display: 'flex', gap: 8, marginBottom: 12 }}>
            <select
              className="select"
              value={newStepType}
              onChange={(e) => setNewStepType(e.target.value as MacroStep['type'])}
            >
              <option value="wait_pixel_color">Wait for Pixel Color</option>
              <option value="key">Press Key</option>
              <option value="mouse_click">Mouse Click</option>
              <option value="delay">Delay (ms)</option>
            </select>
            {newStepType === 'wait_pixel_color' && (
              <input
                className="input"
                style={{ width: 110 }}
                value={newStepHex}
                onChange={(e) => setNewStepHex(e.target.value)}
              />
            )}
            {newStepType === 'key' && (
              <input
                className="input"
                style={{ width: 80 }}
                value={newStepKey}
                onChange={(e) => setNewStepKey(e.target.value)}
              />
            )}
            <button className="btn btn-gold btn-sm" onClick={() => void addMacroStep()}>
              <Plus size={13} /> Add
            </button>
          </div>

          <div className="log-box" style={{ maxHeight: 165 }}>
            {automation.macroSteps.length === 0 ? (
              <div style={{ color: 'var(--text-muted)' }}>No macro steps yet. Add steps above or record with [F9].</div>
            ) : (
              automation.macroSteps.map((st, idx) => (
                <div
                  key={st.id}
                  style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}
                >
                  <span>
                    #{idx + 1} <b>{st.type}</b>{' '}
                    {st.targetHex ? `(${st.targetHex})` : st.key ? `(${st.key})` : `(${st.delayMs}ms)`}
                  </span>
                  <button className="btn btn-danger btn-sm" onClick={() => void removeMacroStep(st.id)}>
                    <Trash2 size={11} />
                  </button>
                </div>
              ))
            )}
          </div>
        </div>
      </div>
    </>
  );
};
