import React, { useState } from 'react';
import { Address, AddressInput, api } from '../api';
import { t } from '../i18n';
import { ErrorBox, Field, primaryButton, secondaryButton } from './ui';

interface Props {
  initial?: Address;
  onSaved: (address: Address | null) => void;
  onCancel?: () => void;
  /** Checkout uses a secondary button so "Place order" stays the page's one main action. */
  primary?: boolean;
}

const AddressForm: React.FC<Props> = ({ initial, onSaved, onCancel, primary = true }) => {
  const [form, setForm] = useState<AddressInput>({
    street: initial?.street ?? '',
    postalCode: initial?.postalCode ?? '',
    city: initial?.city ?? '',
    instructions: initial?.instructions ?? '',
  });
  const [errors, setErrors] = useState<Partial<Record<keyof AddressInput, string>>>({});
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  const set = (key: keyof AddressInput) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [key]: e.target.value }));

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    const found: typeof errors = {};
    if (form.street.trim().length < 3) found.street = t('Enter the street and number.');
    if (!/^\s*\d{3}\s?\d{2}\s*$/.test(form.postalCode)) found.postalCode = t('Five digits, like 114 35.');
    if (form.city.trim().length < 2) found.city = t('Enter the city.');
    setErrors(found);
    if (Object.keys(found).length) return;

    setError('');
    setSaving(true);
    try {
      if (initial) {
        await api.updateAddress(initial.id, form);
        onSaved(null);
      } else {
        onSaved(await api.addAddress(form));
      }
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <form onSubmit={submit} noValidate className="space-y-3">
      <Field label={t('Street and number')} name="street" value={form.street} onChange={set('street')} autoComplete="street-address"
        required maxLength={200} error={errors.street} />
      <div className="grid gap-3 sm:grid-cols-[10rem_1fr]">
        <Field label={t('Postal code')} name="postalCode" value={form.postalCode} onChange={set('postalCode')} autoComplete="postal-code"
          inputMode="numeric" required maxLength={6} error={errors.postalCode} />
        <Field label={t('City')} name="city" value={form.city} onChange={set('city')} autoComplete="address-level2"
          required maxLength={100} error={errors.city} />
      </div>
      <Field label={t('Instructions for the driver')} name="instructions" value={form.instructions ?? ''} onChange={set('instructions')}
        maxLength={500} hint={t('Door code, floor, where to park…')} />
      <ErrorBox message={error} />
      <div className="flex gap-2">
        <button type="submit" disabled={saving} className={primary ? primaryButton : secondaryButton}>
          {saving ? t('Saving…') : t('Save address')}
        </button>
        {onCancel && (
          <button type="button" onClick={onCancel} className="px-3 text-sm text-slate-700 underline">
            {t('Cancel')}
          </button>
        )}
      </div>
    </form>
  );
};

export default AddressForm;
