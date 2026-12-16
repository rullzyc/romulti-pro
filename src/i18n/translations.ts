import { LanguageCode } from '../types/romulti';

export interface TranslationDict {
  nav_dashboard: string;
  nav_accounts: string;
  nav_launcher: string;
  nav_live: string;
  nav_eco: string;
  nav_afk: string;
  nav_proxy: string;
  nav_remote: string;
  nav_settings: string;
  status_free_open: string;
  close_all: string;
  active_instances: string;
  total_accounts: string;
  cpu_usage: string;
  ram_usage: string;
  quick_launch: string;
  laptop_estimator: string;
  activity_log: string;
  add_account: string;
  bulk_import: string;
  official_login: string;
  export_vault: string;
  import_vault: string;
  launch_wave: string;
  cancel_wave: string;
  apply_eco: string;
  sweep_ram: string;
}

export const TRANSLATIONS: Record<LanguageCode, TranslationDict> = {
  en: {
    nav_dashboard: 'Dashboard',
    nav_accounts: 'Accounts & Vault',
    nav_launcher: 'Launcher & Servers',
    nav_live: 'Live Screens',
    nav_eco: 'Eco Modes',
    nav_afk: 'AFK Guard & Macro',
    nav_proxy: 'Proxy Bridge',
    nav_remote: 'Telegram & Discord',
    nav_settings: 'Settings & Guide',
    status_free_open: '100% Free & Open',
    close_all: 'Close All Roblox',
    active_instances: 'Active Instances',
    total_accounts: 'Saved Accounts',
    cpu_usage: 'CPU Load',
    ram_usage: 'Memory Used',
    quick_launch: 'Quick Launch Team',
    laptop_estimator: 'Laptop Capacity Estimator',
    activity_log: 'Live Activity Log',
    add_account: 'Add Cookie',
    bulk_import: 'Bulk Import (500+)',
    official_login: 'Official Roblox Login',
    export_vault: 'Export .rmpvault',
    import_vault: 'Import .rmpvault',
    launch_wave: 'Launch Wave',
    cancel_wave: 'Cancel Wave',
    apply_eco: 'Apply Eco Tuning',
    sweep_ram: 'Sweep Standby RAM'
  },
  id: {
    nav_dashboard: 'Dasbor',
    nav_accounts: 'Akun & Brankas',
    nav_launcher: 'Launcher & Server',
    nav_live: 'Layar Langsung',
    nav_eco: 'Mode Hemat (Eco)',
    nav_afk: 'AFK Guard & Makro',
    nav_proxy: 'Jembatan Proxy',
    nav_remote: 'Telegram & Discord',
    nav_settings: 'Pengaturan & Panduan',
    status_free_open: '100% Gratis & Terbuka',
    close_all: 'Tutup Semua Roblox',
    active_instances: 'Akun Aktif',
    total_accounts: 'Total Akun',
    cpu_usage: 'Beban CPU',
    ram_usage: 'Penggunaan RAM',
    quick_launch: 'Jalankan Tim Cepat',
    laptop_estimator: 'Estimator Kapasitas Laptop',
    activity_log: 'Log Aktivitas Langsung',
    add_account: 'Tambah Cookie',
    bulk_import: 'Impor Massal (500+)',
    official_login: 'Login Resmi Roblox',
    export_vault: 'Ekspor .rmpvault',
    import_vault: 'Impor .rmpvault',
    launch_wave: 'Mulai Gelombang',
    cancel_wave: 'Batalkan',
    apply_eco: 'Terapkan Eco',
    sweep_ram: 'Bersihkan RAM Standby'
  },
  tl: {
    nav_dashboard: 'Dashboard',
    nav_accounts: 'Mga Account & Vault',
    nav_launcher: 'Launcher & Server',
    nav_live: 'Live Screens',
    nav_eco: 'Mga Eco Mode',
    nav_afk: 'AFK Guard & Macro',
    nav_proxy: 'Proxy Bridge',
    nav_remote: 'Telegram & Discord',
    nav_settings: 'Settings & Gabay',
    status_free_open: '100% Libre & Bukas',
    close_all: 'Isara Lahat ng Roblox',
    active_instances: 'Aktibong Account',
    total_accounts: 'Naka-save na Account',
    cpu_usage: 'Gamit ng CPU',
    ram_usage: 'Gamit ng RAM',
    quick_launch: 'Mabilisang Launch',
    laptop_estimator: 'Laptop Capacity Estimator',
    activity_log: 'Live na Activity Log',
    add_account: 'Magdagdag ng Cookie',
    bulk_import: 'Bulk Import (500+)',
    official_login: 'Opisyal na Roblox Login',
    export_vault: 'I-export ang .rmpvault',
    import_vault: 'I-import ang .rmpvault',
    launch_wave: 'Simulan ang Wave',
    cancel_wave: 'Kanselahin',
    apply_eco: 'Ilapat ang Eco',
    sweep_ram: 'Linisin ang Standby RAM'
  }
};
