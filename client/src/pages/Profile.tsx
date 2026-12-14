import React, { useCallback, useEffect, useState } from 'react';
import { Address, api, formatDate, formatPrice } from '../api';
import { useAuth } from '../auth';
import AddressForm from '../components/AddressForm';
import { card, ErrorBox, Field, PageHeading, primaryButton, RoleBadge, secondaryButton, SuccessBox, textLink } from '../components/ui';
import { pick, t } from '../i18n';
import { usePageMeta } from '../site';

// The profile page (/profile): change email and phone, and manage delivery addresses.
const Profile: React.FC = () => {
  usePageMeta({ title: t('Profile and addresses'), description: t('Your Bacchus Shipping account.'), noindex: true });
  const { user, setUser, showInactiveAccountNotice } = useAuth();
  // The form starts with the user's current values.
  const [email, setEmail] = useState(user?.email ?? '');
  const [phone, setPhone] = useState(user?.phone ?? '');
  const [errors, setErrors] = useState<{ email?: string; phone?: string }>({});
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [checkingStatus, setCheckingStatus] = useState(false);
  const [addresses, setAddresses] = useState<Address[]>([]);
  // Which address form is open: an existing address being changed, 'new' for a new one, or null for none.
  const [editing, setEditing] = useState<Address | 'new' | null>(null);

  const loadAddresses = useCallback(() => {
    api.getAddresses().then(setAddresses).catch((e: Error) => setError(e.message));
  }, []);
  useEffect(loadAddresses, [loadAddresses]);

  const refreshStatus = async () => {
    setError('');
    setCheckingStatus(true);
    try {
      const currentUser = await api.me();
      setUser(currentUser);
      if (!currentUser.isActive) showInactiveAccountNotice();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setCheckingStatus(false);
    }
  };

  // RequireAuth (in App.tsx) makes sure there is a user; this just keeps TypeScript happy.
  if (!user) return null;

  // Saves email and phone, then updates the shared user so the rest of the app sees the change.
  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    const found: typeof errors = {};
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(email.trim())) found.email = t('Enter a valid email address.');
    if (phone && !/^\+?[0-9 ()-]{6,20}$/.test(phone.trim())) found.phone = t('Enter a valid phone number.');
    setErrors(found);
    if (Object.keys(found).length) return;
    setError('');
    setMessage('');
    try {
      setUser(await api.updateProfile(email.trim(), phone.trim()));
      setMessage(t('Saved.'));
    } catch (err) {
      setError((err as Error).message);
    }
  };

  const remove = async (address: Address) => {
    if (!window.confirm(t('Remove {street}?', { street: address.street }))) return;
    setError('');
    try {
      await api.deleteAddress(address.id);
      loadAddresses();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  return (
    <div className="grid gap-8 lg:grid-cols-2">
      <section className={`${card} p-6`}>
        <PageHeading title={t('Your profile')} />
        <p className="flex items-center gap-2">
          <strong>{user.username}</strong> <RoleBadge role={user.role} />
        </p>
        <p className="text-sm text-slate-700">
          {t('Born {date}', { date: formatDate(user.dateOfBirth) })} · {t('member since {date}', { date: formatDate(user.createdAt) })}
        </p>
        <div className="mt-4 flex flex-wrap items-center gap-3">
          <p aria-live="polite">
            <strong>{t('Account status')}:</strong>{' '}
            <span className={`rounded-full px-3 py-1 text-xs font-semibold ${
              user.isActive ? 'bg-green-100 text-green-800' : 'bg-red-100 text-red-800'
            }`}>
              {t(user.isActive ? 'Active' : 'Inactive')}
            </span>
          </p>
          <button type="button" className={secondaryButton} disabled={checkingStatus} onClick={refreshStatus}>
            {t(checkingStatus ? 'Refreshing status...' : 'Refresh status')}
          </button>
        </div>
        <form onSubmit={save} noValidate className="mt-6 space-y-4">
          <Field label={t('Email')} name="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)}
            autoComplete="email" required maxLength={256} error={errors.email} />
          <Field label={t('Phone')} name="phone" type="tel" value={phone} onChange={(e) => setPhone(e.target.value)}
            autoComplete="tel" maxLength={30} error={errors.phone} />
          <SuccessBox message={message} />
          <ErrorBox message={error} />
          <button type="submit" className={primaryButton}>
            {t('Save profile')}
          </button>
        </form>
      </section>

      <section className={`${card} p-6`} aria-labelledby="addresses">
        <h2 id="addresses" className="font-serif text-2xl font-bold text-navy">
          {t('Delivery addresses')}
        </h2>
        <ul className="mt-4 space-y-3">
          {addresses.map((a) => (
            <li key={a.id} className="rounded-md border border-slate-300 p-3">
              {/* Show the edit form in place of the address that is being changed. */}
              {editing !== 'new' && editing?.id === a.id ? (
                <AddressForm initial={a} primary={false} onSaved={() => { setEditing(null); loadAddresses(); }} onCancel={() => setEditing(null)} />
              ) : (
                <>
                  <p className="font-medium">
                    {a.street}, {a.postalCode} {a.city}
                  </p>
                  <p className="text-sm text-slate-700">
                    {a.deliveryZone && pick(a.deliveryZone.name, a.deliveryZone.nameSv)}:{' '}
                    {t('delivery {fee}', { fee: formatPrice(a.deliveryZone?.deliveryFee ?? 0) })}
                  </p>
                  {a.instructions && <p className="text-sm text-slate-700">“{a.instructions}”</p>}
                  <div className="mt-2 flex gap-4 text-sm">
                    <button className={textLink} onClick={() => setEditing(a)}>
                      {t('Edit')}
                    </button>
                    <button className="text-wine underline" onClick={() => remove(a)}>
                      {t('Remove')}
                    </button>
                  </div>
                </>
              )}
            </li>
          ))}
        </ul>
        {editing === 'new' ? (
          <div className="mt-4">
            <AddressForm primary={false} onSaved={() => { setEditing(null); loadAddresses(); }} onCancel={() => setEditing(null)} />
          </div>
        ) : (
          <button className={`${textLink} mt-4`} onClick={() => setEditing('new')}>
            {t('Add an address')}
          </button>
        )}
      </section>
    </div>
  );
};

export default Profile;
