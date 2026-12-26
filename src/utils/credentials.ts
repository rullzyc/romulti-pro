const LETTERS = 'abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ';
const DIGITS = '23456789';
const SYMBOLS = '!@#$%*?';

const randomInt = (max: number): number => {
  // Rejection sampling avoids modulo bias
  const limit = Math.floor(0x100000000 / max) * max;
  const buf = new Uint32Array(1);
  do crypto.getRandomValues(buf);
  while (buf[0] >= limit);
  return buf[0] % max;
};

const pick = (chars: string, length: number): string =>
  Array.from({ length }, () => chars[randomInt(chars.length)]).join('');

// Roblox usernames: 3-20 characters, letters and digits
export const generateUsername = (): string => pick(LETTERS, 8) + pick(DIGITS, 4);

export const generatePassword = (): string => {
  const chars = [
    ...pick(LETTERS, 12),
    ...pick(DIGITS, 2),
    ...pick(SYMBOLS, 2)
  ];
  for (let i = chars.length - 1; i > 0; i--) {
    const j = randomInt(i + 1);
    [chars[i], chars[j]] = [chars[j], chars[i]];
  }
  return chars.join('');
};

// Random adult birth date (age 19-30) as YYYY-MM-DD
export const generateBirthDate = (): string => {
  const year = new Date().getFullYear() - 30 + randomInt(11);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${year}-${pad(1 + randomInt(12))}-${pad(1 + randomInt(28))}`;
};
