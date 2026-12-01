import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { api, RegisterData, SpamFields, User } from './api';

interface AuthState {
  user: User | null;
  loading: boolean;
  login: (username: string, password: string, spam: SpamFields) => Promise<User>;
  register: (data: RegisterData) => Promise<User>;
  logout: () => Promise<void>;
  setUser: (user: User) => void;
}

const AuthContext = createContext<AuthState | undefined>(undefined);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);

  // Restore the session from the auth cookie on page load.
  useEffect(() => {
    api
      .me()
      .then(setUser)
      .catch(() => setUser(null))
      .finally(() => setLoading(false));
  }, []);

  const login = useCallback(async (username: string, password: string, spam: SpamFields) => {
    const signedIn = await api.login(username, password, spam);
    setUser(signedIn);
    return signedIn;
  }, []);

  const register = useCallback(async (data: RegisterData) => {
    const created = await api.register(data);
    setUser(created);
    return created;
  }, []);

  const logout = useCallback(async () => {
    await api.logout();
    setUser(null);
  }, []);

  return (
    <AuthContext.Provider value={{ user, loading, login, register, logout, setUser }}>{children}</AuthContext.Provider>
  );
};

export function useAuth(): AuthState {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>');
  return context;
}

/** Where each role starts after logging in. */
export function homeFor(user: User): string {
  switch (user.role) {
    case 'Distributor':
      return '/staff';
    case 'Driver':
      return '/driver';
    case 'Admin':
      return '/admin';
    default:
      return '/shop';
  }
}
