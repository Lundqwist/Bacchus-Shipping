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
  statusText,
  User,
  ZoneInput,
} from '../api';
import { useAuth } from '../auth';
import OrderDetails from '../components/OrderDetails';
import { card, ErrorBox, Field, PageHeading, primaryButton, secondaryButton, StatusBadge, SuccessBox, textLink } from '../components/ui';
import { locale, pick, t } from '../i18n';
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
      setMessage(t('{name} is now {role}. It applies at their next login.', { name: u.username, role: t(role) }));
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
              <th className="p-3">{t('User')}</th>
              <th className="p-3">{t('Email')}</th>
              <th className="p-3">{t('Born')}</th>
              <th className="p-3">{t('Role')}</th>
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
                    {t('Role of {name}', { name: u.username })}
                  </label>
                  <select id={`role-${u.id}`} value={u.role} disabled={u.id === me?.id} onChange={(e) => change(u, e.target.value as Role)}
                    className="rounded-md border border-slate-400 px-2 py-1">
                    {ROLES.map((r) => (
                      <option key={r} value={r}>
                        {t(r)}
                      </option>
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
    if (next === 'Cancelled' && !window.confirm(t('Cancel order #{id}? Its stock goes back on the shelf.', { id: o.id }))) return;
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
          {t('Show')}
        </label>{' '}
        <select id="ostatus" value={status} onChange={(e) => setStatus(e.target.value)} className="rounded-md border border-slate-400 px-2 py-1">
          <option value="">{t('All orders')}</option>
          {STATUSES.map((s) => (
            <option key={s} value={s}>
              {statusText(s)}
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
                  {t('Change status of order {id}', { id: o.id })}
                </label>
                <select id={`st-${o.id}`} value={o.status} disabled={o.status === 'Cancelled'} onChange={(e) => change(o, e.target.value as OrderStatus)}
                  className="rounded-md border border-slate-400 px-2 py-1 text-sm">
                  {STATUSES.map((s) => (
                    <option key={s} value={s}>
                      {statusText(s)}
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
        {orders?.length === 0 && <li className="text-slate-700">{t('No orders.')}</li>}
      </ul>
    </div>
  );
};

const toLocalInput = (iso: string) => iso.slice(0, 16);

const CampaignsTab: React.FC = () => {
  const { data: campaigns, error, setError, load } = useLoad<Campaign[]>(() => api.getCampaigns(true));
  const blank: CampaignInput = { name: '', nameSv: '', description: '', descriptionSv: '', discount: 10, startDate: '', endDate: '' };
  const [editing, setEditing] = useState<Campaign | 'new' | null>(null);
  const [form, setForm] = useState<CampaignInput>(blank);
  const [errors, setErrors] = useState<Partial<Record<keyof CampaignInput, string>>>({});

  const edit = (c: Campaign | 'new') => {
    setEditing(c);
    setErrors({});
    setForm(
      c === 'new'
        ? blank
        : { ...c, nameSv: c.nameSv ?? '', descriptionSv: c.descriptionSv ?? '', startDate: toLocalInput(c.startDate), endDate: toLocalInput(c.endDate) }
    );
  };

  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    const found: typeof errors = {};
    const nameSv = (form.nameSv ?? '').trim();
    const descriptionSv = (form.descriptionSv ?? '').trim();
    if (form.name.trim().length < 2) found.name = t('At least 2 characters.');
    if (nameSv && nameSv.length < 2) found.nameSv = t('At least 2 characters.');
    if (form.description.trim().length < 5) found.description = t('At least 5 characters.');
    if (descriptionSv && descriptionSv.length < 5) found.descriptionSv = t('At least 5 characters.');
    if (!(form.discount >= 0.5 && form.discount <= 90)) found.discount = t('0.5–90 %.');
    if (!form.startDate) found.startDate = t('Required.');
    if (!form.endDate) found.endDate = t('Required.');
    else if (form.startDate && form.endDate <= form.startDate) found.endDate = t('Must be after the start.');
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
    if (!window.confirm(t('Delete the campaign {name}?', { name: pick(c.name, c.nameSv) }))) return;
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
          <h2 className="font-serif text-xl font-bold text-navy">
            {editing === 'new' ? t('New campaign') : t('Edit {name}', { name: pick(editing.name, editing.nameSv) })}
          </h2>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('Name (English)')} name="cname" value={form.name} onChange={set('name')} required maxLength={100} error={errors.name} />
            <Field label={t('Name (Swedish)')} name="cnameSv" lang="sv" value={form.nameSv ?? ''} onChange={set('nameSv')} maxLength={100} error={errors.nameSv}
              hint={t('Leave empty to use the English text.')} />
            <Field label={t('Description (English)')} name="cdescription" value={form.description} onChange={set('description')} required maxLength={500} error={errors.description} />
            <Field label={t('Description (Swedish)')} name="cdescriptionSv" lang="sv" value={form.descriptionSv ?? ''} onChange={set('descriptionSv')} maxLength={500}
              error={errors.descriptionSv} hint={t('Leave empty to use the English text.')} />
          </div>
          <div className="grid gap-4 sm:grid-cols-3">
            <Field label={t('Discount (%)')} name="discount" type="number" min={0.5} max={90} step={0.5} value={form.discount} onChange={set('discount', true)} required error={errors.discount} />
            <Field label={t('Starts')} name="startDate" type="datetime-local" value={form.startDate} onChange={set('startDate')} required error={errors.startDate} />
            <Field label={t('Ends')} name="endDate" type="datetime-local" value={form.endDate} onChange={set('endDate')} required error={errors.endDate} />
          </div>
          <div className="flex gap-3">
            <button type="submit" className={primaryButton}>
              {t('Save campaign')}
            </button>
            <button type="button" className={secondaryButton} onClick={() => setEditing(null)}>
              {t('Cancel')}
            </button>
          </div>
        </form>
      ) : (
        <button className={primaryButton} onClick={() => edit('new')}>
          {t('New campaign')}
        </button>
      )}
      <ul className="space-y-2">
        {campaigns?.map((c) => (
          <li key={c.id} className={`${card} flex flex-wrap items-center justify-between gap-2 p-4`}>
            <span>
              <strong>{pick(c.name, c.nameSv)}</strong> · {c.discount}% · {formatDate(c.startDate)} – {formatDate(c.endDate)}
            </span>
            <span className="flex gap-4 text-sm">
              <button className={textLink} onClick={() => edit(c)}>
                {t('Edit')}
              </button>
              <button className="text-wine underline" onClick={() => remove(c)}>
                {t('Delete')}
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
  const blank: ZoneInput = { name: '', nameSv: '', postalCodePrefix: '', deliveryFee: 49, minOrderAmount: 250 };
  const [editing, setEditing] = useState<DeliveryZone | 'new' | null>(null);
  const [form, setForm] = useState<ZoneInput>(blank);
  const [errors, setErrors] = useState<Partial<Record<keyof ZoneInput, string>>>({});

  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    const found: typeof errors = {};
    const nameSv = (form.nameSv ?? '').trim();
    if (form.name.trim().length < 2) found.name = t('At least 2 characters.');
    if (nameSv && nameSv.length < 2) found.nameSv = t('At least 2 characters.');
    if (!/^\d{1,5}$/.test(form.postalCodePrefix)) found.postalCodePrefix = t('1–5 digits.');
    if (!(form.deliveryFee >= 0)) found.deliveryFee = t('0 or more.');
    if (!(form.minOrderAmount >= 0)) found.minOrderAmount = t('0 or more.');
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
    if (!window.confirm(t('Delete the zone {name}?', { name: pick(z.name, z.nameSv) }))) return;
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
      <p className="text-sm text-slate-700">{t('A postal code belongs to the zone with the longest matching prefix.')}</p>
      <ErrorBox message={error} />
      {editing ? (
        <form onSubmit={save} noValidate className={`${card} grid gap-4 p-6 sm:grid-cols-2`}>
          <Field label={t('Name (English)')} name="zname" value={form.name} onChange={set('name')} required maxLength={100} error={errors.name} />
          <Field label={t('Name (Swedish)')} name="znameSv" lang="sv" value={form.nameSv ?? ''} onChange={set('nameSv')} maxLength={100} error={errors.nameSv}
            hint={t('Leave empty to use the English text.')} />
          <Field label={t('Postal code prefix')} name="postalCodePrefix" inputMode="numeric" value={form.postalCodePrefix} onChange={set('postalCodePrefix')} required maxLength={5} error={errors.postalCodePrefix} />
          <Field label={t('Delivery fee (kr)')} name="deliveryFee" type="number" min={0} value={form.deliveryFee} onChange={set('deliveryFee', true)} required error={errors.deliveryFee} />
          <Field label={t('Minimum order (kr)')} name="minOrderAmount" type="number" min={0} value={form.minOrderAmount} onChange={set('minOrderAmount', true)} required error={errors.minOrderAmount} />
          <div className="flex gap-3 sm:col-span-2">
            <button type="submit" className={primaryButton}>
              {t('Save zone')}
            </button>
            <button type="button" className={secondaryButton} onClick={() => setEditing(null)}>
              {t('Cancel')}
            </button>
          </div>
        </form>
      ) : (
        <button className={primaryButton} onClick={() => { setForm(blank); setErrors({}); setEditing('new'); }}>
          {t('New zone')}
        </button>
      )}
      <ul className="space-y-2">
        {zones?.map((z) => (
          <li key={z.id} className={`${card} flex flex-wrap items-center justify-between gap-2 p-4`}>
            <span>
              <strong>{pick(z.name, z.nameSv)}</strong> ·{' '}
              {t('postal codes {prefix}… · fee {fee} · minimum {minimum}', {
                prefix: z.postalCodePrefix,
                fee: formatPrice(z.deliveryFee),
                minimum: formatPrice(z.minOrderAmount),
              })}
            </span>
            <span className="flex gap-4 text-sm">
              <button className={textLink} onClick={() => { setForm({ ...z, nameSv: z.nameSv ?? '' }); setErrors({}); setEditing(z); }}>
                {t('Edit')}
              </button>
              <button className="text-wine underline" onClick={() => remove(z)}>
                {t('Delete')}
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
  if (!data) return <p className="text-slate-700">{t('Loading')}…</p>;
  const max = Math.max(1, ...data.byDay.map((d) => d.views));
  return (
    <div className="space-y-6">
      <p className="text-sm text-slate-700">
        {t('Cookieless page views counted on our own server (no personal data), {from} – {to}.', {
          from: formatDate(data.from),
          to: formatDate(data.to),
        })}
      </p>
      <dl className="grid gap-4 sm:grid-cols-3">
        {[
          [t('Page views'), data.totalViews.toLocaleString(locale())],
          [t('Orders'), data.orderCount.toLocaleString(locale())],
          [t('Revenue'), formatPrice(data.revenue)],
        ].map(([label, value]) => (
          <div key={label} className={`${card} p-4`}>
            <dt className="text-sm text-slate-700">{label}</dt>
            <dd className="font-serif text-3xl font-bold text-navy">{value}</dd>
          </div>
        ))}
      </dl>
      <section className={`${card} p-4`} aria-labelledby="views-day">
        <h2 id="views-day" className="mb-3 font-semibold text-navy">
          {t('Page views per day')}
        </h2>
        <div className="flex h-40 items-end gap-1" role="img" aria-label={t('Page views per day; highest {max}.', { max })}>
          {data.byDay.map((d) => (
            <div key={d.day} className="flex-1 rounded-t bg-navy" style={{ height: `${(d.views / max) * 100}%`, minHeight: d.views ? 2 : 0 }}
              title={t('{day}: {views} views, {orders} orders', { day: d.day, views: d.views, orders: d.orders })} />
          ))}
        </div>
      </section>
      <section className={`${card} p-4`} aria-labelledby="top-pages">
        <h2 id="top-pages" className="mb-3 font-semibold text-navy">
          {t('Top pages')}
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

// Tab names are translated with t() when shown.
const TABS = { orders: 'Orders', users: 'Users and roles', campaigns: 'Campaigns', zones: 'Delivery zones', analytics: 'Analytics' } as const;
type Tab = keyof typeof TABS;

const Admin: React.FC = () => {
  usePageMeta({ title: t('Admin'), description: t('Bacchus Shipping administration.'), noindex: true });
  const [tab, setTab] = useState<Tab>('orders');
  return (
    <div>
      <PageHeading title={t('Admin')} />
      <div role="tablist" className="mb-4 flex flex-wrap gap-2 border-b border-cream-dark">
        {(Object.keys(TABS) as Tab[]).map((id) => (
          <button key={id} role="tab" aria-selected={tab === id} onClick={() => setTab(id)}
            className={`rounded-t-md px-4 py-2 font-medium ${tab === id ? 'bg-white text-navy shadow-sm' : 'text-slate-700 hover:text-navy'}`}>
            {t(TABS[id])}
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
        {t('Products and stock are managed in the')} <Link to="/staff" className={textLink}>{t('staff room')}</Link>.
      </p>
    </div>
  );
};

export default Admin;
