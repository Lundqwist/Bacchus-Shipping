import React, { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { User } from '../api';
import { homeFor, useAuth } from '../auth';
import DemoLogins from '../components/DemoLogins';
import { card, ErrorBox, Field, primaryButton, textLink, useSpamFields } from '../components/ui';
import { t } from '../i18n';
import { safeNext, usePageMeta } from '../site';

const Login: React.FC = () => {
  const [params] = useSearchParams();
  const as = params.get('as');
  const title = as === 'staff' ? t('Staff sign-in') : as === 'driver' ? t('Driver sign-in') : t('Log in');
  usePageMeta({ title, description: t('Log in to your Bacchus Shipping account to order drinks and follow your deliveries.') });

  const { login } = useAuth();
  const navigate = useNavigate();
  const { spam, honeypotField } = useSpamFields();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [errors, setErrors] = useState<{ username?: string; password?: string }>({});
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const done = (user: User) => navigate(safeNext(params.get('next'), homeFor(user)), { replace: true });

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    const found: typeof errors = {};
    if (!username.trim()) found.username = t('Enter your username.');
    if (!password) found.password = t('Enter your password.');
    setErrors(found);
    if (Object.keys(found).length) return;

    setError('');
    setSubmitting(true);
    try {
      done(await login(username.trim(), password, spam()));
    } catch (err) {
      setError((err as Error).message);
      setSubmitting(false);
    }
  };

  return (
    <>
      <div className={`${card} mx-auto max-w-sm p-6`}>
        <h1 className="mb-1 font-serif text-3xl font-bold text-navy">{title}</h1>
        {as === 'staff' && <p className="mb-4 text-sm text-slate-700">{t('For shop staff (distributors) and administrators.')}</p>}
        <form onSubmit={submit} noValidate className="mt-4 space-y-4">
          {honeypotField}
          <Field label={t('Username')} name="username" value={username} onChange={(e) => setUsername(e.target.value)}
            autoComplete="username" required maxLength={50} error={errors.username} />
          <Field label={t('Password')} name="password" type="password" value={password} onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password" required maxLength={100} error={errors.password} />
          <ErrorBox message={error} />
          <button type="submit" disabled={submitting} className={`${primaryButton} w-full`}>
            {submitting ? t('Please wait…') : t('Log in')}
          </button>
        </form>
        <p className="mt-4 text-sm text-slate-700">
          {t('No account yet?')}{' '}
          <Link to={`/register${params.get('next') ? `?next=${encodeURIComponent(params.get('next')!)}` : ''}`} className={textLink}>
            {t('Register')}
          </Link>
        </p>
      </div>
      <DemoLogins onLoggedIn={done} />
    </>
  );
};

export default Login;
