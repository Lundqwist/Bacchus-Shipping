import React, { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Address, api, formatPrice, formatSlot, Quote } from '../api';
import AddressForm from '../components/AddressForm';
import { card, ErrorBox, Loading, PageHeading, primaryButton, textLink, useSpamFields } from '../components/ui';
import { useMinimumAge, usePageMeta } from '../site';

const Checkout: React.FC = () => {
  usePageMeta({ title: 'Checkout', description: 'Choose your delivery address and time.', noindex: true });
  const minimumAge = useMinimumAge();
  const navigate = useNavigate();
  const { spam, honeypotField } = useSpamFields();
  const [addresses, setAddresses] = useState<Address[] | null>(null);
  const [addressId, setAddressId] = useState<number | undefined>();
  const [adding, setAdding] = useState(false);
  const [quote, setQuote] = useState<Quote | null>(null);
  const [slot, setSlot] = useState('');
  const [confirmAge, setConfirmAge] = useState(false);
  const [errors, setErrors] = useState<{ address?: string; slot?: string; age?: string }>({});
  const [error, setError] = useState('');
  const [placing, setPlacing] = useState(false);

  useEffect(() => {
    api
      .getAddresses()
      .then((list) => {
        setAddresses(list);
        if (list.length > 0) setAddressId(list[0].id);
        else setAdding(true);
      })
      .catch((e: Error) => setError(e.message));
  }, []);

  const loadQuote = useCallback(() => {
    api
      .getQuote(addressId)
      .then((q) => {
        setQuote(q);
        setSlot((current) => (q.timeSlots.includes(current) ? current : ''));
      })
      .catch((e: Error) => setError(e.message));
  }, [addressId]);

  useEffect(loadQuote, [loadQuote]);

  const place = async (e: React.FormEvent) => {
    e.preventDefault();
    const found: typeof errors = {};
    if (!addressId) found.address = 'Choose or add a delivery address.';
    if (!slot) found.slot = 'Choose a delivery time.';
    if (!confirmAge) found.age = `Confirm that you are ${minimumAge} or older and will show ID.`;
    setErrors(found);
    if (Object.keys(found).length) return;

    setError('');
    setPlacing(true);
    try {
      const order = await api.placeOrder(addressId!, slot, confirmAge, spam());
      navigate(`/orders/${order.id}/confirmation`, { replace: true });
    } catch (err) {
      setError((err as Error).message);
      setPlacing(false);
      loadQuote();
    }
  };

  if (!addresses || !quote) return error ? <ErrorBox message={error} /> : <Loading what="Loading checkout" />;

  const blocking = quote.problems.length > 0;

  return (
    <div>
      <PageHeading title="Checkout" />
      <form onSubmit={place} noValidate className="grid gap-8 lg:grid-cols-[1fr_22rem]">
        {honeypotField}
        <div className="space-y-8">
          <fieldset className={`${card} p-6`}>
            <legend className="px-1 font-serif text-xl font-bold text-navy">1. Delivery address</legend>
            {addresses.length > 0 && (
              <div className="mt-2 space-y-2">
                {addresses.map((a) => (
                  <label key={a.id} className={`flex cursor-pointer gap-3 rounded-md border p-3 ${addressId === a.id ? 'border-navy bg-cream' : 'border-slate-300'}`}>
                    <input type="radio" name="address" className="mt-1 accent-navy" checked={addressId === a.id} onChange={() => setAddressId(a.id)} />
                    <span>
                      <span className="font-medium">{a.street}</span>, {a.postalCode} {a.city}
                      <span className="block text-sm text-slate-700">
                        {a.deliveryZone?.name}: delivery {formatPrice(a.deliveryZone?.deliveryFee ?? 0)}, minimum order{' '}
                        {formatPrice(a.deliveryZone?.minOrderAmount ?? 0)}
                      </span>
                    </span>
                  </label>
                ))}
              </div>
            )}
            {errors.address && <p className="mt-2 text-sm text-red-700">{errors.address}</p>}
            {adding ? (
              <div className="mt-4">
                <AddressForm
                  primary={false}
                  onSaved={(saved) => {
                    if (saved) {
                      setAddresses((list) => [...(list ?? []), saved]);
                      setAddressId(saved.id);
                    }
                    setAdding(false);
                  }}
                  onCancel={addresses.length ? () => setAdding(false) : undefined}
                />
              </div>
            ) : (
              <button type="button" onClick={() => setAdding(true)} className={`${textLink} mt-3 text-sm`}>
                Add another address
              </button>
            )}
          </fieldset>

          <fieldset className={`${card} p-6`}>
            <legend className="px-1 font-serif text-xl font-bold text-navy">2. Delivery time</legend>
            <p className="text-sm text-slate-700">Two-hour windows, ordered at least 90 minutes ahead.</p>
            <div className="mt-3 grid gap-2 sm:grid-cols-2">
              {quote.timeSlots.map((s) => (
                <label key={s} className={`flex cursor-pointer items-center gap-2 rounded-md border px-3 py-2 text-sm ${slot === s ? 'border-navy bg-cream font-semibold' : 'border-slate-300'}`}>
                  <input type="radio" name="slot" className="accent-navy" checked={slot === s} onChange={() => setSlot(s)} />
                  {formatSlot(s)}
                </label>
              ))}
            </div>
            {errors.slot && <p className="mt-2 text-sm text-red-700">{errors.slot}</p>}
          </fieldset>

          <fieldset className={`${card} p-6`}>
            <legend className="px-1 font-serif text-xl font-bold text-navy">3. Payment and age</legend>
            <p className="text-slate-800">
              Pay by card or Swish to the driver on delivery. Card payment online is coming soon.
            </p>
            <label className="mt-4 flex items-start gap-2">
              <input type="checkbox" className="mt-1 h-4 w-4 accent-navy" checked={confirmAge} onChange={(e) => setConfirmAge(e.target.checked)}
                aria-invalid={errors.age ? true : undefined} aria-describedby={errors.age ? 'age-error' : undefined} />
              <span>
                I am {minimumAge} or older and will show valid ID to the driver. I understand the driver must refuse the delivery
                otherwise, or if anyone receiving it appears intoxicated.
              </span>
            </label>
            {errors.age && (
              <p id="age-error" className="mt-2 text-sm text-red-700">
                {errors.age}
              </p>
            )}
          </fieldset>
        </div>

        <aside className={`${card} h-fit space-y-3 p-6 lg:sticky lg:top-4`} aria-label="Order summary">
          <h2 className="font-serif text-xl font-bold text-navy">Summary</h2>
          <dl className="space-y-1">
            <div className="flex justify-between">
              <dt>Subtotal</dt>
              <dd>{formatPrice(quote.subtotal)}</dd>
            </div>
            {quote.campaign && (
              <div className="flex justify-between text-green-800">
                <dt>
                  {quote.campaign.name} (−{quote.campaign.discount}%)
                </dt>
                <dd>−{formatPrice(quote.discount)}</dd>
              </div>
            )}
            <div className="flex justify-between">
              <dt>Delivery{quote.zone ? ` (${quote.zone.name})` : ''}</dt>
              <dd>{quote.zone ? formatPrice(quote.deliveryFee) : 'Choose address'}</dd>
            </div>
            <div className="flex justify-between border-t border-cream-dark pt-2 text-lg font-bold">
              <dt>Total</dt>
              <dd>{formatPrice(quote.total)}</dd>
            </div>
          </dl>
          {blocking && (
            <ul className="space-y-1 text-sm font-medium text-wine" role="alert">
              {quote.problems.map((p) => (
                <li key={p}>{p}</li>
              ))}
            </ul>
          )}
          <ErrorBox message={error} />
          <button type="submit" disabled={placing || blocking} className={`${primaryButton} w-full`}>
            {placing ? 'Placing order…' : `Place order · ${formatPrice(quote.total)}`}
          </button>
          <p className="text-center text-sm">
            <Link to="/cart" className={textLink}>
              Back to cart
            </Link>
          </p>
        </aside>
      </form>
    </div>
  );
};

export default Checkout;
