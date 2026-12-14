import React, { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Address, api, formatPrice, formatSlot, Quote, User } from '../api';
import { useCart } from '../CartContext';
import { useAuth } from '../auth';
import AddressForm from '../components/AddressForm';
import { card, ErrorBox, Loading, PageHeading, primaryButton, textLink, useSpamFields } from '../components/ui';
import { pick, t } from '../i18n';
import { useMinimumAge, usePageMeta } from '../site';

// The checkout page (/checkout), in three steps: 1. address, 2. delivery time, 3. confirm age.
// A summary box shows the price from the server's "quote", which is fetched again when the address changes.
const Checkout: React.FC = () => {
  const { refreshCart } = useCart();
  const { setUser, showInactiveAccountNotice } = useAuth();
  usePageMeta({ title: t('Checkout'), description: t('Choose your delivery address and time.'), noindex: true });
  const minimumAge = useMinimumAge();
  const navigate = useNavigate();
  const { spam, honeypotField } = useSpamFields();
  const [addresses, setAddresses] = useState<Address[] | null>(null); // the customer's saved addresses
  const [addressId, setAddressId] = useState<number | undefined>();   // the chosen one
  const [adding, setAdding] = useState(false);                        // is the "new address" form open?
  const [quote, setQuote] = useState<Quote | null>(null);             // prices, time slots and problems
  const [slot, setSlot] = useState('');                               // the chosen delivery time
  const [confirmAge, setConfirmAge] = useState(false);                // the age checkbox
  const [errors, setErrors] = useState<{ address?: string; slot?: string; age?: string }>({});
  const [error, setError] = useState('');
  const [placing, setPlacing] = useState(false);                      // waiting for "place order"

  // Load the addresses once. Pick the first one, or open the "new address" form if there are none.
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

  // Ask the server what the order costs with the chosen address.
  // [addressId] in useCallback makes a new loadQuote whenever the address changes,
  // and the useEffect below then runs it again.
  const loadQuote = useCallback(() => {
    api
      .getQuote(addressId)
      .then((q) => {
        setQuote(q);
        // Keep the chosen time only if it is still on offer.
        setSlot((current) => (q.timeSlots.includes(current) ? current : ''));
      })
      .catch((e: Error) => setError(e.message));
  }, [addressId]);

  useEffect(loadQuote, [loadQuote]);

  // Refresh account status first so an inactive user cannot submit an order with stale session data.
  const place = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setPlacing(true);

    let currentUser: User;
    try {
      currentUser = await api.me();
    } catch (err) {
      setError((err as Error).message);
      setPlacing(false);
      return;
    }

    setUser(currentUser);
    if (!currentUser.isActive) {
      showInactiveAccountNotice();
      setPlacing(false);
      return;
    }

    const found: typeof errors = {};
    if (!addressId) found.address = t('Choose or add a delivery address.');
    if (!slot) found.slot = t('Choose a delivery time.');
    if (!confirmAge) found.age = t('Confirm that you are {age} or older and will show ID.', { age: minimumAge });
    setErrors(found);
    if (Object.keys(found).length) {
      setPlacing(false);
      return;
    }

    try {
      // "addressId!" tells TypeScript it isn't undefined here (we checked above).
      const order = await api.placeOrder(addressId!, slot, confirmAge, spam());
      await refreshCart();
      // replace: the Back button won't return to the checkout of an order that is already placed.
      navigate(`/orders/${order.id}/confirmation`, { replace: true });
    } catch (err) {
      setError((err as Error).message);
      setPlacing(false);
      // Something changed (stock, time slots): fetch fresh prices and problems.
      loadQuote();
    }
  };

  if (!addresses || !quote) return error ? <ErrorBox message={error} /> : <Loading what={t('Loading checkout')} />;

  // Problems from the server (empty cart, stock, minimum order) block the "Place order" button.
  const blocking = quote.problems.length > 0;

  return (
    <div>
      <PageHeading title={t('Checkout')} />
      <form onSubmit={place} noValidate className="grid gap-8 lg:grid-cols-[1fr_22rem]">
        {honeypotField}
        <div className="space-y-8">
          {/* Step 1. A <fieldset> groups related inputs; its <legend> is the group's title. */}
          <div className={`${card} p-6`}>
            <fieldset className="m-0 min-w-0 border-0 p-0">
              <legend className="font-serif lining-nums text-xl font-bold text-navy">{t('1. Delivery address')}</legend>
              {/* One radio button per saved address; only one can be chosen. */}
              {addresses.length > 0 && (
                <div className="mt-2 space-y-2">
                  {addresses.map((a) => (
                    <label key={a.id} className={`flex cursor-pointer gap-3 rounded-md border p-3 ${addressId === a.id ? 'border-navy bg-cream' : 'border-slate-300'}`}>
                      <input type="radio" name="address" className="mt-1 accent-navy" checked={addressId === a.id} onChange={() => setAddressId(a.id)} />
                      <span>
                        <span className="font-medium">{a.street}</span>, {a.postalCode} {a.city}
                        <span className="block text-sm text-slate-700">
                          {t('{zone}: delivery {fee}, minimum order {minimum}', {
                            zone: a.deliveryZone ? pick(a.deliveryZone.name, a.deliveryZone.nameSv) : '',
                            fee: formatPrice(a.deliveryZone?.deliveryFee ?? 0),
                            minimum: formatPrice(a.deliveryZone?.minOrderAmount ?? 0),
                          })}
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
                    embedded
                    onSaved={(saved) => {
                      // Add the new address to the list and choose it.
                      if (saved) {
                        setAddresses((list) => [...(list ?? []), saved]);
                        setAddressId(saved.id);
                      }
                      setAdding(false);
                    }}
                    // No Cancel button when there are no addresses yet: one is needed.
                    onCancel={addresses.length ? () => setAdding(false) : undefined}
                  />
                </div>
              ) : (
                <button type="button" onClick={() => setAdding(true)} className={`${textLink} mt-3 text-sm`}>
                  {t('Add another address')}
                </button>
              )}
            </fieldset>
          </div>

          {/* Step 2: the delivery windows the server offers. */}
          <div className={`${card} p-6`}>
            <fieldset className="m-0 min-w-0 border-0 p-0">
              <legend className="font-serif lining-nums text-xl font-bold text-navy">{t('2. Delivery time')}</legend>
              <p className="text-sm text-slate-700">{t('Two-hour windows, ordered at least 90 minutes ahead.')}</p>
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
          </div>

          {/* Step 3: payment information and the age checkbox. */}
          <div className={`${card} p-6`}>
            <fieldset className="m-0 min-w-0 border-0 p-0">
              <legend className="font-serif lining-nums text-xl font-bold text-navy">
                <span className="relative -top-0.5">{t('3.')}</span> {t('Payment and age')}
              </legend>
              <p className="text-slate-800">
                {t('Pay by card or Swish to the driver on delivery. Card payment online is coming soon.')}
              </p>
              <label className="mt-4 flex items-start gap-2">
                <input type="checkbox" className="mt-1 h-4 w-4 accent-navy" checked={confirmAge} onChange={(e) => setConfirmAge(e.target.checked)}
                  aria-invalid={errors.age ? true : undefined} aria-describedby={errors.age ? 'age-error' : undefined} />
                <span>
                  {t('I am {age} or older and will show valid ID to the driver. I understand the driver must refuse the delivery otherwise, or if anyone receiving it appears intoxicated.', { age: minimumAge })}
                </span>
              </label>
              {errors.age && (
                <p id="age-error" className="mt-2 text-sm text-red-700">
                  {errors.age}
                </p>
              )}
            </fieldset>
          </div>
        </div>

        {/* The summary. "lg:sticky" keeps it in view while scrolling on large screens. */}
        <aside className={`${card} h-fit space-y-3 p-6 lg:sticky lg:top-4`} aria-label={t('Order summary')}>
          <h2 className="font-serif text-xl font-bold text-navy">{t('Summary')}</h2>
          <dl className="space-y-1">
            <div className="flex justify-between">
              <dt>{t('Subtotal')}</dt>
              <dd>{formatPrice(quote.subtotal)}</dd>
            </div>
            {quote.campaign && (
              <div className="flex justify-between text-green-800">
                <dt>
                  {pick(quote.campaign.name, quote.campaign.nameSv)} (−{quote.campaign.discount}%)
                </dt>
                <dd>−{formatPrice(quote.discount)}</dd>
              </div>
            )}
            <div className="flex justify-between">
              <dt>
                {t('Delivery')}
                {quote.zone ? ` (${pick(quote.zone.name, quote.zone.nameSv)})` : ''}
              </dt>
              <dd>{quote.zone ? formatPrice(quote.deliveryFee) : t('Choose address')}</dd>
            </div>
            <div className="flex justify-between border-t border-cream-dark pt-2 text-lg font-bold">
              <dt>{t('Total')}</dt>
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
            {placing ? t('Placing order…') : t('Place order · {total}', { total: formatPrice(quote.total) })}
          </button>
          <p className="text-center text-sm">
            <Link to="/cart" className={textLink}>
              {t('Back to cart')}
            </Link>
          </p>
        </aside>
      </form>
    </div>
  );
};

export default Checkout;
