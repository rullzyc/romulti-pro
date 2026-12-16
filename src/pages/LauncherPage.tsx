import React, { useState } from 'react';
import { Play, Radar, Split, Square } from 'lucide-react';
import {
  LaunchProgress,
  PrivateServerSplitMode,
  RobloxAccount
} from '../types/romulti';
import { TranslationDict } from '../i18n/translations';
import { getRoMultiClient } from '../services/romultiClient';

interface LauncherPageProps {
  t: TranslationDict;
  accounts: RobloxAccount[];
  launchProgress: LaunchProgress;
}

export const LauncherPage: React.FC<LauncherPageProps> = ({ t, accounts, launchProgress }) => {
  const api = getRoMultiClient();
  const [selectedIds, setSelectedIds] = useState<string[]>(() => accounts.map((a) => a.id));
  const [placeId, setPlaceId] = useState('');
  const [jobId, setJobId] = useState('');
  const [psLinks, setPsLinks] = useState('');
  const [splitMode, setSplitMode] = useState<PrivateServerSplitMode>('balanced');
  const [maxPerServer, setMaxPerServer] = useState(15);
  const [waveSize, setWaveSize] = useState(20);
  const [waveBreatherSec, setWaveBreatherSec] = useState(45);
  const [previewInfo, setPreviewInfo] = useState<string>('');
  const [radarServers, setRadarServers] = useState<
    Array<{ jobId: string; playing: number; maxPlayers: number; fps: number; ping: number; region: string }>
  >([]);
  const [radarLoading, setRadarLoading] = useState(false);
  const [launchStatus, setLaunchStatus] = useState<string>('');

  const toggleAll = () => {
    if (selectedIds.length === accounts.length) setSelectedIds([]);
    else setSelectedIds(accounts.map((a) => a.id));
  };

  const handlePreviewSplit = async () => {
    const ids = selectedIds.length > 0 ? selectedIds : accounts.map((a) => a.id);
    const res = await api.previewPrivateServerSplit(ids, psLinks, splitMode, maxPerServer);
    setPreviewInfo(
      `Assigned ${res.assignments.length} account(s) across ${res.uniqueValidServers} unique Private Server(s). Invalid lines: ${res.invalidLines.length}`
    );
  };

  const handleLaunchWave = async () => {
    const ids = selectedIds.length > 0 ? selectedIds : accounts.map((a) => a.id);
    if (ids.length === 0) {
      setLaunchStatus('No accounts found. Add accounts in Accounts & Vault first.');
      return;
    }
    setLaunchStatus(`Starting wave for ${ids.length} account(s)...`);
    const res = await api.launchWave(ids, {
      placeId,
      jobId: jobId.trim() || undefined,
      privateServerLinksRaw: psLinks,
      splitMode,
      maxPerServer,
      waveSize,
      waveBreatherSec,
      adaptiveSpacingMs: 4500,
      antiLauncherSpamBrake: true
    });
    if (!res.ok && res.error) setLaunchStatus(`Launch error: ${res.error}`);
    else setLaunchStatus('');
  };

  const handleFetchRadar = async () => {
    setRadarLoading(true);
    try {
      const list = await api.fetchServerRadar(placeId);
      setRadarServers(list);
    } finally {
      setRadarLoading(false);
    }
  };

  return (
    <>
      <div className="grid-2">
        <div className="card">
          <div className="card-header">
            <h3 className="card-title">Wave Launcher &amp; Anti-25 Engine</h3>
            <span className="pill pill-gold">{selectedIds.length || accounts.length} Selected</span>
          </div>

          <div className="field-row">
            <label>Roblox Place ID (Optional — kosongkan untuk Roblox Home)</label>
            <input
              className="input"
              value={placeId}
              onChange={(e) => setPlaceId(e.target.value)}
              placeholder="Kosongkan untuk masuk Home/Lobby, atau isi Place ID"
            />
          </div>
          <div className="field-row">
            <label>Optional JobId (Server Sniper)</label>
            <input
              className="input"
              value={jobId}
              onChange={(e) => setJobId(e.target.value)}
              placeholder="Leave empty for auto/private server"
            />
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
            <div className="field-row">
              <label>Wave Size (Anti-25 Cap)</label>
              <input
                className="input"
                type="number"
                min={1}
                max={25}
                value={waveSize}
                onChange={(e) => setWaveSize(Number(e.target.value))}
              />
            </div>
            <div className="field-row">
              <label>IP Breather (sec)</label>
              <input
                className="input"
                type="number"
                min={0}
                max={180}
                value={waveBreatherSec}
                onChange={(e) => setWaveBreatherSec(Number(e.target.value))}
              />
            </div>
          </div>

          <div style={{ display: 'flex', gap: 10, marginTop: 6 }}>
            <button
              className="btn btn-gold"
              onClick={() => void handleLaunchWave()}
              disabled={accounts.length === 0 || launchProgress.active}
            >
              <Play size={15} /> {t.launch_wave}
            </button>
            {launchProgress.active && (
              <button className="btn btn-danger" onClick={() => void api.cancelWave()}>
                <Square size={14} /> {t.cancel_wave}
              </button>
            )}
            <button className="btn" onClick={toggleAll}>
              {selectedIds.length === accounts.length ? 'Unselect All' : 'Select All'}
            </button>
          </div>
          {(launchStatus || launchProgress.active || launchProgress.message !== 'Idle') && (
            <div style={{ marginTop: 10, fontSize: 12.5, color: 'var(--gold-bright)' }}>
              {launchStatus || launchProgress.message}
            </div>
          )}
        </div>

        <div className="card">
          <div className="card-header">
            <h3 className="card-title">Multi-Private Server Auto-Split</h3>
            <span className="pill pill-green">Anti HTTP 429</span>
          </div>
          <div className="field-row">
            <label>Private Server Links (1 per line, up to 200 servers)</label>
            <textarea
              className="textarea"
              rows={4}
              value={psLinks}
              onChange={(e) => setPsLinks(e.target.value)}
              placeholder="https://www.roblox.com/games/2753915549?privateServerLinkCode=..."
            />
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 120px', gap: 10 }}>
            <div className="field-row">
              <label>Split Mode</label>
              <select
                className="select"
                value={splitMode}
                onChange={(e) => setSplitMode(e.target.value as PrivateServerSplitMode)}
              >
                <option value="balanced">Balanced Split (Round-Robin)</option>
                <option value="max_per_server">Max / Server Cap</option>
                <option value="one_to_one">1 Line = 1 Account</option>
              </select>
            </div>
            <div className="field-row">
              <label>Max / Server</label>
              <input
                className="input"
                type="number"
                min={1}
                max={100}
                value={maxPerServer}
                onChange={(e) => setMaxPerServer(Number(e.target.value))}
              />
            </div>
          </div>
          <button className="btn btn-sm" onClick={() => void handlePreviewSplit()}>
            <Split size={13} /> Preview &amp; Validate Links
          </button>
          {previewInfo && (
            <div style={{ marginTop: 10, fontSize: 12.5, color: 'var(--gold-bright)' }}>{previewInfo}</div>
          )}
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <Radar size={16} color="var(--gold)" /> Live Server Region Radar (SG / JP / US / EU) &amp; Sniper
          </h3>
          <button className="btn btn-sm" onClick={() => void handleFetchRadar()} disabled={radarLoading}>
            {radarLoading ? 'Scanning...' : 'Scan Public Servers'}
          </button>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Region</th>
                <th>Job ID</th>
                <th>Players</th>
                <th>Ping</th>
                <th>Server FPS</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {radarServers.length === 0 ? (
                <tr>
                  <td colSpan={6} style={{ color: 'var(--text-muted)', textAlign: 'center', padding: 20 }}>
                    Click "Scan Public Servers" to inspect live public servers for Place {placeId}.
                  </td>
                </tr>
              ) : (
                radarServers.map((srv) => (
                  <tr key={srv.jobId}>
                    <td>
                      <span className="pill pill-gold">{srv.region}</span>
                    </td>
                    <td style={{ fontFamily: 'var(--font-mono)', fontSize: 12 }}>{srv.jobId}</td>
                    <td>
                      {srv.playing} / {srv.maxPlayers}
                    </td>
                    <td>{srv.ping} ms</td>
                    <td>{srv.fps}</td>
                    <td>
                      <button
                        className="btn btn-green btn-sm"
                        onClick={() => setJobId(srv.jobId)}
                      >
                        Snipe JobId
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>
    </>
  );
};
