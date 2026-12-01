import React, { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { api, Category, Product } from '../api';
import ProductCard from '../components/ProductCard';
import { inputClass, Loading, PageHeading } from '../components/ui';
import { pick, t } from '../i18n';
import { usePageMeta } from '../site';

// Labels are translated with t() when shown.
const SORTS = [
  { value: 'name', label: 'Name A–Z' },
  { value: 'price-asc', label: 'Price, low to high' },
  { value: 'price-desc', label: 'Price, high to low' },
  { value: 'abv-asc', label: 'Alcohol, low to high' },
  { value: 'abv-desc', label: 'Alcohol, high to low' },
];

const num = (value: string | null) => (value === null || value === '' || isNaN(Number(value)) ? undefined : Number(value));

/** Catalogue. All filters live in the address bar, so a filtered list can be bookmarked or shared. */
const Products: React.FC = () => {
  const [params, setParams] = useSearchParams();
  const [categories, setCategories] = useState<Category[]>([]);
  const [products, setProducts] = useState<Product[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [search, setSearch] = useState(params.get('q') ?? '');
  // Phones: the filters fold away behind a button so the drinks come first.
  const [showFilters, setShowFilters] = useState(false);

  const categoryId = num(params.get('category'));
  const category = categories.find((c) => c.id === categoryId);
  const categoryName = category ? pick(category.name, category.nameSv) : '';

  usePageMeta({
    title: category ? t('{category} delivered', { category: categoryName }) : t('All drinks'),
    description: category
      ? t('Order {category} online from Bacchus Shipping, delivered to your door in a two-hour window.', {
          category: categoryName.toLowerCase(),
        })
      : t('Browse our wines, beers, ciders, spirits and alcohol-free drinks. Search, filter by price and alcohol, and order for delivery.'),
  });

  useEffect(() => {
    api.getCategories().then(setCategories).catch(() => undefined);
  }, []);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    api
      .getProducts({
        search: params.get('q') ?? undefined,
        categoryId,
        minPrice: num(params.get('minPrice')),
        maxPrice: num(params.get('maxPrice')),
        minAbv: num(params.get('minAbv')),
        maxAbv: num(params.get('maxAbv')),
        inStockOnly: params.get('inStock') === '1' || undefined,
        sort: params.get('sort') ?? 'name',
      })
      .then((data) => !cancelled && (setProducts(data), setError('')))
      .catch((e: Error) => !cancelled && setError(e.message))
      .finally(() => !cancelled && setLoading(false));
    return () => {
      cancelled = true;
    };
  }, [params, categoryId]);

  const update = (key: string, value: string | undefined) => {
    const next = new URLSearchParams(params);
    if (value === undefined || value === '') next.delete(key);
    else next.set(key, value);
    setParams(next, { replace: true });
  };

  const submitSearch = (e: React.FormEvent) => {
    e.preventDefault();
    update('q', search.trim());
  };

  const tab = (id?: number) =>
    `whitespace-nowrap rounded-full px-4 py-2 text-sm font-medium ${
      categoryId === id ? 'bg-navy text-cream' : 'bg-white text-navy ring-1 ring-navy/20 hover:bg-cream-dark'
    }`;

  return (
    <div>
      <PageHeading title={category ? categoryName : t('All drinks')}>
        {t('Delivered to your door in a two-hour window. Prices include VAT.')}
      </PageHeading>

      <nav aria-label={t('Categories')} className="-mx-4 mb-6 overflow-x-auto px-4 pb-2">
        <ul className="flex gap-2">
          <li>
            <button className={tab(undefined)} aria-pressed={categoryId === undefined} onClick={() => update('category', undefined)}>
              {t('All')}
            </button>
          </li>
          {categories.map((c) => (
            <li key={c.id}>
              <button className={tab(c.id)} aria-pressed={categoryId === c.id} onClick={() => update('category', String(c.id))}>
                {pick(c.name, c.nameSv)}
              </button>
            </li>
          ))}
        </ul>
      </nav>

      <div className="grid gap-8 lg:grid-cols-[16rem_1fr]">
        <aside aria-label={t('Filters')} className="space-y-5">
          <form role="search" onSubmit={submitSearch}>
            <label htmlFor="search" className="block text-sm font-medium text-slate-800">
              {t('Search')}
            </label>
            <div className="mt-1 flex gap-2">
              <input
                id="search"
                type="search"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder={t('e.g. gin, porter')}
                maxLength={100}
                className={`${inputClass} mt-0`}
              />
              <button type="submit" className="rounded-md bg-navy px-3 text-sm font-medium text-cream hover:bg-navy-light">
                {t('Go')}
              </button>
            </div>
          </form>

          <button
            type="button"
            className="w-full rounded-md border border-navy/30 bg-white px-4 py-2 text-sm font-medium text-navy lg:hidden"
            aria-expanded={showFilters}
            aria-controls="more-filters"
            onClick={() => setShowFilters((s) => !s)}
          >
            {showFilters ? t('Hide filters') : t('Filters and sorting')}
          </button>

          <div id="more-filters" className={`space-y-5 ${showFilters ? '' : 'hidden'} lg:block`}>
          <fieldset>
            <legend className="text-sm font-medium text-slate-800">{t('Price (kr)')}</legend>
            <div className="mt-1 flex items-center gap-2">
              <input aria-label={t('Minimum price')} type="number" min={0} inputMode="numeric" placeholder={t('Min')} className={`${inputClass} mt-0`}
                defaultValue={params.get('minPrice') ?? ''} onBlur={(e) => update('minPrice', e.target.value)} />
              <span aria-hidden="true">–</span>
              <input aria-label={t('Maximum price')} type="number" min={0} inputMode="numeric" placeholder={t('Max')} className={`${inputClass} mt-0`}
                defaultValue={params.get('maxPrice') ?? ''} onBlur={(e) => update('maxPrice', e.target.value)} />
            </div>
          </fieldset>

          <fieldset>
            <legend className="text-sm font-medium text-slate-800">{t('Alcohol (% ABV)')}</legend>
            <div className="mt-1 flex items-center gap-2">
              <input aria-label={t('Minimum alcohol percent')} type="number" min={0} max={100} step={0.5} placeholder={t('Min')} className={`${inputClass} mt-0`}
                defaultValue={params.get('minAbv') ?? ''} onBlur={(e) => update('minAbv', e.target.value)} />
              <span aria-hidden="true">–</span>
              <input aria-label={t('Maximum alcohol percent')} type="number" min={0} max={100} step={0.5} placeholder={t('Max')} className={`${inputClass} mt-0`}
                defaultValue={params.get('maxAbv') ?? ''} onBlur={(e) => update('maxAbv', e.target.value)} />
            </div>
          </fieldset>

          <label className="flex items-center gap-2 text-sm text-slate-800">
            <input type="checkbox" className="h-4 w-4 accent-navy" checked={params.get('inStock') === '1'}
              onChange={(e) => update('inStock', e.target.checked ? '1' : undefined)} />
            {t('In stock only')}
          </label>

          <div>
            <label htmlFor="sort" className="block text-sm font-medium text-slate-800">
              {t('Sort by')}
            </label>
            <select id="sort" className={inputClass} value={params.get('sort') ?? 'name'} onChange={(e) => update('sort', e.target.value)}>
              {SORTS.map((s) => (
                <option key={s.value} value={s.value}>
                  {t(s.label)}
                </option>
              ))}
            </select>
          </div>
          </div>
        </aside>

        <section aria-live="polite" aria-busy={loading}>
          {loading ? (
            <Loading what={t('Loading drinks')} />
          ) : error ? (
            <p className="text-red-700">{t('Could not load drinks: {error}', { error })}</p>
          ) : products.length === 0 ? (
            <p className="text-slate-700">{t('No drinks match these filters. Try removing one.')}</p>
          ) : (
            <>
              <p className="mb-4 text-sm text-slate-700">
                {products.length === 1 ? t('1 drink') : t('{n} drinks', { n: products.length })}
              </p>
              <div className="grid gap-6 sm:grid-cols-2 xl:grid-cols-3">
                {products.map((p, i) => (
                  <ProductCard key={p.id} product={p} priority={i < 3} />
                ))}
              </div>
            </>
          )}
        </section>
      </div>
    </div>
  );
};

export default Products;
