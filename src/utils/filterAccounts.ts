import { RobloxAccount } from '../types/romulti';

export type AccountStatusFilter = 'all' | 'active' | 'offline' | 'expired';
export type AccountSort = 'added' | 'username' | 'team';

export interface AccountFilter {
  query: string;
  team: string; // '' = all teams
  status: AccountStatusFilter;
  sort: AccountSort;
}

export const filterAccounts = (accounts: RobloxAccount[], f: AccountFilter): RobloxAccount[] => {
  const q = f.query.trim().toLowerCase();
  const result = accounts.filter((a) => {
    if (q && !`${a.username} ${a.displayName} ${a.userId}`.toLowerCase().includes(q)) return false;
    if (f.team && a.team !== f.team) return false;
    if (f.status === 'active') return a.presence !== 'offline';
    if (f.status === 'offline') return a.presence === 'offline';
    if (f.status === 'expired') return a.cookieStatus === 'expired';
    return true;
  });

  if (f.sort === 'username') result.sort((a, b) => a.username.localeCompare(b.username));
  if (f.sort === 'team') {
    result.sort((a, b) => a.team.localeCompare(b.team) || a.username.localeCompare(b.username));
  }
  return result;
};
