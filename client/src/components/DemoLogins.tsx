import React, { useEffect, useState } from 'react';
import { api, DemoAccount, User } from '../api';
import { useAuth } from '../auth';
import { t } from '../i18n';
import { card, RoleBadge } from './ui';

/** One-click logins for the demo accounts. Renders nothing unless the server offers them (Development only). */
const DemoLogins: React.FC<{ onLoggedIn: (user: User) => void }> = ({ onLoggedIn }) => {
  const { login } = useAuth();
  const [accounts, setAccounts] = useState<DemoAccount[]>([]);
  const [busy, setBusy] = useState<string | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    api
      .getDemoAccounts()
      .then(setAccounts)
      .catch(() => setAccounts([]));
  }, []);

  if (accounts.length === 0) return null;

  const loginAs = async (account: DemoAccount) => {
    setError('');
    setBusy(account.username);
    try {
      onLoggedIn(await login(account.username, account.password, { website: '', formStartedAt: Date.now() - 5000 }));
    } catch (e) {
      setError((e as Error).message);
      setBusy(null);
    }
  };

  return (
    <section className={`${card} mx-auto mt-6 max-w-sm border-dashed p-4`} aria-labelledby="demo-heading">
      <h2 id="demo-heading" className="text-sm font-semibold text-slate-800">
        {t('Demo accounts (development only)')}
      </h2>
      <ul className="mt-2 space-y-1">
        {accounts.map((account) => (
          <li key={account.username}>
            <button
              onClick={() => loginAs(account)}
              disabled={busy !== null}
              className="w-full rounded-md px-3 py-2 text-left hover:bg-cream disabled:opacity-60"
            >
              <span className="flex items-center gap-2">
                <span className="font-medium text-navy underline">
                  {busy === account.username ? t('Logging in…') : t('Log in as {name}', { name: account.username })}
                </span>
                <RoleBadge role={account.role} />
              </span>
              <span className="block text-xs text-slate-700">
                {account.description} · {t('password')} <code>{account.password}</code>
              </span>
            </button>
          </li>
        ))}
      </ul>
      {error && <p className="mt-2 text-sm text-red-700">{error}</p>}
    </section>
  );
};

export default DemoLogins;
