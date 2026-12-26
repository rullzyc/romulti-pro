import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Monitor, RefreshCw, RotateCcw, Maximize2, PauseCircle, X } from 'lucide-react';
import { getRoMultiClient } from '../services/romultiClient';
import { LiveScreenFrame } from '../types/romulti';

type GridPreset = 'auto' | '5x2' | '4x3' | '4x4' | '5x4';

const ORDER_STORAGE_KEY = 'romulti_live_screens_order';

export const LiveScreensPage: React.FC = () => {
  const api = getRoMultiClient();
  const [frames, setFrames] = useState<LiveScreenFrame[]>([]);
  const [preset, setPreset] = useState<GridPreset>('auto');
  const [paused, setPaused] = useState(false);
  const [dragKey, setDragKey] = useState<string | null>(null);
  const [order, setOrder] = useState<string[]>(() => {
    try {
      const raw = localStorage.getItem(ORDER_STORAGE_KEY);
      return raw ? (JSON.parse(raw) as string[]) : [];
    } catch {
      return [];
    }
  });

  const refreshFrames = useCallback(async () => {
    try {
      const data = await api.captureLiveScreens();
      setFrames(data);
    } catch {
      // ignore transient capture errors
    }
  }, [api]);

  useEffect(() => {
    void refreshFrames();
    if (paused) return;
    const timer = setInterval(() => {
      void refreshFrames();
    }, 1200);
    return () => clearInterval(timer);
  }, [paused, refreshFrames]);

  const orderedFrames = useMemo(() => {
    const map = new Map(frames.map((f) => [f.username || String(f.pid), f]));
    const result: LiveScreenFrame[] = [];
    for (const key of order) {
      const f = map.get(key);
      if (f) {
        result.push(f);
        map.delete(key);
      }
    }
    for (const rest of map.values()) {
      result.push(rest);
    }
    return result;
  }, [frames, order]);

  const saveOrder = (keys: string[]) => {
    setOrder(keys);
    try {
      localStorage.setItem(ORDER_STORAGE_KEY, JSON.stringify(keys));
    } catch {
      // ignore
    }
  };

  const handleDropOn = (targetKey: string) => {
    if (!dragKey || dragKey === targetKey) return;
    const currentKeys = orderedFrames.map((f) => f.username || String(f.pid));
    const fromIdx = currentKeys.indexOf(dragKey);
    const toIdx = currentKeys.indexOf(targetKey);
    if (fromIdx < 0 || toIdx < 0) return;
    const next = [...currentKeys];
    const [moved] = next.splice(fromIdx, 1);
    next.splice(toIdx, 0, moved);
    saveOrder(next);
    setDragKey(null);
  };

  const cols = useMemo(() => {
    if (preset === '5x2' || preset === '5x4') return 5;
    if (preset === '4x3' || preset === '4x4') return 4;
    const n = orderedFrames.length;
    if (n <= 1) return 1;
    if (n <= 4) return 2;
    if (n <= 9) return 3;
    if (n <= 16) return 4;
    return 5;
  }, [preset, orderedFrames.length]);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
      <div className="card" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 12 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
          <Monitor size={18} color="var(--gold)" />
          <div>
            <div style={{ fontWeight: 700, fontSize: 15 }}>Live Screens Wall ({orderedFrames.length} Active)</div>
            <div style={{ fontSize: 12, color: 'var(--muted)' }}>
              Drag header to reorder slots · Click screen to focus Roblox window
            </div>
          </div>
        </div>

        <div style={{ display: 'flex', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
          {(['auto', '5x2', '4x3', '4x4', '5x4'] as GridPreset[]).map((p) => (
            <button
              key={p}
              className={`btn btn-sm ${preset === p ? 'btn-primary' : ''}`}
              onClick={() => setPreset(p)}
            >
              {p.toUpperCase()}
            </button>
          ))}
          <button className="btn btn-sm" onClick={() => setPaused((v) => !v)}>
            <PauseCircle size={13} /> {paused ? 'Resume' : 'Pause'}
          </button>
          <button className="btn btn-sm" onClick={() => void refreshFrames()}>
            <RefreshCw size={13} /> Refresh
          </button>
          <button className="btn btn-sm" onClick={() => saveOrder([])}>
            <RotateCcw size={13} /> Reset Order
          </button>
        </div>
      </div>

      {orderedFrames.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', padding: '48px 20px', color: 'var(--muted)' }}>
          No active Roblox windows detected yet. Launch accounts from <strong>Launcher &amp; Servers</strong> to see live previews here.
        </div>
      ) : (
        <div
          style={{
            display: 'grid',
            gridTemplateColumns: `repeat(${cols}, minmax(0, 1fr))`,
            gap: 12
          }}
        >
          {orderedFrames.map((frame) => {
            const key = frame.username || String(frame.pid);
            return (
              <div
                key={key}
                draggable
                onDragStart={() => setDragKey(key)}
                onDragOver={(e) => e.preventDefault()}
                onDrop={() => handleDropOn(key)}
                className="card"
                style={{
                  padding: 0,
                  overflow: 'hidden',
                  borderColor: dragKey === key ? 'var(--gold)' : undefined
                }}
              >
                <div
                  style={{
                    display: 'flex',
                    justifyContent: 'space-between',
                    alignItems: 'center',
                    padding: '7px 10px',
                    background: 'rgba(255,255,255,0.03)',
                    borderBottom: '1px solid var(--border)',
                    cursor: 'grab',
                    fontSize: 12
                  }}
                >
                  <span style={{ fontWeight: 700, color: 'var(--gold-bright)' }}>@{frame.username}</span>
                  <div style={{ display: 'flex', alignItems: 'center', gap: 6, color: 'var(--muted)' }}>
                    <span>{frame.memoryMb} MB</span>
                    <button
                      className="btn btn-sm"
                      style={{ padding: '2px 6px' }}
                      title="Focus Window"
                      onClick={() => void api.focusAccountWindow(frame.pid)}
                    >
                      <Maximize2 size={11} />
                    </button>
                    <button
                      className="btn btn-danger btn-sm"
                      style={{ padding: '2px 6px' }}
                      title="Close This Roblox"
                      onClick={() => void api.closeSingle(frame.accountId, frame.pid).then(() => refreshFrames())}
                    >
                      <X size={11} />
                    </button>
                  </div>
                </div>

                <div
                  onClick={() => void api.focusAccountWindow(frame.pid)}
                  style={{
                    aspectRatio: '16 / 9',
                    background: '#050608',
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    cursor: 'pointer'
                  }}
                >
                  {frame.imageBase64 ? (
                    <img
                      src={`data:image/jpeg;base64,${frame.imageBase64}`}
                      alt={frame.username}
                      style={{ width: '100%', height: '100%', objectFit: 'cover', display: 'block' }}
                    />
                  ) : (
                    <span style={{ fontSize: 12, color: 'var(--muted)' }}>
                      PID {frame.pid} · {frame.responding ? 'Running' : 'Not Responding'}
                    </span>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
};
