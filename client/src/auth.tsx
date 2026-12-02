// Keeps track of who is logged in, and shares it with every page through a React "context".
// A context is a way to share a value with all components below a provider,
// without passing it down by hand through every component in between.
import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { api, RegisterData, SpamFields, User } from './api';

/** Everything the rest of the app can read or call about the login. */
// An "interface" describes the shape of an object: its fields and their types.
interface AuthState {
  // The logged-in user, or null when nobody is logged in. ("|" means "or".)
  user: User | null;
  // True while we are still asking the server who is logged in (when the page first loads).
  loading: boolean;
  login: (username: string, password: string, spam: SpamFields) => Promise<User>;
  register: (data: RegisterData) => Promise<User>;
  logout: () => Promise<void>;
  setUser: (user: User) => void;
}

// The context starts as "undefined"; AuthProvider below fills in the real value.
const AuthContext = createContext<AuthState | undefined>(undefined);

/** Wrap the app in this (see App.tsx) so every page can call useAuth(). */
export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  // useState keeps a value between redraws. Calling setUser(...) changes it and redraws the components that use it.
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);

  // Restore the session from the auth cookie on page load.
  // The empty [] means: run this only once, when the component first appears.
  useEffect(() => {
    api
      .me()
      .then(setUser)                      // the cookie was valid: remember the user
      .catch(() => setUser(null))         // no cookie, or it expired: nobody is logged in
      .finally(() => setLoading(false));  // either way, we know now
  }, []);

  // useCallback keeps the same function between redraws, so components using it don't redraw for nothing.
  // "async" functions can "await" a Promise (a result that arrives later, like a server answer).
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

  // Hand the values to every component inside the provider.
  return (
    <AuthContext.Provider value={{ user, loading, login, register, logout, setUser }}>{children}</AuthContext.Provider>
  );
};

/** Use this in a component to get the logged-in user and the login/logout functions. */
// Functions starting with "use" are React "hooks": they may only be called inside components.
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
