import React, { useRef } from 'react';
import { Link } from 'react-router-dom';
import { OrderStatus, Role, SpamFields, statusText } from '../api';
import { t } from '../i18n';

// ---------------------------------------------------------------- buttons
// Each page has one primary (filled) action; everything else uses the secondary or link style.

export const primaryButton =
  'inline-flex items-center justify-center gap-2 rounded-md bg-navy px-5 py-2.5 font-semibold text-cream shadow-sm hover:bg-navy-light focus:outline-none focus-visible:ring-4 focus-visible:ring-gold disabled:cursor-not-allowed disabled:opacity-60';
/** The primary action on a dark (navy) background. */
export const goldButton =
  'inline-flex items-center justify-center gap-2 rounded-md bg-gold px-5 py-2.5 font-semibold text-navy shadow-sm hover:bg-gold-light focus:outline-none focus-visible:ring-4 focus-visible:ring-cream';
export const secondaryButton =
  'inline-flex items-center justify-center gap-2 rounded-md border border-navy/30 bg-white px-4 py-2 text-sm font-medium text-navy hover:bg-cream-dark focus:outline-none focus-visible:ring-4 focus-visible:ring-gold disabled:cursor-not-allowed disabled:opacity-60';
export const dangerButton =
  'inline-flex items-center justify-center gap-2 rounded-md border border-wine/40 bg-white px-4 py-2 text-sm font-medium text-wine hover:bg-red-50 focus:outline-none focus-visible:ring-4 focus-visible:ring-gold disabled:opacity-60';
export const textLink = 'font-medium text-navy underline decoration-gold decoration-2 underline-offset-2 hover:text-wine';
export const inputClass =
  'mt-1 block w-full rounded-md border border-slate-400 bg-white px-3 py-2 text-slate-900 shadow-sm focus:border-navy focus:outline-none focus:ring-2 focus:ring-gold aria-[invalid=true]:border-red-700';
export const card = 'rounded-lg border border-cream-dark bg-white shadow-sm';

// ---------------------------------------------------------------- forms

/** Honeypot + time stamp. Pass `spam()` along with the form data to the API. */
export function useSpamFields() {
  const startedAt = useRef(Date.now());
  const honeypot = useRef<HTMLInputElement>(null);
  const spam = (): SpamFields => ({ website: honeypot.current?.value ?? '', formStartedAt: startedAt.current });
  // Hidden from people and screen readers; bots that fill every field fill this one too.
  const field = (
    <div aria-hidden="true" style={{ position: 'absolute', left: '-10000px', width: 1, height: 1, overflow: 'hidden' }}>
      <label>
        Website
        <input ref={honeypot} type="text" name="website" tabIndex={-1} autoComplete="off" defaultValue="" />
      </label>
    </div>
  );
  return { spam, honeypotField: field };
}

interface FieldProps extends React.InputHTMLAttributes<HTMLInputElement> {
  label: string;
  error?: string;
  hint?: string;
}

/** Labelled input with its error message linked for screen readers. */
export const Field: React.FC<FieldProps> = ({ label, error, hint, id, ...input }) => {
  const fieldId = id ?? `f-${input.name}`;
  const described = [error ? `${fieldId}-error` : '', hint ? `${fieldId}-hint` : ''].filter(Boolean).join(' ');
  return (
    <div>
      <label htmlFor={fieldId} className="block text-sm font-medium text-slate-800">
        {label}
        {input.required && <span className="text-wine"> *</span>}
      </label>
      <input
        id={fieldId}
        className={inputClass}
        aria-invalid={error ? true : undefined}
        aria-describedby={described || undefined}
        {...input}
      />
      {hint && !error && (
        <p id={`${fieldId}-hint`} className="mt-1 text-xs text-slate-600">
          {hint}
        </p>
      )}
      {error && (
        <p id={`${fieldId}-error`} className="mt-1 text-sm text-red-700">
          {error}
        </p>
      )}
    </div>
  );
};

export const ErrorBox: React.FC<{ message: string }> = ({ message }) =>
  message ? (
    <p role="alert" className="rounded-md border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800">
      {message}
    </p>
  ) : null;

export const SuccessBox: React.FC<{ message: string }> = ({ message }) =>
  message ? (
    <p role="status" className="rounded-md border border-green-200 bg-green-50 px-4 py-3 text-sm text-green-900">
      {message}
    </p>
  ) : null;

// ---------------------------------------------------------------- badges

const roleStyles: Record<Role, string> = {
  Admin: 'bg-amber-100 text-amber-900',
  Distributor: 'bg-sky-100 text-sky-900',
  Driver: 'bg-emerald-100 text-emerald-900',
  Customer: 'bg-slate-100 text-slate-800',
};

export const RoleBadge: React.FC<{ role: Role }> = ({ role }) => (
  <span className={`inline-block rounded-full px-2 py-0.5 text-xs font-medium ${roleStyles[role]}`}>{t(role)}</span>
);

const statusStyles: Record<OrderStatus, string> = {
  Placed: 'bg-sky-100 text-sky-900',
  Preparing: 'bg-amber-100 text-amber-900',
  OutForDelivery: 'bg-indigo-100 text-indigo-900',
  Delivered: 'bg-green-100 text-green-900',
  Cancelled: 'bg-slate-200 text-slate-800',
};

export const StatusBadge: React.FC<{ status: OrderStatus }> = ({ status }) => (
  <span className={`inline-block rounded-full px-2.5 py-0.5 text-xs font-semibold ${statusStyles[status]}`}>
    {statusText(status)}
  </span>
);

const steps: OrderStatus[] = ['Placed', 'Preparing', 'OutForDelivery', 'Delivered'];

/** Placed → Preparing → Out for delivery → Delivered. */
export const OrderProgress: React.FC<{ status: OrderStatus }> = ({ status }) => {
  if (status === 'Cancelled') return <StatusBadge status={status} />;
  const current = steps.indexOf(status);
  return (
    <ol className="flex flex-wrap items-center gap-2 text-xs sm:text-sm" aria-label={t('Order progress')}>
      {steps.map((step, i) => (
        <li key={step} className="flex items-center gap-2" aria-current={i === current ? 'step' : undefined}>
          <span
            className={`flex h-6 w-6 items-center justify-center rounded-full text-xs font-bold ${
              i <= current ? 'bg-navy text-gold' : 'bg-slate-200 text-slate-700'
            }`}
          >
            {i < current ? '✓' : i + 1}
          </span>
          <span className={i <= current ? 'font-semibold text-navy' : 'text-slate-700'}>{statusText(step)}</span>
          {i < steps.length - 1 && <span aria-hidden="true" className="h-px w-4 bg-slate-400 sm:w-8" />}
        </li>
      ))}
    </ol>
  );
};

export const PageHeading: React.FC<{ title: string; children?: React.ReactNode }> = ({ title, children }) => (
  <div className="mb-6">
    <h1 className="font-serif text-3xl font-bold text-navy">{title}</h1>
    {children && <div className="mt-2 text-slate-700">{children}</div>}
  </div>
);

export const Loading: React.FC<{ what?: string }> = ({ what = t('Loading') }) => (
  <p className="text-slate-700" role="status">
    {what}…
  </p>
);

export const EmptyState: React.FC<{ text: string; linkText?: string; to?: string }> = ({ text, linkText, to }) => (
  <div className={`${card} p-8 text-center`}>
    <p className="text-slate-700">{text}</p>
    {to && linkText && (
      <Link to={to} className={`${primaryButton} mt-4`}>
        {linkText}
      </Link>
    )}
  </div>
);
