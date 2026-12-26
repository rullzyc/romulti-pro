export type LanguageCode = 'en' | 'id' | 'tl';

export type EcoModeId = 'standard' | 'light' | 'eco' | 'super_potato' | 'ultimate';

export type ClientType = 'official' | 'bloxstrap' | 'corestrap' | 'fishstrap' | 'voidstrap' | 'froststrap' | 'custom';

export interface RobloxClientInfo {
  id: string;
  name: string;
  type: ClientType;
  exePath: string;
  version?: string;
  detected: boolean;
}

export type PresenceState = 'offline' | 'online' | 'in_game' | 'in_studio' | 'launching' | 'frozen' | 'rejoining';

export interface RobloxAccount {
  id: string;
  username: string;
  displayName: string;
  userId: number;
  cookie: string; // Stored encrypted in vault; masked in renderer when needed
  avatarUrl?: string;
  team: string;
  notes?: string;
  customClientId?: string;
  proxyId?: string;
  privateServerLink?: string;
  lastPlaceId?: string;
  lastJobId?: string;
  presence: PresenceState;
  pid?: number;
  windowHandle?: string;
  cpuPercent?: number;
  memoryMb?: number;
  sleeping?: boolean;
  lastErrorCode?: number;
  lastHeartbeatAt?: number;
  addedAt: number;
  cookieStatus?: 'ok' | 'expired';
}

export type PrivateServerSplitMode = 'balanced' | 'max_per_server' | 'one_to_one';

export interface PrivateServerAssignment {
  accountId: string;
  username: string;
  rawLink: string;
  canonicalLink: string;
  placeId?: string;
  linkCode?: string;
  valid: boolean;
  error?: string;
}

export interface ProxyEndpoint {
  id: string;
  label: string;
  host: string;
  port: number;
  protocol: 'http' | 'https' | 'socks5';
  username?: string;
  password?: string;
  enabled: boolean;
  waveLimit: number; // default 20
  lastPingMs?: number;
  lastStatus?: 'ok' | 'auth_407' | 'unreachable' | 'untested';
}

export interface EcoSettings {
  activeMode: EcoModeId;
  fpsCap: number;
  cpuCapPercent: number; // Mode 4 default: 80%
  coolMode: boolean;
  sleepMode: boolean;
  smartPeekAccountId?: string;
  smoothWorkCoreSplit: boolean;
  autoMuteAudio: boolean;
  vramMipmapFlags: boolean;
  standbyRamSweepIntervalMin: number;
  backupRamDrive: string;
  backupRamSizeGb: number; // 0 = Auto, 4..128
}

export interface AfkGuardSettings {
  enabled: boolean;
  dualSensorWatchdog: boolean;
  antiAfkEngineV3: boolean;
  antiAfkIntervalSec: number;
  presencePollIntervalSec: number;
  freezeTimeoutSec: number;
  autoRejoinOnError: boolean;
  rejoinDelaySec: number;
  handledErrorCodes: number[];
  batchRotationEnabled: boolean;
  batchSize: number;
  rotationIntervalMin: number;
  schedule24hEnabled: boolean;
  scheduleStartHour: number;
  scheduleEndHour: number;
}

export interface MacroStep {
  id: string;
  type: 'key' | 'mouse_click' | 'mouse_move' | 'delay' | 'wait_pixel_color';
  key?: string;
  x?: number;
  y?: number;
  button?: 'left' | 'right';
  delayMs?: number;
  targetHex?: string;
  tolerance?: number;
  timeoutMs?: number;
}

export interface AutomationSettings {
  focusSyncEnabled: boolean;
  focusSyncHotkey: string; // F8
  focusSyncScope: 'all_active' | 'checked_only';
  focusSyncSelectedAccountIds: string[];
  focusShieldCurtain: boolean;
  autoClickerEnabled: boolean;
  autoClickerHotkey: string; // F6
  autoClickerCps: number;
  autoClickerButton: 'left' | 'right';
  macroHotkeyRecord: string; // F9
  macroHotkeyPlay: string; // F10
  macroLoop: boolean;
  macroSteps: MacroStep[];
}

export interface RemoteSettings {
  telegramEnabled: boolean;
  telegramBotToken: string;
  telegramAllowedChatIds: string;
  discordEnabled: boolean;
  discordWebhookUrl: string;
  discordAlertIntervalMin: number;
  discordAlertOnDisconnect: boolean;
}

export interface LaunchWaveConfig {
  placeId: string;
  jobId?: string;
  privateServerLinksRaw: string;
  splitMode: PrivateServerSplitMode;
  maxPerServer: number;
  waveSize: number; // default 20
  waveBreatherSec: number; // default 45s Anti-25 IP Wave Breather
  adaptiveSpacingMs: number; // 4000-5000ms for >20 accounts
  antiLauncherSpamBrake: boolean;
}

export interface ServerRegionEntry {
  jobId: string;
  playing: number;
  maxPlayers: number;
  fps: number;
  ping: number;
  region: 'SG' | 'JP' | 'US' | 'EU' | 'AU' | 'UNKNOWN';
}

export interface AppSettings {
  language: LanguageCode;
  minimizeToTray: boolean;
  startMinimized: boolean;
  selectedClientId: string;
  customClients: RobloxClientInfo[];
  eco: EcoSettings;
  afkGuard: AfkGuardSettings;
  automation: AutomationSettings;
  remote: RemoteSettings;
  authOnlyProxyBridge: boolean;
  proxyBridgePort: number;
}

export interface LiveScreenFrame {
  accountId: string;
  username: string;
  pid: number;
  title: string;
  memoryMb: number;
  responding: boolean;
  sleeping: boolean;
  imageBase64?: string;
}

export interface ActivityLogEntry {
  id: string;
  timestamp: number;
  level: 'info' | 'success' | 'warn' | 'error';
  category: 'vault' | 'launcher' | 'eco' | 'afk' | 'proxy' | 'remote' | 'automation' | 'system';
  message: string;
}

export interface SystemMetrics {
  cpuUsagePercent: number;
  totalRamGb: number;
  usedRamGb: number;
  freeRamGb: number;
  activeInstances: number;
  sleepingInstances: number;
  platform: string;
  uptimeSec: number;
  drives: Array<{ letter: string; label: string; freeGb: number; totalGb: number; safeMaxPagefileGb: number }>;
}

export interface LaunchProgress {
  active: boolean;
  total: number;
  completed: number;
  currentAccount?: string;
  breatherRemainingSec: number;
  cancelled: boolean;
  message: string;
}


export interface RoMultiBridge {
  getAccounts: () => Promise<RobloxAccount[]>;
  addAccountByCookie: (cookie: string, team?: string) => Promise<{ ok: boolean; account?: RobloxAccount; error?: string }>;
  bulkImportCookies: (rawText: string, team?: string) => Promise<{
    added: number;
    failed: number;
    duplicatesRemoved: number;
    invalidLines: number;
  }>;
  openOfficialRobloxLogin: (team?: string) => Promise<{ ok: boolean; account?: RobloxAccount; error?: string }>;
  updateAccount: (account: RobloxAccount) => Promise<RobloxAccount>;
  removeAccount: (id: string) => Promise<boolean>;
  copyCookie: (id: string) => Promise<boolean>;
  openRobloxSignup: (team: string, username: string, password: string, birthDate: string) => Promise<{ ok: boolean; account?: RobloxAccount; error?: string }>;
  checkCookies: () => Promise<{ ok: number; expired: number; unknown: number }>;

  exportRmpVault: (password: string) => Promise<{ ok: boolean; filePath?: string; error?: string }>;
  importRmpVault: (password: string, merge?: boolean) => Promise<{ ok: boolean; importedAccounts?: number; error?: string }>;

  getProxies: () => Promise<ProxyEndpoint[]>;
  upsertProxy: (proxy: ProxyEndpoint) => Promise<ProxyEndpoint>;
  removeProxy: (id: string) => Promise<boolean>;
  testProxy: (proxy: ProxyEndpoint) => Promise<{ status: ProxyEndpoint['lastStatus']; pingMs: number }>;

  getSettings: () => Promise<AppSettings>;
  updateSettings: (partial: Partial<AppSettings>) => Promise<AppSettings>;
  detectClients: () => Promise<RobloxClientInfo[]>;
  browseCustomClient: () => Promise<RobloxClientInfo | null>;

  previewPrivateServerSplit: (
    accountIds: string[],
    rawLinks: string,
    mode: PrivateServerSplitMode,
    maxPerServer: number
  ) => Promise<{
    assignments: Array<{ accountId: string; username: string; canonicalLink: string; placeId?: string }>;
    uniqueValidServers: number;
    invalidLines: Array<{ line: number; raw: string; error: string }>;
  }>;
  fetchServerRadar: (placeId: string) => Promise<Array<{
    jobId: string;
    playing: number;
    maxPlayers: number;
    fps: number;
    ping: number;
    region: string;
  }>>;

  launchSingle: (accountId: string, placeId: string, jobId?: string, privateServerLink?: string) => Promise<{ ok: boolean; error?: string }>;
  launchWave: (accountIds: string[], config: LaunchWaveConfig) => Promise<{ ok: boolean; error?: string }>;
  cancelWave: () => Promise<void>;
  closeAll: () => Promise<number>;
  closeSingle: (accountId: string, pid?: number) => Promise<boolean>;

  applyEcoTuning: (smartPeekAccountId?: string) => Promise<void>;
  tileWindows: (mode: 'grid' | 'mini' | 'stack_behind_first') => Promise<void>;
  sweepStandbyRam: () => Promise<void>;
  applyBackupRamPagefile: (driveLetter: string, sizeGb: number) => Promise<{ ok: boolean; message: string }>;
  captureLiveScreens: () => Promise<LiveScreenFrame[]>;
  focusAccountWindow: (pid: number) => Promise<boolean>;

  toggleAfkGuard: (enabled: boolean) => Promise<boolean>;
  rotateNextBatch: () => Promise<void>;
  testDiscordWebhook: () => Promise<boolean>;

  getSystemMetrics: () => Promise<SystemMetrics>;
  getLogs: () => Promise<ActivityLogEntry[]>;
  clearLogs: () => Promise<void>;

  onLog: (cb: (entry: ActivityLogEntry) => void) => () => void;
  onAccountsUpdated: (cb: (accounts: RobloxAccount[]) => void) => () => void;
  onLaunchProgress: (cb: (progress: LaunchProgress) => void) => () => void;
}
