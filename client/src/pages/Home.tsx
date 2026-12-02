import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api, Campaign, Category, Product } from '../api';
import ProductCard from '../components/ProductCard';
import { card, goldButton, Loading, textLink } from '../components/ui';
import { pick, t } from '../i18n';
import { usePageMeta } from '../site';

// The shop's start page (/shop): a welcome banner, the current offer, the categories and a few featured drinks.

// The ids of the drinks shown under "Christmas favourites".
const FEATURED = [1003, 2006, 4005, 2003];

const Home: React.FC = () => {
  usePageMeta({
    title: t('Wine, beer and spirits delivered'),
    description: t(
      'Order wine, beer, cider and spirits online and get them delivered to your door in a two-hour window. Christmas offers now on.'
    ),
  });
  const [products, setProducts] = useState<Product[]>([]);
  const [categories, setCategories] = useState<Category[]>([]);
  const [campaigns, setCampaigns] = useState<Campaign[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  // Load products, categories and campaigns at the same time. Promise.all waits until all three
  // have answered, then gives their results in the same order: [products, categories, campaigns].
  useEffect(() => {
    Promise.all([api.getProducts(), api.getCategories(), api.getCampaigns()])
      .then(([p, c, k]) => {
        setProducts(p);
        setCategories(c);
        setCampaigns(k);
      })
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  // The campaigns that are on right now.
  const now = Date.now();
  const running = campaigns.filter((c) => new Date(c.startDate).getTime() <= now && now <= new Date(c.endDate).getTime());
  // Look up each featured id in the loaded products, and drop the ones that weren't found.
  // "(p): p is Product" tells TypeScript that after the filter no undefined values are left.
  const featured = FEATURED.map((id) => products.find((p) => p.id === id)).filter((p): p is Product => !!p);

  return (
    <div className="space-y-12">
      <section className="overflow-hidden rounded-xl bg-navy text-cream shadow-lg md:grid md:grid-cols-2">
        <div className="p-8 md:p-12">
          <p className="text-sm font-semibold uppercase tracking-widest text-gold">{t('Wines · Beers · Spirits')}</p>
          <h1 className="mt-2 font-serif text-4xl font-bold leading-tight text-cream">{t('From our cellar to your door')}</h1>
          <p className="mt-4 text-cream/90">
            {t('Pick your drinks, choose a two-hour delivery window, and our driver brings them round. We check ID on every delivery.')}
          </p>
          <Link to="/products" className={`${goldButton} mt-6`}>
            {t('Browse all drinks')}
          </Link>
        </div>
        {/* <picture> lets the browser pick the smaller WebP image if it supports it, otherwise the JPG. */}
        <picture>
          <source type="image/webp" srcSet="/images/storefront-800.webp" />
          <img
            src="/images/storefront-800.jpg"
            alt={t('The Bacchus Shipping shop window glowing on a snowy evening')}
            width={800}
            height={447}
            className="h-full max-h-80 w-full object-cover md:max-h-none"
            style={{ objectPosition: '70% 50%' }}
          />
        </picture>
      </section>

      {/* The first running offer, if there is one. */}
      {running.length > 0 && (
        <section aria-labelledby="offers" className={`${card} flex flex-col gap-2 border-gold p-6 sm:flex-row sm:items-center sm:justify-between`}>
          <div>
            <h2 id="offers" className="font-serif text-xl font-bold text-wine">
              {t('{name}: {discount}% off', { name: pick(running[0].name, running[0].nameSv), discount: running[0].discount })}
            </h2>
            <p className="text-slate-700">
              {pick(running[0].description, running[0].descriptionSv)} {t('Applied automatically at checkout.')}
            </p>
          </div>
          <Link to="/campaigns" className={textLink}>
            {t('All offers')}
          </Link>
        </section>
      )}

      <section aria-labelledby="categories">
        <h2 id="categories" className="mb-4 font-serif text-2xl font-bold text-navy">
          {t('Shop by category')}
        </h2>
        <ul className="grid grid-cols-2 gap-3 sm:grid-cols-5">
          {categories.map((c) => (
            <li key={c.id}>
              {/* Opens the drinks list already filtered to this category. */}
              <Link
                to={`/products?category=${c.id}`}
                className="block rounded-lg border border-cream-dark bg-white px-4 py-5 text-center font-serif text-lg font-semibold text-navy shadow-sm hover:border-gold hover:bg-cream-dark"
              >
                {pick(c.name, c.nameSv)}
              </Link>
            </li>
          ))}
        </ul>
      </section>

      <section aria-labelledby="featured">
        <h2 id="featured" className="mb-4 font-serif text-2xl font-bold text-navy">
          {t('Christmas favourites')}
        </h2>
        {loading ? (
          <Loading what={t('Loading drinks')} />
        ) : error ? (
          <p className="text-red-700">{t('Could not load drinks: {error}', { error })}</p>
        ) : (
          <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-4">
            {featured.map((p) => (
              <ProductCard key={p.id} product={p} />
            ))}
          </div>
        )}
      </section>
    </div>
  );
};

export default Home;
