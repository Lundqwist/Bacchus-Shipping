import React, { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { useAuth } from '../auth';
import { card, ErrorBox, Field, primaryButton, textLink, useSpamFields } from '../components/ui';
import { t } from '../i18n';
import { safeNext, useMinimumAge, usePageMeta } from '../site';

// The "create an account" page (/register).

// One possible error message per form field. Partial<...> means every field is optional.
type Errors = Partial<Record<'username' | 'email' | 'password' | 'confirm' | 'dateOfBirth' | 'phone' | 'acceptTerms', string>>;

/** Whole years between a yyyy-mm-dd date and today. */
export function ageFrom(dateOfBirth: string, today = new Date()): number {
  // "1990-06-15" → [1990, 6, 15]
  const [y, m, d] = dateOfBirth.split('-').map(Number);
  let age = today.getFullYear() - y;
  // One year less if this year's birthday hasn't come yet. (getMonth() counts from 0, hence the + 1.)
  if (today.getMonth() + 1 < m || (today.getMonth() + 1 === m && today.getDate() < d)) age--;
  return age;
}

const Register: React.FC = () => {
  usePageMeta({
    title: t('Create an account'),
    description: t('Register with Bacchus Shipping to order wine, beer and spirits for home delivery. You must be of legal drinking age.'),
  });
  const minimumAge = useMinimumAge();
  const { register } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const { spam, honeypotField } = useSpamFields();
  // All the form's fields in one object.
  const [form, setForm] = useState({ username: '', email: '', password: '', confirm: '', dateOfBirth: '', phone: '', acceptTerms: false });
  const [errors, setErrors] = useState<Errors>({});
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  // Updates one field when the user types. Checkboxes give true/false (checked), other inputs give text (value).
  const set = (key: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [key]: e.target.type === 'checkbox' ? e.target.checked : e.target.value }));

  // Checks every field and returns the error messages. The same rules are checked again on the server.
  // The /.../.test(text) parts are regular expressions (text patterns), e.g. "something@something.xx" for emails.
  const validate = (): Errors => {
    const found: Errors = {};
    if (!/^[a-zA-Z0-9_.-]{3,50}$/.test(form.username.trim()))
      found.username = t("3–50 characters: letters, digits, '_', '.' or '-'.");
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(form.email.trim())) found.email = t('Enter a valid email address.');
    if (form.password.length < 8) found.password = t('At least 8 characters.');
    if (form.confirm !== form.password) found.confirm = t("The passwords don't match.");
    if (!form.dateOfBirth) found.dateOfBirth = t('Date of birth is required.');
    else if (new Date(form.dateOfBirth) > new Date()) found.dateOfBirth = t("Date of birth can't be in the future.");
    else if (ageFrom(form.dateOfBirth) < minimumAge) found.dateOfBirth = t('You must be at least {age} to shop with us.', { age: minimumAge });
    if (form.phone && !/^\+?[0-9 ()-]{6,20}$/.test(form.phone.trim())) found.phone = t('Enter a valid phone number.');
    if (!form.acceptTerms) found.acceptTerms = t('Please accept the terms and the privacy policy.');
    return found;
  };

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    const found = validate();
    setErrors(found);
    if (Object.keys(found).length) {
      // Move the keyboard focus to the first field with an error, so the user sees what to fix.
      document.getElementById(`f-${Object.keys(found)[0]}`)?.focus();
      return;
    }
    setError('');
    setSubmitting(true);
    try {
      await register({
        username: form.username.trim(),
        email: form.email.trim(),
        password: form.password,
        dateOfBirth: form.dateOfBirth,
        phone: form.phone.trim(),
        acceptTerms: form.acceptTerms,
        ...spam(),
      });
      navigate(safeNext(params.get('next'), '/shop'), { replace: true });
    } catch (err) {
      setError((err as Error).message);
      setSubmitting(false);
    }
  };

  // The latest date of birth that is old enough (today minus the minimum age). The date picker won't go past it.
  const latestBirthday = new Date();
  latestBirthday.setFullYear(latestBirthday.getFullYear() - minimumAge);

  return (
    <div className={`${card} mx-auto max-w-md p-6`}>
      <h1 className="font-serif text-3xl font-bold text-navy">{t('Create an account')}</h1>
      <p className="mt-1 text-sm text-slate-700">{t('You must be at least {age}. Fields marked * are required.', { age: minimumAge })}</p>
      <form onSubmit={submit} noValidate className="mt-6 space-y-4">
        {honeypotField}
        <Field label={t('Username')} name="username" value={form.username} onChange={set('username')} autoComplete="username"
          required maxLength={50} error={errors.username} />
        <Field label={t('Email')} name="email" type="email" value={form.email} onChange={set('email')} autoComplete="email"
          required maxLength={256} error={errors.email} />
        <Field label={t('Date of birth')} name="dateOfBirth" type="date" value={form.dateOfBirth} onChange={set('dateOfBirth')}
          autoComplete="bday" required max={latestBirthday.toISOString().slice(0, 10)} min="1900-01-01" error={errors.dateOfBirth}
          hint={t('We check your age now, and the driver checks your ID on delivery.')} />
        <Field label={t('Phone')} name="phone" type="tel" value={form.phone} onChange={set('phone')} autoComplete="tel"
          maxLength={30} error={errors.phone} hint={t('So the driver can call when they arrive.')} />
        <Field label={t('Password')} name="password" type="password" value={form.password} onChange={set('password')}
          autoComplete="new-password" required maxLength={100} error={errors.password} hint={t('At least 8 characters.')} />
        <Field label={t('Repeat password')} name="confirm" type="password" value={form.confirm} onChange={set('confirm')}
          autoComplete="new-password" required maxLength={100} error={errors.confirm} />
        <div>
          <label className="flex items-start gap-2 text-sm text-slate-800">
            <input id="f-acceptTerms" type="checkbox" className="mt-0.5 h-4 w-4 accent-navy" checked={form.acceptTerms}
              onChange={set('acceptTerms')} aria-invalid={errors.acceptTerms ? true : undefined}
              aria-describedby={errors.acceptTerms ? 'f-acceptTerms-error' : undefined} />
            <span>
              {t('I accept the')} <Link to="/terms" className={textLink}>{t('terms of sale')}</Link> {t('and the')}{' '}
              <Link to="/privacy" className={textLink}>{t('privacy policy')}</Link>. <span className="text-wine">*</span>
            </span>
          </label>
          {errors.acceptTerms && (
            <p id="f-acceptTerms-error" className="mt-1 text-sm text-red-700">
              {errors.acceptTerms}
            </p>
          )}
        </div>
        <ErrorBox message={error} />
        <button type="submit" disabled={submitting} className={`${primaryButton} w-full`}>
          {submitting ? t('Creating account…') : t('Create account')}
        </button>
      </form>
      <p className="mt-4 text-sm text-slate-700">
        {t('Already have an account?')}{' '}
        <Link to="/login" className={textLink}>
          {t('Log in')}
        </Link>
      </p>
    </div>
  );
};

export default Register;
