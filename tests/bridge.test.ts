import { describe, expect, it } from 'vitest';
import { DEFAULT_APP_SETTINGS } from '../src/constants/defaults';
import { TRANSLATIONS } from '../src/i18n/translations';

describe('RoMulti Pro Open UI Config', () => {
  it('defines default settings and all supported languages', () => {
    expect(DEFAULT_APP_SETTINGS.eco.activeMode).toBe('ultimate');
    expect(DEFAULT_APP_SETTINGS.afkGuard.enabled).toBe(true);
    expect(TRANSLATIONS.en.nav_live).toBe('Live Screens');
    expect(TRANSLATIONS.id.nav_live).toBe('Layar Langsung');
    expect(TRANSLATIONS.tl.nav_live).toBe('Live Screens');
  });
});
