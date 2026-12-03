import React, { useCallback, useEffect, useState } from 'react';
import { api, Category, formatDateTime, formatPrice, formatSlot, Order, Product, ProductInput } from '../api';
import { useAuth } from '../auth';
import { card, ErrorBox, Field, inputClass, PageHeading, primaryButton, secondaryButton, StatusBadge, SuccessBox, textLink } from '../components/ui';
import { pick, t } from '../i18n';
import { usePageMeta } from '../site';

// The staff room (/staff) for distributors and admins. Two tabs:
//  - Incoming orders: start preparing an order, then hand it to a driver.
//  - Products and stock: add and edit products, change stock right in the table.

// The starting values of the "new product" form.
const emptyProduct: ProductInput = {
  categoryId: 1,
  name: '',
  brand: '',
  description: '',
  descriptionSv: '',
  price: 0,
  imageUrl: '/images/products/placeholder.svg',
  alcoholPercent: 0,
  volumeMl: 750,
  stock: 0,
  isActive: true,
};

type ProductErrors = Partial<Record<keyof ProductInput, string>>;

/** Checks the product form; returns an error message per field (empty object = all fine). Same rules as the server. */
function validateProduct(p: ProductInput): ProductErrors {
  const e: ProductErrors = {};
  if (p.name.trim().length < 2) e.name = t('At least 2 characters.');
  if (p.description.trim().length < 10) e.description = t('At least 10 characters.');
  if ((p.descriptionSv ?? '').trim() && (p.descriptionSv ?? '').trim().length < 10) e.descriptionSv = t('At least 10 characters.');
  // "!(x > 0)" rather than "x <= 0" also catches NaN (an empty or broken number box).
  if (!(p.price > 0)) e.price = t('Enter a price above 0.');
  if (p.alcoholPercent < 0 || p.alcoholPercent > 99.9) e.alcoholPercent = t('0–99.9 %.');
  if (!(p.volumeMl >= 1 && p.volumeMl <= 10000)) e.volumeMl = t('1–10 000 ml.');
  if (!(p.stock >= 0) || !Number.isInteger(p.stock)) e.stock = t('A whole number, 0 or more.');
  if (!/^(\/|https:\/\/)\S+$/.test(p.imageUrl.trim())) e.imageUrl = t('A site path like /images/products/x.svg or an https address.');
  return e;
}

/** The form for adding a product (no "product" given) or editing one. */
const ProductEditor: React.FC<{
  categories: Category[];
  product?: Product;
  onDone: (message: string) => void;
  onCancel: () => void;
}> = ({ categories, product, onDone, onCancel }) => {
  const [form, setForm] = useState<ProductInput>(product ? { ...product, descriptionSv: product.descriptionSv ?? '' } : emptyProduct);
  const [errors, setErrors] = useState<ProductErrors>({});
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  // Updates one field. Number fields (numeric = true) are turned from text into numbers,
  // checkboxes give true/false.
  const set = (key: keyof ProductInput, numeric = false) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>) => {
    const target = e.target as HTMLInputElement;
    const value = target.type === 'checkbox' ? target.checked : numeric ? Number(target.value) : target.value;
    setForm((f) => ({ ...f, [key]: value }));
  };

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    const found = validateProduct(form);
    setErrors(found);
    if (Object.keys(found).length) return;
    setSaving(true);
    setError('');
    try {
      // Editing an existing product, or adding a new one?
      if (product) await api.updateProduct(product.id, form);
      else await api.createProduct(form);
      onDone(product ? t('{name} is saved.', { name: form.name }) : t('{name} is added.', { name: form.name }));
    } catch (err) {
      setError((err as Error).message);
      setSaving(false);
    }
  };

  return (
    <form onSubmit={submit} noValidate className={`${card} space-y-4 p-6`}>
      <h2 className="font-serif text-xl font-bold text-navy">{product ? t('Edit {name}', { name: product.name }) : t('New product')}</h2>
      <div className="grid gap-4 sm:grid-cols-2">
        <Field label={t('Name')} name="name" value={form.name} onChange={set('name')} required maxLength={200} error={errors.name} />
        <Field label={t('Brand')} name="brand" value={form.brand ?? ''} onChange={set('brand')} maxLength={100} error={errors.brand} />
        <div>
          <label htmlFor="f-category" className="block text-sm font-medium text-slate-800">
            {t('Category')} <span className="text-wine">*</span>
          </label>
          <select id="f-category" className={inputClass} value={form.categoryId} onChange={set('categoryId', true)}>
            {categories.map((c) => (
              <option key={c.id} value={c.id}>
                {pick(c.name, c.nameSv)}
              </option>
            ))}
          </select>
        </div>
        <Field label={t('Price (kr)')} name="price" type="number" min={0} step={0.01} value={form.price} onChange={set('price', true)} required error={errors.price} />
        <Field label={t('Stock')} name="stock" type="number" min={0} step={1} value={form.stock} onChange={set('stock', true)} required error={errors.stock} />
        <Field label={t('Alcohol (%)')} name="alcoholPercent" type="number" min={0} max={99.9} step={0.1} value={form.alcoholPercent} onChange={set('alcoholPercent', true)} required error={errors.alcoholPercent} />
        <Field label={t('Volume (ml)')} name="volumeMl" type="number" min={1} step={1} value={form.volumeMl} onChange={set('volumeMl', true)} required error={errors.volumeMl} />
      </div>
      <Field label={t('Image')} name="imageUrl" value={form.imageUrl} onChange={set('imageUrl')} required maxLength={500} error={errors.imageUrl}
        hint={t('Path of a picture in client/public, e.g. /images/products/placeholder.svg')} />
      <div>
        <label htmlFor="f-description" className="block text-sm font-medium text-slate-800">
          {t('Description (English)')} <span className="text-wine">*</span>
        </label>
        <textarea id="f-description" rows={4} className={inputClass} value={form.description} onChange={set('description')} maxLength={4000}
          aria-invalid={errors.description ? true : undefined} />
        {errors.description && <p className="mt-1 text-sm text-red-700">{errors.description}</p>}
      </div>
      <div>
        <label htmlFor="f-descriptionSv" className="block text-sm font-medium text-slate-800">
          {t('Description (Swedish)')}
        </label>
        <textarea id="f-descriptionSv" rows={4} lang="sv" className={inputClass} value={form.descriptionSv ?? ''} onChange={set('descriptionSv')}
          maxLength={4000} aria-invalid={errors.descriptionSv ? true : undefined} aria-describedby="f-descriptionSv-hint" />
        {errors.descriptionSv ? (
          <p className="mt-1 text-sm text-red-700">{errors.descriptionSv}</p>
        ) : (
          <p id="f-descriptionSv-hint" className="mt-1 text-xs text-slate-600">
            {t('Shown when the shop is in Swedish. Leave it empty to show the English text.')}
          </p>
        )}
      </div>
      <label className="flex items-center gap-2 text-sm">
        <input type="checkbox" className="h-4 w-4 accent-navy" checked={form.isActive} onChange={set('isActive')} />
        {t('Visible in the shop')}
      </label>
      <ErrorBox message={error} />
      <div className="flex gap-3">
        <button type="submit" disabled={saving} className={primaryButton}>
          {saving ? t('Saving…') : t('Save product')}
        </button>
        <button type="button" onClick={onCancel} className={secondaryButton}>
          {t('Cancel')}
        </button>
      </div>
    </form>
  );
};

/** The stock number in the products table: type a new number, and it is saved when you leave the box or press Enter. */
const StockCell: React.FC<{ product: Product; onSaved: () => void; onError: (m: string) => void }> = ({ product, onSaved, onError }) => {
  // What is in the box (text, because the user may be half-way through typing).
  const [value, setValue] = useState(String(product.stock));
  // If the stock changes from outside (the list was reloaded), show the new number.
  useEffect(() => setValue(String(product.stock)), [product.stock]);
  const save = async () => {
    const stock = Number(value);
    if (!Number.isInteger(stock) || stock < 0) {
      onError(t('Stock must be a whole number, 0 or more.'));
      // Put the old number back.
      setValue(String(product.stock));
      return;
    }
    // Unchanged: nothing to save.
    if (stock === product.stock) return;
    try {
      await api.setStock(product.id, stock);
      onSaved();
    } catch (e) {
      onError((e as Error).message);
    }
  };
  return (
    <input
      aria-label={t('Stock of {name}', { name: product.name })}
      type="number"
      min={0}
      className={`w-20 rounded-md border px-2 py-1 ${product.stock === 0 ? 'border-wine' : 'border-slate-400'}`}
      value={value}
      onChange={(e) => setValue(e.target.value)}
      onBlur={save}
      // Enter takes the focus away from the box, which triggers onBlur and so saves.
      onKeyDown={(e) => e.key === 'Enter' && (e.target as HTMLInputElement).blur()}
    />
  );
};

/** The "Products and stock" tab: a table of every product, hidden ones included. */
const ProductsTab: React.FC = () => {
  const { user } = useAuth();
  const [products, setProducts] = useState<Product[]>([]);
  const [categories, setCategories] = useState<Category[]>([]);
  // The product being edited, 'new' for a new one, or null to show the table.
  const [editing, setEditing] = useState<Product | 'new' | null>(null);
  // The text in the "Find a product" box.
  const [filter, setFilter] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  // all: true = include hidden products (only allowed for staff).
  const load = useCallback(() => {
    api.getProducts({ all: true, sort: 'name' }).then(setProducts).catch((e: Error) => setError(e.message));
  }, []);
  useEffect(() => {
    load();
    api.getCategories().then(setCategories).catch(() => undefined);
  }, [load]);

  const remove = async (p: Product) => {
    if (!window.confirm(t('Delete {name}? Products that were ordered before are hidden instead.', { name: p.name }))) return;
    try {
      const result = await api.deleteProduct(p.id);
      setMessage(result?.message ?? t('{name} is deleted.', { name: p.name }));
      load();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  // Puts a drink on or takes it off the "Christmas favourites" list on the shop's home page (admins only).
  const toggleFavourite = async (p: Product) => {
    setError('');
    try {
      await api.setFeatured(p.id, !p.isFeatured);
      setMessage(p.isFeatured ? t('{name} is no longer a Christmas favourite.', { name: p.name }) : t('{name} is now a Christmas favourite.', { name: p.name }));
      load();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  // While editing, show only the form instead of the table.
  if (editing) {
    return (
      <ProductEditor
        categories={categories}
        product={editing === 'new' ? undefined : editing}
        onCancel={() => setEditing(null)}
        onDone={(m) => {
          setMessage(m);
          setEditing(null);
          load();
        }}
      />
    );
  }

  // The products whose name contains the filter text (upper/lower case ignored).
  const shown = products.filter((p) => p.name.toLowerCase().includes(filter.toLowerCase()));
  // How many visible products are running low, for the warning above the table.
  const lowStock = products.filter((p) => p.isActive && p.stock < 10).length;
  // Only admins may change the favourites (the server checks this too); staff only see them.
  const isAdmin = user?.role === 'Admin';
  const favourites = products.filter((p) => p.isFeatured && p.isActive).length;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <label htmlFor="pfilter" className="block text-sm font-medium text-slate-800">
            {t('Find a product')}
          </label>
          <input id="pfilter" type="search" value={filter} onChange={(e) => setFilter(e.target.value)} className={`${inputClass} w-64`} />
        </div>
        <button className={primaryButton} onClick={() => setEditing('new')}>
          {t('Add a product')}
        </button>
      </div>
      <p className="text-sm text-slate-800">
        {t("{n} visible drinks are Christmas favourites on the shop's home page.", { n: favourites })}{' '}
        {isAdmin ? t('Click a star to add or remove one.') : t('Only an admin can change them.')}
      </p>
      {lowStock > 0 && <p className="text-sm font-medium text-amber-900">{t('{n} products have fewer than 10 in stock.', { n: lowStock })}</p>}
      <SuccessBox message={message} />
      <ErrorBox message={error} />
      <div className={`${card} overflow-x-auto`}>
        <table className="w-full min-w-[40rem] text-left text-sm">
          <thead className="bg-cream-dark text-navy">
            <tr>
              <th className="p-3">{t('Product')}</th>
              <th className="p-3">{t('Category')}</th>
              <th className="p-3 text-right">{t('Price')}</th>
              <th className="p-3">{t('Stock')}</th>
              <th className="p-3">{t('Shop')}</th>
              <th className="p-3">{t('Favourite')}</th>
              <th className="p-3">
                <span className="sr-only">{t('Actions')}</span>
              </th>
            </tr>
          </thead>
          <tbody className="divide-y divide-cream-dark">
            {shown.map((p) => (
              <tr key={p.id} className={p.isActive ? '' : 'bg-slate-50 text-slate-700'}>
                <td className="p-3 font-medium">{p.name}</td>
                <td className="p-3">{p.category ? pick(p.category.name, p.category.nameSv) : ''}</td>
                <td className="p-3 text-right">{formatPrice(p.price)}</td>
                <td className="p-3">
                  <StockCell product={p} onSaved={() => { setMessage(t('Stock of {name} updated.', { name: p.name })); load(); }} onError={setError} />
                </td>
                <td className="p-3">{p.isActive ? t('Visible') : t('Hidden')}</td>
                <td className="p-3">
                  {isAdmin ? (
                    // aria-pressed tells screen readers this is an on/off button and whether it is on.
                    <button
                      type="button"
                      aria-pressed={p.isFeatured}
                      aria-label={t('Christmas favourite: {name}', { name: p.name })}
                      title={p.isFeatured ? t('Remove from Christmas favourites') : t('Add to Christmas favourites')}
                      onClick={() => toggleFavourite(p)}
                      className={`text-xl leading-none ${p.isFeatured ? 'text-gold-dark' : 'text-slate-400 hover:text-gold-dark'}`}
                    >
                      {p.isFeatured ? '★' : '☆'}
                    </button>
                  ) : (
                    p.isFeatured && (
                      <span className="text-xl leading-none text-gold-dark" role="img" aria-label={t('Christmas favourite')}>
                        ★
                      </span>
                    )
                  )}
                </td>
                <td className="whitespace-nowrap p-3 text-right">
                  <button className={textLink} onClick={() => setEditing(p)}>
                    {t('Edit')}<span className="sr-only"> {p.name}</span>
                  </button>
                  {/* Only admins may delete products (the server checks this too). */}
                  {isAdmin && (
                    <button className="ml-4 text-wine underline" onClick={() => remove(p)}>
                      {t('Delete')}<span className="sr-only"> {p.name}</span>
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
};

/** The "Incoming orders" tab: open orders, soonest delivery first, refreshed every 30 seconds. */
const OrdersTab: React.FC = () => {
  const [orders, setOrders] = useState<Order[] | null>(null);
  const [drivers, setDrivers] = useState<{ id: number; username: string }[]>([]);
  // The driver picked in each order's list, by order id: { 12: 3 } means order 12 → driver 3.
  const [chosen, setChosen] = useState<Record<number, number>>({});
  const [error, setError] = useState('');

  const load = useCallback(() => {
    api.staffOrders().then(setOrders).catch((e: Error) => setError(e.message));
  }, []);
  useEffect(() => {
    load();
    api.staffDrivers().then(setDrivers).catch(() => undefined);
    const timer = window.setInterval(load, 30000);
    return () => window.clearInterval(timer);
  }, [load]);

  const run = async (action: () => Promise<void>) => {
    setError('');
    try {
      await action();
    } catch (e) {
      setError((e as Error).message);
    }
    load();
  };

  if (!orders) return <p className="text-slate-700">{t('Loading orders…')}</p>;

  return (
    <div className="space-y-4">
      <ErrorBox message={error} />
      {orders.length === 0 && <p className="text-slate-700">{t('No open orders. Time to restock the shelves!')}</p>}
      <ul className="space-y-4">
        {orders.map((o) => (
          <li key={o.id} className={`${card} p-5`}>
            <div className="flex flex-wrap items-center justify-between gap-2">
              <h3 className="font-serif text-lg font-bold text-navy">
                #{o.id} · {formatSlot(o.requestedDeliveryTime)}
              </h3>
              <StatusBadge status={o.status} />
            </div>
            <p className="text-sm text-slate-700">
              {o.customer?.username} {o.customer?.phone && `· ${o.customer.phone}`} · {o.address.street}, {o.address.postalCode} {o.address.city} ·{' '}
              {t('ordered {date}', { date: formatDateTime(o.orderDate) })}
            </p>
            <ul className="mt-2 text-sm">
              {o.items.map((i) => (
                <li key={i.productId}>
                  {i.quantity} × {i.name}
                </li>
              ))}
            </ul>
            {/* The buttons depend on the order's status: Placed → "Start preparing"; Preparing → pick a driver. */}
            <div className="mt-3 flex flex-wrap items-center gap-3">
              {o.status === 'Placed' && (
                <button className={secondaryButton} onClick={() => run(() => api.prepareOrder(o.id))}>
                  {t('Start preparing')}
                </button>
              )}
              {o.status === 'Preparing' && (
                <>
                  <label className="text-sm" htmlFor={`driver-${o.id}`}>
                    {t('Driver')}
                  </label>
                  <select
                    id={`driver-${o.id}`}
                    className="rounded-md border border-slate-400 px-2 py-1.5 text-sm"
                    value={chosen[o.id] ?? ''}
                    onChange={(e) => setChosen((c) => ({ ...c, [o.id]: Number(e.target.value) }))}
                  >
                    <option value="">{t('Choose…')}</option>
                    {drivers.map((d) => (
                      <option key={d.id} value={d.id}>
                        {d.username}
                      </option>
                    ))}
                  </select>
                  <button
                    className={secondaryButton}
                    disabled={!chosen[o.id]}
                    onClick={() => run(() => api.assignDriver(o.id, chosen[o.id]))}
                  >
                    {o.delivery ? t('Change driver') : t('Hand to driver')}
                  </button>
                  {o.delivery?.driverName && <span className="text-sm text-slate-700">{t('Waiting for {name} to pick up', { name: o.delivery.driverName })}</span>}
                </>
              )}
              {o.status === 'OutForDelivery' && <span className="text-sm text-slate-700">{t('On the way with {name}', { name: o.delivery?.driverName ?? '' })}</span>}
            </div>
          </li>
        ))}
      </ul>
    </div>
  );
};

/** The page itself: a heading and two tabs. */
const Staff: React.FC = () => {
  usePageMeta({ title: t('Staff: orders and stock'), description: t('Bacchus Shipping staff pages.'), noindex: true });
  // Which tab is open.
  const [tab, setTab] = useState<'orders' | 'products'>('orders');
  const tabClass = (t: string) =>
    `rounded-t-md px-4 py-2 font-medium ${tab === t ? 'bg-white text-navy shadow-sm' : 'text-slate-700 hover:text-navy'}`;
  return (
    <div>
      <PageHeading title={t('Staff room')}>{t('Prepare incoming orders, hand them to drivers, and keep the shelves stocked.')}</PageHeading>
      {/* role="tablist"/"tab"/"tabpanel" tell screen readers these buttons work as tabs. */}
      <div role="tablist" className="mb-4 flex gap-2 border-b border-cream-dark">
        <button role="tab" aria-selected={tab === 'orders'} className={tabClass('orders')} onClick={() => setTab('orders')}>
          {t('Incoming orders')}
        </button>
        <button role="tab" aria-selected={tab === 'products'} className={tabClass('products')} onClick={() => setTab('products')}>
          {t('Products and stock')}
        </button>
      </div>
      <div role="tabpanel">{tab === 'orders' ? <OrdersTab /> : <ProductsTab />}</div>
    </div>
  );
};

export default Staff;
