import React, { useState } from 'react';
import { Copy, RefreshCw, UserPlus } from 'lucide-react';
import { getRoMultiClient } from '../services/romultiClient';
import { generateBirthDate, generatePassword, generateUsername } from '../utils/credentials';

interface SignupHelperProps {
  team: string;
  onRefresh: () => Promise<void>;
}

export const SignupHelper: React.FC<SignupHelperProps> = ({ team, onRefresh }) => {
  const api = getRoMultiClient();
  const [username, setUsername] = useState(generateUsername);
  const [password, setPassword] = useState(generatePassword);
  const [birthDate, setBirthDate] = useState(generateBirthDate);
  const [message, setMessage] = useState('');
  const [open, setOpen] = useState(false);

  const regenerate = () => {
    setUsername(generateUsername());
    setPassword(generatePassword());
    setBirthDate(generateBirthDate());
    setMessage('');
  };

  const copy = (label: string, value: string) =>
    navigator.clipboard.writeText(value).then(
      () => setMessage(`${label} copied`),
      () => setMessage(`Could not copy, select the ${label.toLowerCase()} manually`)
    );

  const handleSignup = async () => {
    setOpen(true);
    setMessage('The form is filled in for you. Finish the signup in the Roblox window and keep this page open.');
    try {
      const res = await api.openRobloxSignup(team || 'Default', username.trim(), password, birthDate);
      if (!res.ok || !res.account) {
        setMessage(`Signup: ${res.error}`);
      } else if (res.account.username.toLowerCase() === username.trim().toLowerCase()) {
        await api.updateAccount({ ...res.account, notes: `Password: ${password} | Birth date: ${birthDate}` });
        setMessage(`Saved ${res.account.username} with its password`);
      } else {
        setMessage(`Saved ${res.account.username}. Username differs from the field above, so the password was NOT saved.`);
      }
      await onRefresh();
    } catch (err) {
      setMessage(`Signup failed: ${err instanceof Error ? err.message : String(err)}`);
    } finally {
      setOpen(false);
    }
  };

  return (
    <div className="card">
      <div className="card-header">
        <h3 className="card-title">New Account Helper</h3>
        <button className="btn btn-sm" onClick={regenerate} disabled={open}>
          <RefreshCw size={13} /> Generate
        </button>
      </div>
      <div className="grid-2">
        <div className="field-row">
          <label>Username (change it here too if Roblox says it is taken)</label>
          <div style={{ display: 'flex', gap: 8 }}>
            <input className="input" value={username} onChange={(e) => setUsername(e.target.value)} />
            <button className="btn" title="Copy username" onClick={() => void copy('Username', username)}>
              <Copy size={13} />
            </button>
          </div>
        </div>
        <div className="field-row">
          <label>Password</label>
          <div style={{ display: 'flex', gap: 8 }}>
            <input className="input" value={password} onChange={(e) => setPassword(e.target.value)} />
            <button className="btn" title="Copy password" onClick={() => void copy('Password', password)}>
              <Copy size={13} />
            </button>
          </div>
        </div>
      </div>
      <div className="field-row">
        <label>Birth date (random, 18+)</label>
        <input
          className="input"
          type="date"
          value={birthDate}
          onChange={(e) => setBirthDate(e.target.value)}
        />
      </div>
      <button className="btn btn-gold" onClick={() => void handleSignup()} disabled={open}>
        <UserPlus size={14} /> Open Roblox Signup
      </button>
      {message && <div style={{ marginTop: 10, color: 'var(--text-muted)' }}>{message}</div>}
    </div>
  );
};
