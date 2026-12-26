import type { RoMultiBridge } from '../types/romulti';
import { DEFAULT_APP_SETTINGS } from '../constants/defaults';

interface WebView2Host {
  postMessage: (message: unknown) => void;
  addEventListener: (type: 'message', listener: (ev: { data: unknown }) => void) => void;
}

declare global {
  interface Window {
    romulti?: RoMultiBridge;
    chrome?: {
      webview?: WebView2Host;
    };
  }
}

function createWebView2Bridge(webview: WebView2Host): RoMultiBridge {
  let reqId = 0;
  const pending = new Map<number, { resolve: (val: unknown) => void; reject: (err: Error) => void }>();
  const listeners = new Map<string, Set<(payload: unknown) => void>>();

  webview.addEventListener('message', (ev) => {
    let msg: { id?: number; result?: unknown; error?: string; event?: string; payload?: unknown } | null = null;
    if (typeof ev.data === 'string') {
      try {
        msg = JSON.parse(ev.data);
      } catch {
        return;
      }
    } else if (ev.data && typeof ev.data === 'object') {
      msg = ev.data as { id?: number; result?: unknown; error?: string; event?: string; payload?: unknown };
    }
    if (!msg) return;

    if (typeof msg.id === 'number') {
      const entry = pending.get(msg.id);
      if (entry) {
        pending.delete(msg.id);
        if (msg.error) entry.reject(new Error(msg.error));
        else entry.resolve(msg.result);
      }
      return;
    }

    if (msg.event) {
      const set = listeners.get(msg.event);
      if (set) {
        for (const cb of set) cb(msg.payload);
      }
    }
  });

  const call = <T>(method: string, ...args: unknown[]): Promise<T> => {
    const id = ++reqId;
    return new Promise<T>((resolve, reject) => {
      pending.set(id, {
        resolve: resolve as (val: unknown) => void,
        reject
      });
      webview.postMessage(JSON.stringify({ id, method, args }));
    });
  };

  const subscribe = <T>(eventName: string, cb: (payload: T) => void): (() => void) => {
    let set = listeners.get(eventName);
    if (!set) {
      set = new Set();
      listeners.set(eventName, set);
    }
    const wrapped = (p: unknown) => cb(p as T);
    set.add(wrapped);
    return () => {
      set?.delete(wrapped);
    };
  };

  return {
    getAccounts: () => call('getAccounts'),
    addAccountByCookie: (cookie, team) => call('addAccountByCookie', cookie, team),
    bulkImportCookies: (rawText, team) => call('bulkImportCookies', rawText, team),
    openOfficialRobloxLogin: (team) => call('openOfficialRobloxLogin', team),
    updateAccount: (account) => call('updateAccount', account),
    removeAccount: (id) => call('removeAccount', id),
    copyCookie: (id) => call('copyCookie', id),
    openRobloxSignup: (team, username, password, birthDate) => call('openRobloxSignup', team, username, password, birthDate),
    checkCookies: () => call('checkCookies'),
    exportRmpVault: (password) => call('exportRmpVault', password),
    importRmpVault: (password, merge) => call('importRmpVault', password, merge),
    getProxies: () => call('getProxies'),
    upsertProxy: (proxy) => call('upsertProxy', proxy),
    removeProxy: (id) => call('removeProxy', id),
    testProxy: (proxy) => call('testProxy', proxy),
    getSettings: () => call('getSettings'),
    updateSettings: (partial) => call('updateSettings', partial),
    detectClients: () => call('detectClients'),
    browseCustomClient: () => call('browseCustomClient'),
    previewPrivateServerSplit: (accountIds, rawLinks, mode, maxPerServer) =>
      call('previewPrivateServerSplit', accountIds, rawLinks, mode, maxPerServer),
    fetchServerRadar: (placeId) => call('fetchServerRadar', placeId),
    launchSingle: (accountId, placeId, jobId, privateServerLink) =>
      call('launchSingle', accountId, placeId, jobId, privateServerLink),
    launchWave: (accountIds, config) => call('launchWave', accountIds, config),
    cancelWave: () => call('cancelWave'),
    closeAll: () => call('closeAll'),
    closeSingle: (accountId, pid) => call('closeSingle', accountId, pid),
    applyEcoTuning: (smartPeekAccountId) => call('applyEcoTuning', smartPeekAccountId),
    tileWindows: (mode) => call('tileWindows', mode),
    sweepStandbyRam: () => call('sweepStandbyRam'),
    applyBackupRamPagefile: (driveLetter, sizeGb) => call('applyBackupRamPagefile', driveLetter, sizeGb),
    captureLiveScreens: () => call('captureLiveScreens'),
    focusAccountWindow: (pid) => call('focusAccountWindow', pid),
    toggleAfkGuard: (enabled) => call('toggleAfkGuard', enabled),
    rotateNextBatch: () => call('rotateNextBatch'),
    testDiscordWebhook: () => call('testDiscordWebhook'),
    getSystemMetrics: () => call('getSystemMetrics'),
    getLogs: () => call('getLogs'),
    clearLogs: () => call('clearLogs'),
    onLog: (cb) => subscribe('event:log', cb),
    onAccountsUpdated: (cb) => subscribe('event:accounts-updated', cb),
    onLaunchProgress: (cb) => subscribe('event:launch-progress', cb)
  };
}

let cachedWebView2Bridge: RoMultiBridge | null = null;

const fallbackBridge: RoMultiBridge = {
  getAccounts: async () => [],
  addAccountByCookie: async () => ({ ok: false, error: 'Host bridge not attached' }),
  bulkImportCookies: async () => ({ added: 0, failed: 0, duplicatesRemoved: 0, invalidLines: 0 }),
  openOfficialRobloxLogin: async () => ({ ok: false, error: 'Host bridge not attached' }),
  updateAccount: async (acc) => acc,
  removeAccount: async () => true,
  copyCookie: async () => false,
  openRobloxSignup: async () => ({ ok: false, error: 'Host bridge not attached' }),
  checkCookies: async () => ({ ok: 0, expired: 0, unknown: 0 }),
  exportRmpVault: async () => ({ ok: false, error: 'Host bridge not attached' }),
  importRmpVault: async () => ({ ok: false, error: 'Host bridge not attached' }),
  getProxies: async () => [],
  upsertProxy: async (p) => p,
  removeProxy: async () => true,
  testProxy: async () => ({ status: 'untested', pingMs: 0 }),
  getSettings: async () => structuredClone(DEFAULT_APP_SETTINGS),
  updateSettings: async (partial) => ({ ...structuredClone(DEFAULT_APP_SETTINGS), ...partial }),
  detectClients: async () => [],
  browseCustomClient: async () => null,
  previewPrivateServerSplit: async () => ({ assignments: [], uniqueValidServers: 0, invalidLines: [] }),
  fetchServerRadar: async () => [],
  launchSingle: async () => ({ ok: false, error: 'Host bridge not attached' }),
  launchWave: async () => ({ ok: false, error: 'Host bridge not attached' }),
  cancelWave: async () => undefined,
  closeAll: async () => 0,
  closeSingle: async () => false,
  applyEcoTuning: async () => undefined,
  tileWindows: async () => undefined,
  sweepStandbyRam: async () => undefined,
  applyBackupRamPagefile: async () => ({ ok: false, message: 'Host bridge not attached' }),
  captureLiveScreens: async () => [],
  focusAccountWindow: async () => false,
  toggleAfkGuard: async (v) => v,
  rotateNextBatch: async () => undefined,
  testDiscordWebhook: async () => false,
  getSystemMetrics: async () => ({
    cpuUsagePercent: 12,
    totalRamGb: 16,
    usedRamGb: 5.2,
    freeRamGb: 10.8,
    activeInstances: 0,
    sleepingInstances: 0,
    platform: 'browser-preview',
    uptimeSec: 100,
    drives: [{ letter: 'C', label: 'System SSD', freeGb: 64, totalGb: 256, safeMaxPagefileGb: 52 }]
  }),
  getLogs: async () => [],
  clearLogs: async () => undefined,
  onLog: () => () => undefined,
  onAccountsUpdated: () => () => undefined,
  onLaunchProgress: () => () => undefined
};

export function getRoMultiClient(): RoMultiBridge {
  if (window.romulti) return window.romulti;
  if (window.chrome?.webview) {
    if (!cachedWebView2Bridge) {
      cachedWebView2Bridge = createWebView2Bridge(window.chrome.webview);
    }
    return cachedWebView2Bridge;
  }
  return fallbackBridge;
}
