import React, { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { User } from '../api';
import { homeFor, useAuth } from '../auth';
import DemoLogins from '../components/DemoLogins';
import { card, ErrorBox, Field, primaryButton, textLink, useSpamFields } from '../components/ui';
import { safeNext, usePageMeta } from '../site';

const Login: React.FC = () => {
  const [params] = useSearchParams();
  const as = params.get('as');
  const title = as === 'staff' ? 'Staff sign-in' : as === 'driver' ? 'Driver sign-in' : 'Log in';
  usePageMeta({ title, description: 'Log in to your Bacchus Shipping account to order drinks and follow your deliveries.' });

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
    if (!username.trim()) found.username = 'Enter your username.';
    if (!password) found.password = 'Enter your password.';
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
        {as === 'staff' && <p className="mb-4 text-sm text-slate-700">For shop staff (distributors) and administrators.</p>}
        <form onSubmit={submit} noValidate className="mt-4 space-y-4">
          {honeypotField}
          <Field label="Username" name="username" value={username} onChange={(e) => setUsername(e.target.value)}
            autoComplete="username" required maxLength={50} error={errors.username} />
          <Field label="Password" name="password" type="password" value={password} onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password" required maxLength={100} error={errors.password} />
          <ErrorBox message={error} />
          <button type="submit" disabled={submitting} className={`${primaryButton} w-full`}>
            {submitting ? 'Please wait…' : 'Log in'}
          </button>
        </form>
        <p className="mt-4 text-sm text-slate-700">
          No account yet?{' '}
          <Link to={`/register${params.get('next') ? `?next=${encodeURIComponent(params.get('next')!)}` : ''}`} className={textLink}>
            Register
          </Link>
        </p>
      </div>
      <DemoLogins onLoggedIn={done} />
    </>
  );
};

export default Login;
