import React, { useState } from 'react';
import { Bot, Send } from 'lucide-react';
import { getRoMultiClient } from '../services/romultiClient';
import { AppSettings } from '../types/romulti';

interface RemotePageProps {
  settings: AppSettings;
  onUpdateSettings: (partial: Partial<AppSettings>) => Promise<void>;
}

export const RemotePage: React.FC<RemotePageProps> = ({ settings, onUpdateSettings }) => {
  const api = getRoMultiClient();
  const { remote } = settings;
  const [testResult, setTestResult] = useState<string>('');

  const handleTestDiscord = async () => {
    const ok = await api.testDiscordWebhook();
    setTestResult(ok ? 'Discord embed sent!' : 'Failed to send Discord webhook (check URL).');
  };

  return (
    <div className="grid-2">
      <div className="card">
        <div className="card-header">
          <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <Bot size={16} color="var(--gold)" /> Telegram Phone Remote
          </h3>
        </div>
        <div className="toggle-row">
          <span>Enable Telegram Bot Listener</span>
          <input
            type="checkbox"
            checked={remote.telegramEnabled}
            onChange={(e) =>
              void onUpdateSettings({ remote: { ...remote, telegramEnabled: e.target.checked } })
            }
          />
        </div>
        <div className="field-row" style={{ marginTop: 10 }}>
          <label>Bot Token (from @BotFather, stored encrypted locally)</label>
          <input
            className="input"
            type="password"
            value={remote.telegramBotToken}
            onChange={(e) =>
              void onUpdateSettings({ remote: { ...remote, telegramBotToken: e.target.value } })
            }
            placeholder="123456789:ABC..."
          />
        </div>
        <div className="field-row">
          <label>Allowed Chat IDs (comma-separated, leave blank for any)</label>
          <input
            className="input"
            value={remote.telegramAllowedChatIds}
            onChange={(e) =>
              void onUpdateSettings({ remote: { ...remote, telegramAllowedChatIds: e.target.value } })
            }
            placeholder="987654321"
          />
        </div>
        <div className="card" style={{ padding: 12, background: 'var(--bg)' }}>
          <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 6 }}>Supported Bot Commands</div>
          <div style={{ fontFamily: 'var(--font-mono)', fontSize: 12, color: 'var(--text-muted)', lineHeight: 1.7 }}>
            /menu · /status · /ss (Live Screenshot) · /sleep · /wake · /rotate_next · /close_all
          </div>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Discord Webhook Alerts</h3>
        </div>
        <div className="toggle-row">
          <span>Enable Scheduled Discord Reports</span>
          <input
            type="checkbox"
            checked={remote.discordEnabled}
            onChange={(e) =>
              void onUpdateSettings({ remote: { ...remote, discordEnabled: e.target.checked } })
            }
          />
        </div>
        <div className="toggle-row">
          <span>Alert Immediately on Disconnect</span>
          <input
            type="checkbox"
            checked={remote.discordAlertOnDisconnect}
            onChange={(e) =>
              void onUpdateSettings({
                remote: { ...remote, discordAlertOnDisconnect: e.target.checked }
              })
            }
          />
        </div>
        <div className="field-row" style={{ marginTop: 10 }}>
          <label>Discord Webhook URL</label>
          <input
            className="input"
            type="password"
            value={remote.discordWebhookUrl}
            onChange={(e) =>
              void onUpdateSettings({ remote: { ...remote, discordWebhookUrl: e.target.value } })
            }
            placeholder="https://discord.com/api/webhooks/..."
          />
        </div>
        <div className="field-row">
          <label>Report Interval (minutes)</label>
          <input
            className="input"
            type="number"
            min={5}
            max={1440}
            value={remote.discordAlertIntervalMin}
            onChange={(e) =>
              void onUpdateSettings({
                remote: { ...remote, discordAlertIntervalMin: Number(e.target.value) }
              })
            }
          />
        </div>
        <button className="btn btn-gold" onClick={() => void handleTestDiscord()}>
          <Send size={14} /> Send Test Webhook
        </button>
        {testResult && <div style={{ marginTop: 8, fontSize: 12.5 }}>{testResult}</div>}
      </div>
    </div>
  );
};
