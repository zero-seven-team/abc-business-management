import type { UserProfile } from '@/types/auth';

const TOKEN_STORAGE_KEY = 'abc_bm_access_token_v1';
const USER_STORAGE_KEY = 'abc_bm_current_user_v1';
const EXPIRES_STORAGE_KEY = 'abc_bm_token_expires_v1';

export type AuthRevocationReason = 'expired' | 'locked' | 'revoked';

type AuthRevokedListener = (reason: AuthRevocationReason) => void;

const listeners = new Set<AuthRevokedListener>();

export function getStoredAccessToken(): string | null {
  try {
    return localStorage.getItem(TOKEN_STORAGE_KEY);
  } catch {
    return null;
  }
}

export function getStoredUser(): UserProfile | null {
  try {
    const raw = localStorage.getItem(USER_STORAGE_KEY);
    if (!raw) return null;
    return JSON.parse(raw) as UserProfile;
  } catch {
    return null;
  }
}

export function saveAuthSession(
  accessToken: string,
  user: UserProfile,
  expiresAt?: string
): void {
  try {
    localStorage.setItem(TOKEN_STORAGE_KEY, accessToken);
    localStorage.setItem(USER_STORAGE_KEY, JSON.stringify(user));
    if (expiresAt) {
      localStorage.setItem(EXPIRES_STORAGE_KEY, expiresAt);
    }
  } catch {
    // Bỏ qua lỗi khi trình duyệt chặn bộ nhớ cục bộ
  }
}

export function updateStoredUser(user: UserProfile): void {
  try {
    localStorage.setItem(USER_STORAGE_KEY, JSON.stringify(user));
  } catch {
    // Bỏ qua lỗi khi trình duyệt chặn bộ nhớ cục bộ
  }
}

export function clearAuthSession(): void {
  try {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    localStorage.removeItem(USER_STORAGE_KEY);
    localStorage.removeItem(EXPIRES_STORAGE_KEY);
  } catch {
    // Bỏ qua lỗi khi trình duyệt chặn bộ nhớ cục bộ
  }
}

export function subscribeAuthRevoked(listener: AuthRevokedListener): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function notifyAuthRevoked(reason: AuthRevocationReason): void {
  clearAuthSession();
  for (const listener of listeners) {
    listener(reason);
  }
}
