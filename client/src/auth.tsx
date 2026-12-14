// Keeps track of who is logged in, and shares it with every page through a React "context".
// A context is a way to share a value with all components below a provider,
// without passing it down by hand through every component in between.
import React, { createContext, useCallback, useContext, useEffect, useRef, useState } from 'react';
import { api, RegisterData, SpamFields, User } from './api';
import { t } from './i18n';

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
  showInactiveAccountNotice: () => void;
}

// The context starts as "undefined"; AuthProvider below fills in the real value.
const AuthContext = createContext<AuthState | undefined>(undefined);

/** Wrap the app in this (see App.tsx) so every page can call useAuth(). */
export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  // useState keeps a value between redraws. Calling setUser(...) changes it and redraws the components that use it.
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);
  const [inactiveAccountNotice, setInactiveAccountNotice] = useState(false);
  const inactiveAccountDialog = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    if (inactiveAccountNotice && inactiveAccountDialog.current && !inactiveAccountDialog.current.open) {
      inactiveAccountDialog.current.showModal();
    }
  }, [inactiveAccountNotice]);

  // Restore the session from the auth cookie on page load.
  // The empty [] means: run this only once, when the component first appears.
  useEffect(() => {
    api
      .me()
      .then((currentUser) => {
        setUser(currentUser);
        setInactiveAccountNotice(!currentUser.isActive);
      })                                  // the cookie was valid: remember the user
      .catch(() => setUser(null))         // no cookie, or it expired: nobody is logged in
      .finally(() => setLoading(false));  // either way, we know now
  }, []);

  // useCallback keeps the same function between redraws, so components using it don't redraw for nothing.
  // "async" functions can "await" a Promise (a result that arrives later, like a server answer).
  const login = useCallback(async (username: string, password: string, spam: SpamFields) => {
    const signedIn = await api.login(username, password, spam);
    setUser(signedIn);
    setInactiveAccountNotice(!signedIn.isActive);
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
    <AuthContext.Provider value={{
      user,
      loading,
      login,
      register,
      logout,
      setUser,
      showInactiveAccountNotice: () => setInactiveAccountNotice(true),
    }}>
      {children}
      <dialog
        ref={inactiveAccountDialog}
        aria-labelledby="inactive-account-title"
        aria-describedby="inactive-account-message"
        className="w-[calc(100%-2rem)] max-w-md rounded-xl border border-cream-dark bg-cream p-6 text-slate-900 shadow-2xl"
        onClose={() => setInactiveAccountNotice(false)}
      >
        <h2 id="inactive-account-title" className="font-serif text-xl font-bold text-navy">
          {t('Account inactive')}
        </h2>
        <p id="inactive-account-message" className="mt-3 text-slate-700">
          {t('Your account is inactive. Please contact an Admin for help.')}
        </p>
        <div className="mt-6 flex justify-end">
          <button
            type="button"
            className="rounded-md bg-navy px-4 py-2 text-sm font-medium text-cream hover:bg-navy-light"
            onClick={() => inactiveAccountDialog.current?.close()}
          >
            {t('OK')}
          </button>
        </div>
      </dialog>
    </AuthContext.Provider>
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
