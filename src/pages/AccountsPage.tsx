import React, { useState } from 'react';
import { Download, Globe, KeyRound, Play, Plus, Trash2, Upload } from 'lucide-react';
import { ProxyEndpoint, RobloxAccount, RobloxClientInfo } from '../types/romulti';
import { TranslationDict } from '../i18n/translations';
import { getRoMultiClient } from '../services/romultiClient';

interface AccountsPageProps {
  t: TranslationDict;
  accounts: RobloxAccount[];
  proxies: ProxyEndpoint[];
  clients: RobloxClientInfo[];
  onRefresh: () => Promise<void>;
}

export const AccountsPage: React.FC<AccountsPageProps> = ({
  t,
  accounts,
  proxies,
  clients,
  onRefresh
}) => {
  const api = getRoMultiClient();
  const [cookieInput, setCookieInput] = useState('');
  const [bulkInput, setBulkInput] = useState('');
  const [teamInput, setTeamInput] = useState('Default');
  const [vaultPassword, setVaultPassword] = useState('');
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const handleAddCookie = async () => {
    if (!cookieInput.trim()) return;
    setBusy(true);
    setStatusMsg(null);
    const res = await api.addAccountByCookie(cookieInput, teamInput || 'Default');
    setBusy(false);
    if (res.ok) {
      setCookieInput('');
      setStatusMsg(`Added ${res.account?.username}`);
      await onRefresh();
    } else {
      setStatusMsg(`Error: ${res.error}`);
    }
  };

  const handleBulkImport = async () => {
    if (!bulkInput.trim()) return;
    setBusy(true);
    setStatusMsg('Validating cookies...');
    const res = await api.bulkImportCookies(bulkInput, teamInput || 'Default');
    setBusy(false);
    setBulkInput('');
    setStatusMsg(
      `Bulk import: +${res.added} added, ${res.failed} failed, ${res.duplicatesRemoved} duplicates, ${res.invalidLines} invalid`
    );
    await onRefresh();
  };

  const handleOfficialLogin = async () => {
    setBusy(true);
    const res = await api.openOfficialRobloxLogin(teamInput || 'Default');
    setBusy(false);
    setStatusMsg(res.ok ? `Signed in as ${res.account?.username}` : `Login: ${res.error}`);
    await onRefresh();
  };

  const handleExportVault = async () => {
    if (vaultPassword.length < 4) {
      setStatusMsg('Enter a backup password (min 4 chars)');
      return;
    }
    const res = await api.exportRmpVault(vaultPassword);
    setStatusMsg(res.ok ? `Exported to ${res.filePath}` : `Export: ${res.error}`);
  };

  const handleImportVault = async () => {
    if (vaultPassword.length < 4) {
      setStatusMsg('Enter the .rmpvault password');
      return;
    }
    const res = await api.importRmpVault(vaultPassword, true);
    setStatusMsg(res.ok ? `Imported ${res.importedAccounts} account(s)` : `Import: ${res.error}`);
    await onRefresh();
  };

  return (
    <>
      {statusMsg && (
        <div className="card" style={{ borderColor: 'var(--border-gold)', padding: '10px 14px' }}>
          <b>{statusMsg}</b>
        </div>
      )}

      <div className="grid-2">
        <div className="card">
          <div className="card-header">
            <h3 className="card-title">{t.add_account} / {t.official_login}</h3>
          </div>
          <div className="field-row">
            <label>Team / Group Name</label>
            <input
              className="input"
              value={teamInput}
              onChange={(e) => setTeamInput(e.target.value)}
              placeholder="Default"
            />
          </div>
          <div className="field-row">
            <label>.ROBLOSECURITY Cookie</label>
            <input
              className="input"
              type="password"
              value={cookieInput}
              onChange={(e) => setCookieInput(e.target.value)}
              placeholder="_|WARNING:-DO-NOT-SHARE-THIS..."
            />
          </div>
          <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
            <button className="btn btn-gold" onClick={() => void handleAddCookie()} disabled={busy}>
              <Plus size={14} /> {t.add_account}
            </button>
            <button className="btn" onClick={() => void handleOfficialLogin()} disabled={busy}>
              <Globe size={14} /> {t.official_login}
            </button>
          </div>
        </div>

        <div className="card">
          <div className="card-header">
            <h3 className="card-title">{t.bulk_import} &amp; .rmpvault Backup</h3>
          </div>
          <div className="field-row">
            <label>Paste 1–500+ Cookies (raw or user:pass:cookie per line)</label>
            <textarea
              className="textarea"
              rows={3}
              value={bulkInput}
              onChange={(e) => setBulkInput(e.target.value)}
              placeholder="_|WARNING:-DO-NOT-SHARE-THIS..."
            />
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginBottom: 12 }}>
            <button className="btn btn-gold btn-sm" onClick={() => void handleBulkImport()} disabled={busy}>
              <Upload size={13} /> {t.bulk_import}
            </button>
          </div>
          <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
            <KeyRound size={15} color="var(--gold)" />
            <input
              className="input"
              type="password"
              placeholder=".rmpvault password"
              value={vaultPassword}
              onChange={(e) => setVaultPassword(e.target.value)}
            />
            <button className="btn btn-sm" onClick={() => void handleExportVault()}>
              <Download size={13} /> {t.export_vault}
            </button>
            <button className="btn btn-sm" onClick={() => void handleImportVault()}>
              <Upload size={13} /> {t.import_vault}
            </button>
          </div>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Encrypted Local Vault ({accounts.length} Accounts)</h3>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Account</th>
                <th>Team</th>
                <th>Status</th>
                <th>Proxy</th>
                <th>Client .exe</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {accounts.length === 0 ? (
                <tr>
                  <td colSpan={6} style={{ color: 'var(--text-muted)', textAlign: 'center', padding: 24 }}>
                    No accounts in vault yet. Add a cookie or use Official Roblox Login above.
                  </td>
                </tr>
              ) : (
                accounts.map((acc) => (
                  <tr key={acc.id}>
                    <td>
                      <div style={{ fontWeight: 700 }}>{acc.username}</div>
                      <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>ID: {acc.userId}</div>
                    </td>
                    <td>
                      <input
                        className="input"
                        style={{ padding: '4px 8px', width: 110 }}
                        value={acc.team}
                        onChange={(e) =>
                          void api.updateAccount({ ...acc, team: e.target.value }).then(onRefresh)
                        }
                      />
                    </td>
                    <td>
                      <span
                        className={`pill ${
                          acc.presence === 'in_game'
                            ? 'pill-green'
                            : acc.presence === 'launching'
                              ? 'pill-gold'
                              : 'pill-muted'
                        }`}
                      >
                        {acc.presence}
                      </span>
                    </td>
                    <td>
                      <select
                        className="select"
                        style={{ padding: '4px 8px', width: 130 }}
                        value={acc.proxyId || ''}
                        onChange={(e) =>
                          void api
                            .updateAccount({ ...acc, proxyId: e.target.value || undefined })
                            .then(onRefresh)
                        }
                      >
                        <option value="">Auto Wave</option>
                        {proxies.map((p) => (
                          <option key={p.id} value={p.id}>
                            {p.label}
                          </option>
                        ))}
                      </select>
                    </td>
                    <td>
                      <select
                        className="select"
                        style={{ padding: '4px 8px', width: 140 }}
                        value={acc.customClientId || ''}
                        onChange={(e) =>
                          void api
                            .updateAccount({ ...acc, customClientId: e.target.value || undefined })
                            .then(onRefresh)
                        }
                      >
                        <option value="">Global Default</option>
                        {clients.map((c) => (
                          <option key={c.id} value={c.id}>
                            {c.name}
                          </option>
                        ))}
                      </select>
                    </td>
                    <td>
                      <div style={{ display: 'flex', gap: 6 }}>
                        <button
                          className="btn btn-green btn-sm"
                          onClick={() =>
                            void api.launchSingle(acc.id, acc.lastPlaceId || '', undefined, acc.privateServerLink)
                          }
                        >
                          <Play size={12} /> Launch
                        </button>
                        <button
                          className="btn btn-danger btn-sm"
                          onClick={() => void api.removeAccount(acc.id).then(onRefresh)}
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
