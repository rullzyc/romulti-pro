import { describe, expect, it } from 'vitest';
import { AccountFilter, filterAccounts } from '../src/utils/filterAccounts';
import { RobloxAccount } from '../src/types/romulti';

const make = (username: string, extra: Partial<RobloxAccount> = {}): RobloxAccount => ({
  id: username,
  username,
  displayName: username,
  userId: 1,
  cookie: '',
  team: 'Default',
  presence: 'offline',
  addedAt: 0,
  ...extra
});

const base: AccountFilter = { query: '', team: '', status: 'all', sort: 'added' };
const accounts = [
  make('zed', { team: 'B', presence: 'in_game' }),
  make('amy', { team: 'A', cookieStatus: 'expired' })
];
const names = (f: Partial<AccountFilter>) => filterAccounts(accounts, { ...base, ...f }).map((a) => a.username);

describe('filterAccounts', () => {
  it('searches, filters and sorts without mutating input', () => {
    expect(names({ query: ' AM ' })).toEqual(['amy']);
    expect(names({ team: 'B' })).toEqual(['zed']);
    expect(names({ status: 'active' })).toEqual(['zed']);
    expect(names({ status: 'expired' })).toEqual(['amy']);
    expect(names({ sort: 'username' })).toEqual(['amy', 'zed']);
    expect(names({})).toEqual(['zed', 'amy']);
  });
});
