import React, { useCallback, useEffect, useState } from 'react';
import { Address, api, formatDate, formatPrice } from '../api';
import { useAuth } from '../auth';
import AddressForm from '../components/AddressForm';
import { card, ErrorBox, Field, PageHeading, primaryButton, RoleBadge, SuccessBox, textLink } from '../components/ui';
import { usePageMeta } from '../site';

const Profile: React.FC = () => {
  usePageMeta({ title: 'Profile and addresses', description: 'Your Bacchus Shipping account.', noindex: true });
  const { user, setUser } = useAuth();
  const [email, setEmail] = useState(user?.email ?? '');
  const [phone, setPhone] = useState(user?.phone ?? '');
  const [errors, setErrors] = useState<{ email?: string; phone?: string }>({});
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [addresses, setAddresses] = useState<Address[]>([]);
  const [editing, setEditing] = useState<Address | 'new' | null>(null);

  const loadAddresses = useCallback(() => {
    api.getAddresses().then(setAddresses).catch((e: Error) => setError(e.message));
  }, []);
  useEffect(loadAddresses, [loadAddresses]);

  if (!user) return null;

  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    const found: typeof errors = {};
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(email.trim())) found.email = 'Enter a valid email address.';
    if (phone && !/^\+?[0-9 ()-]{6,20}$/.test(phone.trim())) found.phone = 'Enter a valid phone number.';
    setErrors(found);
    if (Object.keys(found).length) return;
    setError('');
    setMessage('');
    try {
      setUser(await api.updateProfile(email.trim(), phone.trim()));
      setMessage('Saved.');
    } catch (err) {
      setError((err as Error).message);
    }
  };

  const remove = async (address: Address) => {
    if (!window.confirm(`Remove ${address.street}?`)) return;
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
        <PageHeading title="Your profile" />
        <p className="flex items-center gap-2">
          <strong>{user.username}</strong> <RoleBadge role={user.role} />
        </p>
        <p className="text-sm text-slate-700">
          Born {formatDate(user.dateOfBirth)} · member since {formatDate(user.createdAt)}
        </p>
        <form onSubmit={save} noValidate className="mt-6 space-y-4">
          <Field label="Email" name="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)}
            autoComplete="email" required maxLength={256} error={errors.email} />
          <Field label="Phone" name="phone" type="tel" value={phone} onChange={(e) => setPhone(e.target.value)}
            autoComplete="tel" maxLength={30} error={errors.phone} />
          <SuccessBox message={message} />
          <ErrorBox message={error} />
          <button type="submit" className={primaryButton}>
            Save profile
          </button>
        </form>
      </section>

      <section className={`${card} p-6`} aria-labelledby="addresses">
        <h2 id="addresses" className="font-serif text-2xl font-bold text-navy">
          Delivery addresses
        </h2>
        <ul className="mt-4 space-y-3">
          {addresses.map((a) => (
            <li key={a.id} className="rounded-md border border-slate-300 p-3">
              {editing !== 'new' && editing?.id === a.id ? (
                <AddressForm initial={a} primary={false} onSaved={() => { setEditing(null); loadAddresses(); }} onCancel={() => setEditing(null)} />
              ) : (
                <>
                  <p className="font-medium">
                    {a.street}, {a.postalCode} {a.city}
                  </p>
                  <p className="text-sm text-slate-700">
                    {a.deliveryZone?.name}: delivery {formatPrice(a.deliveryZone?.deliveryFee ?? 0)}
                  </p>
                  {a.instructions && <p className="text-sm text-slate-700">“{a.instructions}”</p>}
                  <div className="mt-2 flex gap-4 text-sm">
                    <button className={textLink} onClick={() => setEditing(a)}>
                      Edit
                    </button>
                    <button className="text-wine underline" onClick={() => remove(a)}>
                      Remove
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
            Add an address
          </button>
        )}
      </section>
    </div>
  );
};

export default Profile;
