import React, { useState } from 'react';
import { Activity, Network, Plus, Trash2 } from 'lucide-react';
import { getRoMultiClient } from '../services/romultiClient';
import { AppSettings, ProxyEndpoint } from '../types/romulti';

interface ProxyPageProps {
  proxies: ProxyEndpoint[];
  settings: AppSettings;
  onRefreshProxies: () => Promise<void>;
  onUpdateSettings: (partial: Partial<AppSettings>) => Promise<void>;
}

export const ProxyPage: React.FC<ProxyPageProps> = ({
  proxies,
  settings,
  onRefreshProxies,
  onUpdateSettings
}) => {
  const api = getRoMultiClient();
  const [label, setLabel] = useState('Proxy #1');
  const [host, setHost] = useState('');
  const [port, setPort] = useState(8080);
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');

  const handleAddProxy = async () => {
    if (!host.trim()) return;
    await api.upsertProxy({
      id: `${Date.now()}`,
      label: label.trim() || host,
      host: host.trim(),
      port: Number(port) || 8080,
      protocol: 'http',
      username: username.trim() || undefined,
      password: password || undefined,
      enabled: true,
      waveLimit: 20,
      lastStatus: 'untested'
    });
    setHost('');
    await onRefreshProxies();
  };

  return (
    <>
      <div className="grid-2">
        <div className="card">
          <div className="card-header">
            <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <Network size={16} color="var(--gold)" /> Smart Auth-Only Multi-Proxy Bridge
            </h3>
            <span className="pill pill-green">~0 MB Bandwidth</span>
          </div>
          <p style={{ fontSize: 12.5, color: 'var(--text-muted)', marginTop: 0 }}>
            Routes ONLY Roblox auth &amp; gamejoin (~5 KB/account) through proxies while UDP gameplay and textures stay 100% direct. Rotates Wave #1 (Real IP) → Wave #2 (Proxy #1) → Wave #3 (Proxy #2) to bypass Roblox per-IP rate limits.
          </p>
          <div className="toggle-row">
            <span>Auth-Only Proxy Bridge Enabled</span>
            <input
              type="checkbox"
              checked={settings.authOnlyProxyBridge}
              onChange={(e) =>
                void onUpdateSettings({ authOnlyProxyBridge: e.target.checked })
              }
            />
          </div>
          <div className="field-row" style={{ marginTop: 10 }}>
            <label>Local Loopback Bridge Port</label>
            <input
              className="input"
              type="number"
              value={settings.proxyBridgePort}
              onChange={(e) =>
                void onUpdateSettings({ proxyBridgePort: Number(e.target.value) })
              }
            />
          </div>
        </div>

        <div className="card">
          <div className="card-header">
            <h3 className="card-title">Add Upstream Proxy</h3>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
            <div className="field-row">
              <label>Label</label>
              <input className="input" value={label} onChange={(e) => setLabel(e.target.value)} />
            </div>
            <div className="field-row">
              <label>Port</label>
              <input
                className="input"
                type="number"
                value={port}
                onChange={(e) => setPort(Number(e.target.value))}
              />
            </div>
          </div>
          <div className="field-row">
            <label>Host / IP</label>
            <input
              className="input"
              value={host}
              onChange={(e) => setHost(e.target.value)}
              placeholder="123.45.67.89"
            />
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
            <div className="field-row">
              <label>Username (optional)</label>
              <input className="input" value={username} onChange={(e) => setUsername(e.target.value)} />
            </div>
            <div className="field-row">
              <label>Password (optional)</label>
              <input
                className="input"
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
              />
            </div>
          </div>
          <button className="btn btn-gold" onClick={() => void handleAddProxy()}>
            <Plus size={14} /> Add Proxy
          </button>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Configured Proxies ({proxies.length})</h3>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Label</th>
                <th>Endpoint</th>
                <th>Status</th>
                <th>Ping</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {proxies.length === 0 ? (
                <tr>
                  <td colSpan={5} style={{ color: 'var(--text-muted)', textAlign: 'center', padding: 20 }}>
                    No proxies configured. Wave #1 uses your real PC IP (up to 20 accounts).
                  </td>
                </tr>
              ) : (
                proxies.map((p) => (
                  <tr key={p.id}>
                    <td>{p.label}</td>
                    <td style={{ fontFamily: 'var(--font-mono)' }}>
                      {p.host}:{p.port}
                    </td>
                    <td>
                      <span
                        className={`pill ${
                          p.lastStatus === 'ok'
                            ? 'pill-green'
                            : p.lastStatus === 'auth_407' || p.lastStatus === 'unreachable'
                              ? 'pill-red'
                              : 'pill-muted'
                        }`}
                      >
                        {p.lastStatus || 'untested'}
                      </span>
                    </td>
                    <td>{p.lastPingMs ? `${p.lastPingMs} ms` : '—'}</td>
                    <td>
                      <div style={{ display: 'flex', gap: 6 }}>
                        <button
                          className="btn btn-sm"
                          onClick={() => void api.testProxy(p).then(onRefreshProxies)}
                        >
                          <Activity size={12} /> Test CONNECT
                        </button>
                        <button
                          className="btn btn-danger btn-sm"
                          onClick={() => void api.removeProxy(p.id).then(onRefreshProxies)}
                        >
                          <Trash2 size={12} />
                        </button>
                      </div>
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
