import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Analytics,
  api,
  Campaign,
  CampaignInput,
  DeliveryZone,
  formatDate,
  formatDateTime,
  formatPrice,
  Order,
  OrderStatus,
  Role,
  statusLabel,
  User,
  ZoneInput,
} from '../api';
import { useAuth } from '../auth';
import OrderDetails from '../components/OrderDetails';
import { card, ErrorBox, Field, PageHeading, primaryButton, secondaryButton, StatusBadge, SuccessBox, textLink } from '../components/ui';
import { usePageMeta } from '../site';

const ROLES: Role[] = ['Customer', 'Distributor', 'Driver', 'Admin'];
const STATUSES = Object.keys(statusLabel) as OrderStatus[];

function useLoad<T>(loader: () => Promise<T>) {
  const [data, setData] = useState<T | null>(null);
  const [error, setError] = useState('');
  const load = useCallback(() => {
    loader().then(setData).catch((e: Error) => setError(e.message));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);
  useEffect(load, [load]);
  return { data, error, setError, load };
}

const UsersTab: React.FC = () => {
  const { user: me } = useAuth();
  const { data: users, error, setError, load } = useLoad<User[]>(api.adminUsers);
  const [message, setMessage] = useState('');

  const change = async (u: User, role: Role) => {
    setError('');
    try {
      await api.setRole(u.id, role);
      setMessage(`${u.username} is now ${role}. It applies at their next login.`);
      load();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  return (
    <div className="space-y-3">
      <SuccessBox message={message} />
      <ErrorBox message={error} />
      <div className={`${card} overflow-x-auto`}>
        <table className="w-full min-w-[36rem] text-left text-sm">
          <thead className="bg-cream-dark text-navy">
            <tr>
              <th className="p-3">User</th>
              <th className="p-3">Email</th>
              <th className="p-3">Born</th>
              <th className="p-3">Role</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-cream-dark">
            {users?.map((u) => (
              <tr key={u.id}>
                <td className="p-3 font-medium">{u.username}</td>
                <td className="p-3">{u.email}</td>
                <td className="p-3">{formatDate(u.dateOfBirth)}</td>
                <td className="p-3">
                  <label className="sr-only" htmlFor={`role-${u.id}`}>
                    Role of {u.username}
                  </label>
                  <select id={`role-${u.id}`} value={u.role} disabled={u.id === me?.id} onChange={(e) => change(u, e.target.value as Role)}
                    className="rounded-md border border-slate-400 px-2 py-1">
                    {ROLES.map((r) => (
                      <option key={r}>{r}</option>
                    ))}
                  </select>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
};

const OrdersTab: React.FC = () => {
  const [status, setStatus] = useState('');
  const [orders, setOrders] = useState<Order[] | null>(null);
  const [open, setOpen] = useState<number | null>(null);
  const [error, setError] = useState('');

  const load = useCallback(() => {
    api.adminOrders(status || undefined).then(setOrders).catch((e: Error) => setError(e.message));
  }, [status]);
  useEffect(load, [load]);

  const change = async (o: Order, next: OrderStatus) => {
    if (next === 'Cancelled' && !window.confirm(`Cancel order #${o.id}? Its stock goes back on the shelf.`)) return;
    setError('');
    try {
      await api.setOrderStatus(o.id, next);
    } catch (e) {
      setError((e as Error).message);
    }
    load();
  };

  return (
    <div className="space-y-3">
      <div>
        <label htmlFor="ostatus" className="text-sm font-medium">
          Show
        </label>{' '}
        <select id="ostatus" value={status} onChange={(e) => setStatus(e.target.value)} className="rounded-md border border-slate-400 px-2 py-1">
          <option value="">All orders</option>
          {STATUSES.map((s) => (
            <option key={s} value={s}>
              {statusLabel[s]}
            </option>
          ))}
        </select>
      </div>
      <ErrorBox message={error} />
      <ul className="space-y-2">
        {orders?.map((o) => (
          <li key={o.id} className={`${card} p-4`}>
            <div className="flex flex-wrap items-center justify-between gap-2">
              <button className={`${textLink} text-left`} aria-expanded={open === o.id} onClick={() => setOpen(open === o.id ? null : o.id)}>
                #{o.id} · {o.customer?.username} · {formatDateTime(o.orderDate)} · {formatPrice(o.total)}
              </button>
              <div className="flex items-center gap-2">
                <StatusBadge status={o.status} />
                <label className="sr-only" htmlFor={`st-${o.id}`}>
                  Change status of order {o.id}
                </label>
                <select id={`st-${o.id}`} value={o.status} disabled={o.status === 'Cancelled'} onChange={(e) => change(o, e.target.value as OrderStatus)}
                  className="rounded-md border border-slate-400 px-2 py-1 text-sm">
                  {STATUSES.map((s) => (
                    <option key={s} value={s}>
                      {statusLabel[s]}
                    </option>
                  ))}
                </select>
              </div>
            </div>
            {open === o.id && (
              <div className="mt-4">
                <OrderDetails order={o} />
              </div>
            )}
          </li>
        ))}
        {orders?.length === 0 && <li className="text-slate-700">No orders.</li>}
      </ul>
    </div>
  );
};

const toLocalInput = (iso: string) => iso.slice(0, 16);

const CampaignsTab: React.FC = () => {
  const { data: campaigns, error, setError, load } = useLoad<Campaign[]>(() => api.getCampaigns(true));
  const blank: CampaignInput = { name: '', description: '', discount: 10, startDate: '', endDate: '' };
  const [editing, setEditing] = useState<Campaign | 'new' | null>(null);
  const [form, setForm] = useState<CampaignInput>(blank);
  const [errors, setErrors] = useState<Partial<Record<keyof CampaignInput, string>>>({});

  const edit = (c: Campaign | 'new') => {
    setEditing(c);
    setErrors({});
    setForm(c === 'new' ? blank : { ...c, startDate: toLocalInput(c.startDate), endDate: toLocalInput(c.endDate) });
  };

  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    const found: typeof errors = {};
    if (form.name.trim().length < 2) found.name = 'At least 2 characters.';
    if (form.description.trim().length < 5) found.description = 'At least 5 characters.';
    if (!(form.discount >= 0.5 && form.discount <= 90)) found.discount = '0.5–90 %.';
    if (!form.startDate) found.startDate = 'Required.';
    if (!form.endDate) found.endDate = 'Required.';
    else if (form.startDate && form.endDate <= form.startDate) found.endDate = 'Must be after the start.';
    setErrors(found);
    if (Object.keys(found).length) return;
    try {
      if (editing === 'new') await api.createCampaign(form);
      else if (editing) await api.updateCampaign(editing.id, form);
      setEditing(null);
      load();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  const remove = async (c: Campaign) => {
    if (!window.confirm(`Delete the campaign ${c.name}?`)) return;
    try {
      await api.deleteCampaign(c.id);
      load();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  const set = (key: keyof CampaignInput, numeric = false) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [key]: numeric ? Number(e.target.value) : e.target.value }));

  return (
    <div className="space-y-4">
      <ErrorBox message={error} />
      {editing ? (
        <form onSubmit={save} noValidate className={`${card} space-y-4 p-6`}>
          <h2 className="font-serif text-xl font-bold text-navy">{editing === 'new' ? 'New campaign' : `Edit ${editing.name}`}</h2>
          <Field label="Name" name="cname" value={form.name} onChange={set('name')} required maxLength={100} error={errors.name} />
          <Field label="Description" name="cdescription" value={form.description} onChange={set('description')} required maxLength={500} error={errors.description} />
          <div className="grid gap-4 sm:grid-cols-3">
            <Field label="Discount (%)" name="discount" type="number" min={0.5} max={90} step={0.5} value={form.discount} onChange={set('discount', true)} required error={errors.discount} />
            <Field label="Starts" name="startDate" type="datetime-local" value={form.startDate} onChange={set('startDate')} required error={errors.startDate} />
            <Field label="Ends" name="endDate" type="datetime-local" value={form.endDate} onChange={set('endDate')} required error={errors.endDate} />
          </div>
          <div className="flex gap-3">
            <button type="submit" className={primaryButton}>
              Save campaign
            </button>
            <button type="button" className={secondaryButton} onClick={() => setEditing(null)}>
              Cancel
            </button>
          </div>
        </form>
      ) : (
        <button className={primaryButton} onClick={() => edit('new')}>
          New campaign
        </button>
      )}
      <ul className="space-y-2">
        {campaigns?.map((c) => (
          <li key={c.id} className={`${card} flex flex-wrap items-center justify-between gap-2 p-4`}>
            <span>
              <strong>{c.name}</strong> · {c.discount}% · {formatDate(c.startDate)} – {formatDate(c.endDate)}
            </span>
            <span className="flex gap-4 text-sm">
              <button className={textLink} onClick={() => edit(c)}>
                Edit
              </button>
              <button className="text-wine underline" onClick={() => remove(c)}>
                Delete
              </button>
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
};

const ZonesTab: React.FC = () => {
  const { data: zones, error, setError, load } = useLoad<DeliveryZone[]>(api.getZones);
  const blank: ZoneInput = { name: '', postalCodePrefix: '', deliveryFee: 49, minOrderAmount: 250 };
  const [editing, setEditing] = useState<DeliveryZone | 'new' | null>(null);
  const [form, setForm] = useState<ZoneInput>(blank);
  const [errors, setErrors] = useState<Partial<Record<keyof ZoneInput, string>>>({});

  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    const found: typeof errors = {};
    if (form.name.trim().length < 2) found.name = 'At least 2 characters.';
    if (!/^\d{1,5}$/.test(form.postalCodePrefix)) found.postalCodePrefix = '1–5 digits.';
    if (!(form.deliveryFee >= 0)) found.deliveryFee = '0 or more.';
    if (!(form.minOrderAmount >= 0)) found.minOrderAmount = '0 or more.';
    setErrors(found);
    if (Object.keys(found).length) return;
    try {
      if (editing === 'new') await api.createZone(form);
      else if (editing) await api.updateZone(editing.id, form);
      setEditing(null);
      load();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  const remove = async (z: DeliveryZone) => {
    if (!window.confirm(`Delete the zone ${z.name}?`)) return;
    try {
      await api.deleteZone(z.id);
      load();
    } catch (err) {
      setError((err as Error).message);
    }
  };

  const set = (key: keyof ZoneInput, numeric = false) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [key]: numeric ? Number(e.target.value) : e.target.value }));

  return (
    <div className="space-y-4">
      <p className="text-sm text-slate-700">A postal code belongs to the zone with the longest matching prefix.</p>
      <ErrorBox message={error} />
      {editing ? (
        <form onSubmit={save} noValidate className={`${card} grid gap-4 p-6 sm:grid-cols-2`}>
          <Field label="Name" name="zname" value={form.name} onChange={set('name')} required maxLength={100} error={errors.name} />
          <Field label="Postal code prefix" name="postalCodePrefix" inputMode="numeric" value={form.postalCodePrefix} onChange={set('postalCodePrefix')} required maxLength={5} error={errors.postalCodePrefix} />
          <Field label="Delivery fee (kr)" name="deliveryFee" type="number" min={0} value={form.deliveryFee} onChange={set('deliveryFee', true)} required error={errors.deliveryFee} />
          <Field label="Minimum order (kr)" name="minOrderAmount" type="number" min={0} value={form.minOrderAmount} onChange={set('minOrderAmount', true)} required error={errors.minOrderAmount} />
          <div className="flex gap-3 sm:col-span-2">
            <button type="submit" className={primaryButton}>
              Save zone
            </button>
            <button type="button" className={secondaryButton} onClick={() => setEditing(null)}>
              Cancel
            </button>
          </div>
        </form>
      ) : (
        <button className={primaryButton} onClick={() => { setForm(blank); setErrors({}); setEditing('new'); }}>
          New zone
        </button>
      )}
      <ul className="space-y-2">
        {zones?.map((z) => (
          <li key={z.id} className={`${card} flex flex-wrap items-center justify-between gap-2 p-4`}>
            <span>
              <strong>{z.name}</strong> · postal codes {z.postalCodePrefix}… · fee {formatPrice(z.deliveryFee)} · minimum {formatPrice(z.minOrderAmount)}
            </span>
            <span className="flex gap-4 text-sm">
              <button className={textLink} onClick={() => { setForm({ ...z }); setErrors({}); setEditing(z); }}>
                Edit
              </button>
              <button className="text-wine underline" onClick={() => remove(z)}>
                Delete
              </button>
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
};

const AnalyticsTab: React.FC = () => {
  const { data, error } = useLoad<Analytics>(api.analytics);
  if (error) return <ErrorBox message={error} />;
  if (!data) return <p className="text-slate-700">Loading…</p>;
  const max = Math.max(1, ...data.byDay.map((d) => d.views));
  return (
    <div className="space-y-6">
      <p className="text-sm text-slate-700">
        Cookieless page views counted on our own server (no personal data), {formatDate(data.from)} – {formatDate(data.to)}.
      </p>
      <dl className="grid gap-4 sm:grid-cols-3">
        {[
          ['Page views', data.totalViews.toLocaleString('en-GB')],
          ['Orders', data.orderCount.toLocaleString('en-GB')],
          ['Revenue', formatPrice(data.revenue)],
        ].map(([label, value]) => (
          <div key={label} className={`${card} p-4`}>
            <dt className="text-sm text-slate-700">{label}</dt>
            <dd className="font-serif text-3xl font-bold text-navy">{value}</dd>
          </div>
        ))}
      </dl>
      <section className={`${card} p-4`} aria-labelledby="views-day">
        <h2 id="views-day" className="mb-3 font-semibold text-navy">
          Page views per day
        </h2>
        <div className="flex h-40 items-end gap-1" role="img" aria-label={`Page views per day; highest ${max}.`}>
          {data.byDay.map((d) => (
            <div key={d.day} className="flex-1 rounded-t bg-navy" style={{ height: `${(d.views / max) * 100}%`, minHeight: d.views ? 2 : 0 }}
              title={`${d.day}: ${d.views} views, ${d.orders} orders`} />
          ))}
        </div>
      </section>
      <section className={`${card} p-4`} aria-labelledby="top-pages">
        <h2 id="top-pages" className="mb-3 font-semibold text-navy">
          Top pages
        </h2>
        <table className="w-full text-sm">
          <tbody className="divide-y divide-cream-dark">
            {data.topPages.map((p) => (
              <tr key={p.path}>
                <td className="py-1.5">{p.path}</td>
                <td className="py-1.5 text-right">{p.views}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </div>
  );
};

const TABS = { orders: 'Orders', users: 'Users and roles', campaigns: 'Campaigns', zones: 'Delivery zones', analytics: 'Analytics' } as const;
type Tab = keyof typeof TABS;

const Admin: React.FC = () => {
  usePageMeta({ title: 'Admin', description: 'Bacchus Shipping administration.', noindex: true });
  const [tab, setTab] = useState<Tab>('orders');
  return (
    <div>
      <PageHeading title="Admin" />
      <div role="tablist" className="mb-4 flex flex-wrap gap-2 border-b border-cream-dark">
        {(Object.keys(TABS) as Tab[]).map((t) => (
          <button key={t} role="tab" aria-selected={tab === t} onClick={() => setTab(t)}
            className={`rounded-t-md px-4 py-2 font-medium ${tab === t ? 'bg-white text-navy shadow-sm' : 'text-slate-700 hover:text-navy'}`}>
            {TABS[t]}
          </button>
        ))}
      </div>
      <div role="tabpanel">
        {tab === 'orders' && <OrdersTab />}
        {tab === 'users' && <UsersTab />}
        {tab === 'campaigns' && <CampaignsTab />}
        {tab === 'zones' && <ZonesTab />}
        {tab === 'analytics' && <AnalyticsTab />}
      </div>
      <p className="mt-8 text-sm text-slate-700">
        Products and stock are managed in the <Link to="/staff" className={textLink}>staff room</Link>.
      </p>
    </div>
  );
};

export default Admin;
