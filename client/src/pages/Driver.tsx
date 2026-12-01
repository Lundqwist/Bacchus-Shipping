import React, { useCallback, useEffect, useState } from 'react';
import { api, formatDateTime, formatPrice, formatSlot, Order } from '../api';
import { card, dangerButton, ErrorBox, inputClass, Loading, PageHeading, primaryButton, StatusBadge } from '../components/ui';
import { useMinimumAge, usePageMeta } from '../site';

const DeliveryCard: React.FC<{ order: Order; onChanged: () => void }> = ({ order, onChanged }) => {
  const minimumAge = useMinimumAge();
  const delivery = order.delivery!;
  const [idChecked, setIdChecked] = useState(false);
  const [refusing, setRefusing] = useState(false);
  const [reason, setReason] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const run = async (action: () => Promise<void>) => {
    setBusy(true);
    setError('');
    try {
      await action();
      onChanged();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  const refuse = (e: React.FormEvent) => {
    e.preventDefault();
    if (reason.trim().length < 3) {
      setError('Say why the delivery was refused.');
      return;
    }
    run(() => api.refuse(delivery.id, reason.trim()));
  };

  return (
    <li className={`${card} p-5`}>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="font-serif text-lg font-bold text-navy">
          #{order.id} · {formatSlot(order.requestedDeliveryTime)}
        </h3>
        <StatusBadge status={order.status} />
      </div>
      <p className="mt-1">
        <strong>{order.address.street}</strong>, {order.address.postalCode} {order.address.city}
      </p>
      {order.address.instructions && <p className="text-sm text-slate-700">“{order.address.instructions}”</p>}
      <p className="text-sm text-slate-700">
        {order.customer?.username}
        {order.customer?.phone && (
          <>
            {' · '}
            <a className="underline" href={`tel:${order.customer.phone.replace(/\s/g, '')}`}>
              {order.customer.phone}
            </a>
          </>
        )}{' '}
        · to collect on delivery: <strong>{formatPrice(order.total)}</strong>
      </p>
      <ul className="mt-2 text-sm">
        {order.items.map((i) => (
          <li key={i.productId}>
            {i.quantity} × {i.name}
          </li>
        ))}
      </ul>

      <div className="mt-4 space-y-3">
        {delivery.status === 'Assigned' && (
          <button disabled={busy} className={primaryButton} onClick={() => run(() => api.pickUp(delivery.id))}>
            Picked up from the shop
          </button>
        )}
        {delivery.status === 'PickedUp' && !refusing && (
          <>
            <label className="flex items-start gap-2 rounded-md border border-gold bg-cream p-3">
              <input type="checkbox" className="mt-1 h-5 w-5 accent-navy" checked={idChecked} onChange={(e) => setIdChecked(e.target.checked)} />
              <span>
                I checked valid photo ID: the customer is <strong>{minimumAge} or older</strong>, and nobody receiving the order
                appears intoxicated.
              </span>
            </label>
            <div className="flex flex-wrap gap-3">
              <button disabled={busy || !idChecked} className={primaryButton} onClick={() => run(() => api.deliver(delivery.id, idChecked))}>
                Mark delivered
              </button>
              <button disabled={busy} className={dangerButton} onClick={() => setRefusing(true)}>
                Refuse delivery
              </button>
            </div>
          </>
        )}
        {refusing && (
          <form onSubmit={refuse} className="space-y-2">
            <label htmlFor={`reason-${delivery.id}`} className="block text-sm font-medium">
              Why was the delivery refused?
            </label>
            <input id={`reason-${delivery.id}`} className={inputClass} value={reason} onChange={(e) => setReason(e.target.value)} maxLength={500}
              placeholder="No ID / under age / intoxicated / nobody home" />
            <div className="flex gap-3">
              <button type="submit" disabled={busy} className={dangerButton}>
                Refuse and return to shop
              </button>
              <button type="button" className="text-sm underline" onClick={() => setRefusing(false)}>
                Back
              </button>
            </div>
          </form>
        )}
        <ErrorBox message={error} />
      </div>
    </li>
  );
};

const Driver: React.FC = () => {
  usePageMeta({ title: 'My deliveries', description: 'Deliveries assigned to you.', noindex: true });
  const [data, setData] = useState<{ open: Order[]; done: Order[] } | null>(null);
  const [error, setError] = useState('');

  const load = useCallback(() => {
    api.myDeliveries().then(setData).catch((e: Error) => setError(e.message));
  }, []);
  useEffect(() => {
    load();
    const timer = window.setInterval(load, 30000);
    return () => window.clearInterval(timer);
  }, [load]);

  if (!data) return error ? <ErrorBox message={error} /> : <Loading what="Loading deliveries" />;

  return (
    <div className="mx-auto max-w-3xl">
      <PageHeading title="My deliveries">Always check ID before handing over the order.</PageHeading>
      {data.open.length === 0 ? (
        <p className={`${card} p-6 text-slate-700`}>No deliveries waiting for you right now.</p>
      ) : (
        <ul className="space-y-4">
          {data.open.map((o) => (
            <DeliveryCard key={o.id} order={o} onChanged={load} />
          ))}
        </ul>
      )}
      {data.done.length > 0 && (
        <section className="mt-10" aria-labelledby="done">
          <h2 id="done" className="mb-3 font-serif text-xl font-bold text-navy">
            Finished
          </h2>
          <ul className={`${card} divide-y divide-cream-dark text-sm`}>
            {data.done.map((o) => (
              <li key={o.id} className="flex flex-wrap justify-between gap-2 p-3">
                <span>
                  #{o.id} · {o.address.street}
                </span>
                <span className="text-slate-700">
                  {o.delivery?.status === 'Refused' ? `Refused: ${o.delivery.notes}` : `Delivered ${o.delivery?.deliveredAt ? formatDateTime(o.delivery.deliveredAt) : ''}`}
                </span>
              </li>
            ))}
          </ul>
        </section>
      )}
    </div>
  );
};

export default Driver;
