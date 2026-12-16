import { AppSettings, EcoModeId } from '../types/romulti';

export interface EcoModePreset {
  id: EcoModeId;
  number: number;
  name: string;
  badge: string;
  description: string;
  windowLabel: string;
  visualsLabel: string;
  audioHeatLabel: string;
  feelLabel: string;
  powerSavedPercent: number;
  afkComfortPercent: number;
  defaultFpsCap: number;
  defaultCpuCap: number;
  autoMute: boolean;
  vramMipmap: boolean;
  coolMode: boolean;
  sleepMode: boolean;
  smoothWorkSplit: boolean;
}

export const ECO_MODE_PRESETS: Record<EcoModeId, EcoModePreset> = {
  standard: {
    id: 'standard',
    number: 1,
    name: 'Mode 1: Standard',
    badge: 'NORMAL',
    description: 'Standard Roblox visuals and 60 FPS cap with multi-instance mutex support.',
    windowLabel: 'Normal / Resizable',
    visualsLabel: 'Default + 60 FPS',
    audioHeatLabel: 'Normal audio',
    feelLabel: 'Full visual fidelity',
    powerSavedPercent: 20,
    afkComfortPercent: 60,
    defaultFpsCap: 60,
    defaultCpuCap: 100,
    autoMute: false,
    vramMipmap: false,
    coolMode: false,
    sleepMode: false,
    smoothWorkSplit: false
  },
  light: {
    id: 'light',
    number: 2,
    name: 'Mode 2: Light',
    badge: 'ECO LIGHT',
    description: 'Compact windows, 30 FPS cap, and muted background audio for 4–8 accounts.',
    windowLabel: 'Compact Grid',
    visualsLabel: 'Low textures + 30 FPS',
    audioHeatLabel: 'Auto mute',
    feelLabel: 'Light multitasking',
    powerSavedPercent: 45,
    afkComfortPercent: 75,
    defaultFpsCap: 30,
    defaultCpuCap: 95,
    autoMute: true,
    vramMipmap: true,
    coolMode: false,
    sleepMode: false,
    smoothWorkSplit: false
  },
  eco: {
    id: 'eco',
    number: 3,
    name: 'Mode 3: Eco',
    badge: 'ECO',
    description: 'Mini grid windows, 20 FPS cap, mipmap VRAM saver, and standby RAM trimming.',
    windowLabel: 'Mini Grid (320×240)',
    visualsLabel: 'Plain + 20 FPS',
    audioHeatLabel: 'Auto mute + RAM trim',
    feelLabel: 'Smooth for 8–16 alts',
    powerSavedPercent: 68,
    afkComfortPercent: 85,
    defaultFpsCap: 20,
    defaultCpuCap: 85,
    autoMute: true,
    vramMipmap: true,
    coolMode: false,
    sleepMode: false,
    smoothWorkSplit: true
  },
  super_potato: {
    id: 'super_potato',
    number: 4,
    name: 'Mode 4: Super Potato',
    badge: 'SUPER POTATO',
    description: 'Tiny windows, 15 FPS cap, safe 80% CPU cap (20% Windows buffer), and aggressive RAM sweep.',
    windowLabel: 'Tiny (200×150)',
    visualsLabel: 'Ultra-plain + 15 FPS',
    audioHeatLabel: 'Auto mute + 80% CPU Cap',
    feelLabel: 'Fast 10–25+ account load',
    powerSavedPercent: 85,
    afkComfortPercent: 92,
    defaultFpsCap: 15,
    defaultCpuCap: 80,
    autoMute: true,
    vramMipmap: true,
    coolMode: true,
    sleepMode: false,
    smoothWorkSplit: true
  },
  ultimate: {
    id: 'ultimate',
    number: 5,
    name: 'Mode 5: Ultimate',
    badge: 'ULTIMATE · CORE SAVERS',
    description: 'Sleep Mode (~0% GPU + Smart Peek 1 account), Cool Mode (-15 to -30°C), Smooth Work core split, Extra RAM Saver & Smart Wave Launch.',
    windowLabel: 'Mini / Tiny / Sleep Mode',
    visualsLabel: 'Ultra-plain + 10 FPS safe cap',
    audioHeatLabel: 'Auto mute + Cool Mode',
    feelLabel: 'Coolest, smooth while working',
    powerSavedPercent: 100,
    afkComfortPercent: 100,
    defaultFpsCap: 10,
    defaultCpuCap: 80,
    autoMute: true,
    vramMipmap: true,
    coolMode: true,
    sleepMode: true,
    smoothWorkSplit: true
  }
};

// 30 common Roblox disconnect / freeze / auth error codes handled by 24/7 AFK Guard
export const ROBLOX_AFK_ERROR_CODES: number[] = [
  256, 260, 261, 262, 264, 266, 267, 268, 271, 272,
  273, 274, 275, 277, 278, 279, 280, 282, 284, 285,
  286, 291, 292, 403, 429, 517, 524, 529, 769, 772
];

export const DEFAULT_APP_SETTINGS: AppSettings = {
  language: 'en',
  minimizeToTray: true,
  startMinimized: false,
  selectedClientId: 'official',
  customClients: [],
  eco: {
    activeMode: 'ultimate',
    fpsCap: 10,
    cpuCapPercent: 80,
    coolMode: true,
    sleepMode: true,
    smoothWorkCoreSplit: true,
    autoMuteAudio: true,
    vramMipmapFlags: true,
    standbyRamSweepIntervalMin: 5,
    backupRamDrive: 'C',
    backupRamSizeGb: 0
  },
  afkGuard: {
    enabled: true,
    dualSensorWatchdog: true,
    antiAfkEngineV3: true,
    antiAfkIntervalSec: 180,
    presencePollIntervalSec: 30,
    freezeTimeoutSec: 90,
    autoRejoinOnError: true,
    rejoinDelaySec: 6,
    handledErrorCodes: ROBLOX_AFK_ERROR_CODES,
    batchRotationEnabled: false,
    batchSize: 10,
    rotationIntervalMin: 120,
    schedule24hEnabled: false,
    scheduleStartHour: 0,
    scheduleEndHour: 24
  },
  automation: {
    focusSyncEnabled: false,
    focusSyncHotkey: 'F8',
    focusSyncScope: 'all_active',
    focusSyncSelectedAccountIds: [],
    focusShieldCurtain: true,
    autoClickerEnabled: false,
    autoClickerHotkey: 'F6',
    autoClickerCps: 10,
    autoClickerButton: 'left',
    macroHotkeyRecord: 'F9',
    macroHotkeyPlay: 'F10',
    macroLoop: true,
    macroSteps: []
  },
  remote: {
    telegramEnabled: false,
    telegramBotToken: '',
    telegramAllowedChatIds: '',
    discordEnabled: false,
    discordWebhookUrl: '',
    discordAlertIntervalMin: 30,
    discordAlertOnDisconnect: true
  },
  authOnlyProxyBridge: true,
  proxyBridgePort: 18888
};
