// A form for adding a new delivery address or changing an existing one.
// Used on the checkout page and the profile page.
import React, { useState } from 'react';
import { Address, AddressInput, api } from '../api';
import { t } from '../i18n';
import { ErrorBox, Field, primaryButton, secondaryButton } from './ui';

// "Props" are the inputs a component gets from the component that uses it, like a function's parameters.
interface Props {
  /** The address to change; leave it out to add a new one. */
  initial?: Address;
  /** Called after saving: with the new address, or null when an existing one was changed. */
  onSaved: (address: Address | null) => void;
  /** If given, a "Cancel" button is shown that calls it. */
  onCancel?: () => void;
  /** Checkout uses a secondary button so "Place order" stays the page's one main action. */
  primary?: boolean;
  /** Use non-form markup when rendered inside another form. */
  embedded?: boolean;
}

const AddressForm: React.FC<Props> = ({ initial, onSaved, onCancel, primary = true, embedded = false }) => {
  // What is typed into the form. Starts with the existing address, or empty fields ("??" = use '' if missing).
  const [form, setForm] = useState<AddressInput>({
    street: initial?.street ?? '',
    postalCode: initial?.postalCode ?? '',
    city: initial?.city ?? '',
    instructions: initial?.instructions ?? '',
  });
  // One error message per field (shown under that field), e.g. { postalCode: 'Five digits...' }.
  const [errors, setErrors] = useState<Partial<Record<keyof AddressInput, string>>>({});
  // An error from the server, shown under the whole form.
  const [error, setError] = useState('');
  // True while waiting for the server, so the button can say "Saving…" and can't be clicked twice.
  const [saving, setSaving] = useState(false);

  // set('city') returns a function that updates the "city" field when the user types.
  // "{ ...f, [key]: value }" copies the old form and replaces just that one field.
  const set = (key: keyof AddressInput) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [key]: e.target.value }));

  // Runs when the form is sent (Save button or Enter).
  const save = async () => {
    // Check the fields here first, so the user gets quick feedback without asking the server.
    const found: typeof errors = {};
    if (form.street.trim().length < 3) found.street = t('Enter the street and number.');
    if (!/^\s*\d{3}\s?\d{2}\s*$/.test(form.postalCode)) found.postalCode = t('Five digits, like 114 35.');
    if (form.city.trim().length < 2) found.city = t('Enter the city.');
    setErrors(found);
    // Any errors found? Then stop here.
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
      // The server refused (for example: we don't deliver to that postal code). Show its message.
      setError((err as Error).message);
    } finally {
      setSaving(false);
    }
  };

  const submit = (e: React.FormEvent) => {
    e.preventDefault();
    void save();
  };

  // What to draw. noValidate turns off the browser's own pop-up checks, because we show our own messages.
  const fields = (
    <>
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
        <button
          type={embedded ? 'button' : 'submit'}
          onClick={embedded ? () => { void save(); } : undefined}
          disabled={saving}
          className={primary ? primaryButton : secondaryButton}
        >
          {saving ? t('Saving…') : t('Save address')}
        </button>
        {/* "a && b" draws b only when a is set: the Cancel button only appears when onCancel was given. */}
        {onCancel && (
          <button type="button" onClick={onCancel} className="px-3 text-sm text-slate-700 underline">
            {t('Cancel')}
          </button>
        )}
      </div>
    </>
  );

  if (embedded) {
    return (
      <div
        className="space-y-3"
        onKeyDown={(e) => {
          if (e.key === 'Enter' && e.target instanceof HTMLInputElement) {
            e.preventDefault();
            void save();
          }
        }}
      >
        {fields}
      </div>
    );
  }

  return (
    <form onSubmit={submit} noValidate className="space-y-3">
      {fields}
    </form>
  );
};

export default AddressForm;
