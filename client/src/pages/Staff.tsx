import React, { useCallback, useEffect, useState } from 'react';
import { api, Category, formatDateTime, formatPrice, formatSlot, Order, Product, ProductInput } from '../api';
import { useAuth } from '../auth';
import { card, ErrorBox, Field, inputClass, PageHeading, primaryButton, secondaryButton, StatusBadge, SuccessBox, textLink } from '../components/ui';
import { usePageMeta } from '../site';

const emptyProduct: ProductInput = {
  categoryId: 1,
  name: '',
  description: '',
  price: 0,
  imageUrl: '/images/products/placeholder.svg',
  alcoholPercent: 0,
  volumeMl: 750,
  stock: 0,
  isActive: true,
};

type ProductErrors = Partial<Record<keyof ProductInput, string>>;

function validateProduct(p: ProductInput): ProductErrors {
  const e: ProductErrors = {};
  if (p.name.trim().length < 2) e.name = 'At least 2 characters.';
  if (p.description.trim().length < 10) e.description = 'At least 10 characters.';
  if (!(p.price > 0)) e.price = 'Enter a price above 0.';
  if (p.alcoholPercent < 0 || p.alcoholPercent > 99.9) e.alcoholPercent = '0–99.9 %.';
  if (!(p.volumeMl >= 1 && p.volumeMl <= 10000)) e.volumeMl = '1–10 000 ml.';
  if (!(p.stock >= 0) || !Number.isInteger(p.stock)) e.stock = 'A whole number, 0 or more.';
  if (!/^(\/|https:\/\/)\S+$/.test(p.imageUrl.trim())) e.imageUrl = 'A site path like /images/products/x.svg or an https address.';
  return e;
}

const ProductEditor: React.FC<{
  categories: Category[];
  product?: Product;
  onDone: (message: string) => void;
  onCancel: () => void;
}> = ({ categories, product, onDone, onCancel }) => {
  const [form, setForm] = useState<ProductInput>(product ? { ...product } : emptyProduct);
  const [errors, setErrors] = useState<ProductErrors>({});
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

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
      if (product) await api.updateProduct(product.id, form);
      else await api.createProduct(form);
      onDone(product ? `${form.name} is saved.` : `${form.name} is added.`);
    } catch (err) {
      setError((err as Error).message);
      setSaving(false);
    }
  };

  return (
    <form onSubmit={submit} noValidate className={`${card} space-y-4 p-6`}>
      <h2 className="font-serif text-xl font-bold text-navy">{product ? `Edit ${product.name}` : 'New product'}</h2>
      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Name" name="name" value={form.name} onChange={set('name')} required maxLength={200} error={errors.name} />
        <div>
          <label htmlFor="f-category" className="block text-sm font-medium text-slate-800">
            Category <span className="text-wine">*</span>
          </label>
          <select id="f-category" className={inputClass} value={form.categoryId} onChange={set('categoryId', true)}>
            {categories.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </div>
        <Field label="Price (kr)" name="price" type="number" min={0} step={0.01} value={form.price} onChange={set('price', true)} required error={errors.price} />
        <Field label="Stock" name="stock" type="number" min={0} step={1} value={form.stock} onChange={set('stock', true)} required error={errors.stock} />
        <Field label="Alcohol (%)" name="alcoholPercent" type="number" min={0} max={99.9} step={0.1} value={form.alcoholPercent} onChange={set('alcoholPercent', true)} required error={errors.alcoholPercent} />
        <Field label="Volume (ml)" name="volumeMl" type="number" min={1} step={1} value={form.volumeMl} onChange={set('volumeMl', true)} required error={errors.volumeMl} />
      </div>
      <Field label="Image" name="imageUrl" value={form.imageUrl} onChange={set('imageUrl')} required maxLength={500} error={errors.imageUrl}
        hint="Path of a picture in client/public, e.g. /images/products/placeholder.svg" />
      <div>
        <label htmlFor="f-description" className="block text-sm font-medium text-slate-800">
          Description <span className="text-wine">*</span>
        </label>
        <textarea id="f-description" rows={4} className={inputClass} value={form.description} onChange={set('description')} maxLength={4000}
          aria-invalid={errors.description ? true : undefined} />
        {errors.description && <p className="mt-1 text-sm text-red-700">{errors.description}</p>}
      </div>
      <label className="flex items-center gap-2 text-sm">
        <input type="checkbox" className="h-4 w-4 accent-navy" checked={form.isActive} onChange={set('isActive')} />
        Visible in the shop
      </label>
      <ErrorBox message={error} />
      <div className="flex gap-3">
        <button type="submit" disabled={saving} className={primaryButton}>
          {saving ? 'Saving…' : 'Save product'}
        </button>
        <button type="button" onClick={onCancel} className={secondaryButton}>
          Cancel
        </button>
      </div>
    </form>
  );
};

const StockCell: React.FC<{ product: Product; onSaved: () => void; onError: (m: string) => void }> = ({ product, onSaved, onError }) => {
  const [value, setValue] = useState(String(product.stock));
  useEffect(() => setValue(String(product.stock)), [product.stock]);
  const save = async () => {
    const stock = Number(value);
    if (!Number.isInteger(stock) || stock < 0) {
      onError('Stock must be a whole number, 0 or more.');
      setValue(String(product.stock));
      return;
    }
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
      aria-label={`Stock of ${product.name}`}
      type="number"
      min={0}
      className={`w-20 rounded-md border px-2 py-1 ${product.stock === 0 ? 'border-wine' : 'border-slate-400'}`}
      value={value}
      onChange={(e) => setValue(e.target.value)}
      onBlur={save}
      onKeyDown={(e) => e.key === 'Enter' && (e.target as HTMLInputElement).blur()}
    />
  );
};

const ProductsTab: React.FC = () => {
  const { user } = useAuth();
  const [products, setProducts] = useState<Product[]>([]);
  const [categories, setCategories] = useState<Category[]>([]);
  const [editing, setEditing] = useState<Product | 'new' | null>(null);
  const [filter, setFilter] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const load = useCallback(() => {
    api.getProducts({ all: true, sort: 'name' }).then(setProducts).catch((e: Error) => setError(e.message));
  }, []);
  useEffect(() => {
    load();
    api.getCategories().then(setCategories).catch(() => undefined);
  }, [load]);

  const remove = async (p: Product) => {
    if (!window.confirm(`Delete ${p.name}? Products that were ordered before are hidden instead.`)) return;
    try {
      const result = await api.deleteProduct(p.id);
      setMessage(result?.message ?? `${p.name} is deleted.`);
      load();
    } catch (e) {
      setError((e as Error).message);
    }
  };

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

  const shown = products.filter((p) => p.name.toLowerCase().includes(filter.toLowerCase()));
  const lowStock = products.filter((p) => p.isActive && p.stock < 10).length;

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <label htmlFor="pfilter" className="block text-sm font-medium text-slate-800">
            Find a product
          </label>
          <input id="pfilter" type="search" value={filter} onChange={(e) => setFilter(e.target.value)} className={`${inputClass} w-64`} />
        </div>
        <button className={primaryButton} onClick={() => setEditing('new')}>
          Add a product
        </button>
      </div>
      {lowStock > 0 && <p className="text-sm font-medium text-amber-900">{lowStock} products have fewer than 10 in stock.</p>}
      <SuccessBox message={message} />
      <ErrorBox message={error} />
      <div className={`${card} overflow-x-auto`}>
        <table className="w-full min-w-[40rem] text-left text-sm">
          <thead className="bg-cream-dark text-navy">
            <tr>
              <th className="p-3">Product</th>
              <th className="p-3">Category</th>
              <th className="p-3 text-right">Price</th>
              <th className="p-3">Stock</th>
              <th className="p-3">Shop</th>
              <th className="p-3">
                <span className="sr-only">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody className="divide-y divide-cream-dark">
            {shown.map((p) => (
              <tr key={p.id} className={p.isActive ? '' : 'bg-slate-50 text-slate-700'}>
                <td className="p-3 font-medium">{p.name}</td>
                <td className="p-3">{p.category?.name}</td>
                <td className="p-3 text-right">{formatPrice(p.price)}</td>
                <td className="p-3">
                  <StockCell product={p} onSaved={() => { setMessage(`Stock of ${p.name} updated.`); load(); }} onError={setError} />
                </td>
                <td className="p-3">{p.isActive ? 'Visible' : 'Hidden'}</td>
                <td className="whitespace-nowrap p-3 text-right">
                  <button className={textLink} onClick={() => setEditing(p)}>
                    Edit<span className="sr-only"> {p.name}</span>
                  </button>
                  {user?.role === 'Admin' && (
                    <button className="ml-4 text-wine underline" onClick={() => remove(p)}>
                      Delete<span className="sr-only"> {p.name}</span>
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

const OrdersTab: React.FC = () => {
  const [orders, setOrders] = useState<Order[] | null>(null);
  const [drivers, setDrivers] = useState<{ id: number; username: string }[]>([]);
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

  if (!orders) return <p className="text-slate-700">Loading orders…</p>;

  return (
    <div className="space-y-4">
      <ErrorBox message={error} />
      {orders.length === 0 && <p className="text-slate-700">No open orders. Time to restock the shelves!</p>}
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
              {o.customer?.username} {o.customer?.phone && `· ${o.customer.phone}`} · {o.address.street}, {o.address.postalCode} {o.address.city} · ordered{' '}
              {formatDateTime(o.orderDate)}
            </p>
            <ul className="mt-2 text-sm">
              {o.items.map((i) => (
                <li key={i.productId}>
                  {i.quantity} × {i.name}
                </li>
              ))}
            </ul>
            <div className="mt-3 flex flex-wrap items-center gap-3">
              {o.status === 'Placed' && (
                <button className={secondaryButton} onClick={() => run(() => api.prepareOrder(o.id))}>
                  Start preparing
                </button>
              )}
              {o.status === 'Preparing' && (
                <>
                  <label className="text-sm" htmlFor={`driver-${o.id}`}>
                    Driver
                  </label>
                  <select
                    id={`driver-${o.id}`}
                    className="rounded-md border border-slate-400 px-2 py-1.5 text-sm"
                    value={chosen[o.id] ?? ''}
                    onChange={(e) => setChosen((c) => ({ ...c, [o.id]: Number(e.target.value) }))}
                  >
                    <option value="">Choose…</option>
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
                    {o.delivery ? 'Change driver' : 'Hand to driver'}
                  </button>
                  {o.delivery?.driverName && <span className="text-sm text-slate-700">Waiting for {o.delivery.driverName} to pick up</span>}
                </>
              )}
              {o.status === 'OutForDelivery' && <span className="text-sm text-slate-700">On the way with {o.delivery?.driverName}</span>}
            </div>
          </li>
        ))}
      </ul>
    </div>
  );
};

const Staff: React.FC = () => {
  usePageMeta({ title: 'Staff: orders and stock', description: 'Bacchus Shipping staff pages.', noindex: true });
  const [tab, setTab] = useState<'orders' | 'products'>('orders');
  const tabClass = (t: string) =>
    `rounded-t-md px-4 py-2 font-medium ${tab === t ? 'bg-white text-navy shadow-sm' : 'text-slate-700 hover:text-navy'}`;
  return (
    <div>
      <PageHeading title="Staff room">Prepare incoming orders, hand them to drivers, and keep the shelves stocked.</PageHeading>
      <div role="tablist" className="mb-4 flex gap-2 border-b border-cream-dark">
        <button role="tab" aria-selected={tab === 'orders'} className={tabClass('orders')} onClick={() => setTab('orders')}>
          Incoming orders
        </button>
        <button role="tab" aria-selected={tab === 'products'} className={tabClass('products')} onClick={() => setTab('products')}>
          Products and stock
        </button>
      </div>
      <div role="tabpanel">{tab === 'orders' ? <OrdersTab /> : <ProductsTab />}</div>
    </div>
  );
};

export default Staff;
