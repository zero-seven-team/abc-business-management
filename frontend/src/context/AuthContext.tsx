import React, {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from 'react';
import { useNavigate } from 'react-router-dom';
import type { LoginRequest, UserProfile, UserRole } from '@/types/auth';
import {
  clearAuthSession,
  getStoredAccessToken,
  getStoredUser,
  saveAuthSession,
  subscribeAuthRevoked,
  updateStoredUser,
} from '@/services/authStorage';
import {
  getCurrentUserProfile,
  loginWithCredentials,
} from '@/services/authService';

interface AuthContextValue {
  user: UserProfile | null;
  accessToken: string | null;
  isAuthenticated: boolean;
  isInitializing: boolean;
  login: (credentials: LoginRequest) => Promise<UserProfile>;
  logout: () => void;
  refreshProfile: () => Promise<void>;
  hasRole: (...roles: UserRole[]) => boolean;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({
  children,
}) => {
  const navigate = useNavigate();
  const [accessToken, setAccessToken] = useState<string | null>(() =>
    getStoredAccessToken()
  );
  const [user, setUser] = useState<UserProfile | null>(() => getStoredUser());
  const [isInitializing, setIsInitializing] = useState<boolean>(() =>
    Boolean(getStoredAccessToken())
  );

  useEffect(() => {
    const unsubscribe = subscribeAuthRevoked((reason) => {
      setAccessToken(null);
      setUser(null);
      setIsInitializing(false);
      navigate(`/login?reason=${reason}`, { replace: true });
    });
    return unsubscribe;
  }, [navigate]);

  useEffect(() => {
    const token = getStoredAccessToken();
    if (!token) {
      setIsInitializing(false);
      return;
    }

    const controller = new AbortController();
    getCurrentUserProfile(controller.signal)
      .then((profile) => {
        setUser(profile);
        updateStoredUser(profile);
      })
      .catch(() => {
        // Interceptor sẽ xử lý 401/403; nếu lỗi mạng vẫn giữ session tạm hoặc xóa khi không có user
        if (!getStoredUser()) {
          clearAuthSession();
          setAccessToken(null);
          setUser(null);
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setIsInitializing(false);
        }
      });

    return () => controller.abort();
  }, []);

  const login = useCallback(async (credentials: LoginRequest) => {
    const response = await loginWithCredentials(credentials);
    saveAuthSession(response.accessToken, response.user, response.expiresAt);
    setAccessToken(response.accessToken);
    setUser(response.user);
    return response.user;
  }, []);

  const logout = useCallback(() => {
    clearAuthSession();
    setAccessToken(null);
    setUser(null);
    navigate('/login', { replace: true });
  }, [navigate]);

  const refreshProfile = useCallback(async () => {
    const profile = await getCurrentUserProfile();
    setUser(profile);
    updateStoredUser(profile);
  }, []);

  const hasRole = useCallback(
    (...roles: UserRole[]) => {
      if (!user) return false;
      return roles.includes(user.role);
    },
    [user]
  );

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      accessToken,
      isAuthenticated: Boolean(accessToken && user),
      isInitializing,
      login,
      logout,
      refreshProfile,
      hasRole,
    }),
    [accessToken, hasRole, isInitializing, login, logout, refreshProfile, user]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth phải được sử dụng bên trong AuthProvider.');
  }
  return ctx;
}
