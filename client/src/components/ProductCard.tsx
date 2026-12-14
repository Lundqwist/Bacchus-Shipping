import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { api, formatPrice, Product } from '../api';
import { useAuth } from '../auth';
import { useCart } from '../CartContext';
import { locale, pick, t } from '../i18n';
import { card } from './ui';

// The product "card" in the drink lists, plus small helpers the product page uses too.

/** The image description read by screen readers, e.g. "Gin, 700 ml, 41.5% alcohol". */
export const productAlt = (p: Product) =>
  p.alcoholPercent > 0
    ? t('{name}, {ml} ml, {abv}% alcohol', { name: p.name, ml: p.volumeMl, abv: abv(p.alcoholPercent) })
    : t('{name}, {ml} ml, alcohol-free', { name: p.name, ml: p.volumeMl });

/** 13.5 in English, 13,5 in Swedish. */
export const abv = (value: number) => value.toLocaleString(locale());

/** The product's category name in the current language (empty if the category wasn't loaded). */
export const categoryName = (p: Product) => (p.category ? pick(p.category.name, p.category.nameSv) : '');

/** "Out of stock" in red, "Only 3 left" in amber (under 10), or "In stock" in green. */
export const StockNote: React.FC<{ stock: number }> = ({ stock }) =>
  stock === 0 ? (
    <span className="text-sm font-medium text-wine">{t('Out of stock')}</span>
  ) : stock < 10 ? (
    <span className="text-sm text-amber-800">{t('Only {n} left', { n: stock })}</span>
  ) : (
    <span className="text-sm text-green-800">{t('In stock')}</span>
  );

/** Product tile. The card itself is a link to the details page; "Add" is a small secondary action. */
const ProductCard: React.FC<{ product: Product; priority?: boolean }> = ({ product, priority = false }) => {
  const { user } = useAuth();
  const { refreshCart } = useCart();
  const navigate = useNavigate();
  // What the "Add" button is doing: nothing, sending, just added (shows a tick), or failed.
  const [status, setStatus] = useState<'idle' | 'adding' | 'added' | 'error'>('idle');
  const [error, setError] = useState('');

  const addToCart = async () => {
    // Only logged-in customers have a cart: send others to the login page, then back to this product.
    if (!user) {
      navigate(`/login?next=${encodeURIComponent(`/products/${product.id}`)}`);
      return;
    }
    setStatus('adding');
    try {
      await api.addToCart(product.id);
      await refreshCart();
      setStatus('added');
      // Show "Added ✓" for 1.5 seconds (1500 milliseconds), then go back to "Add".
      setTimeout(() => setStatus('idle'), 1500);
    } catch (e) {
      setError((e as Error).message);
      setStatus('error');
    }
  };

  return (
    <article className={`${card} flex flex-col overflow-hidden transition hover:shadow-md`}>
      <Link to={`/products/${product.id}`} className="group block focus:outline-none focus-visible:ring-4 focus-visible:ring-gold">
        {/* loading="lazy" waits with downloading the picture until it is about to scroll into view.
            "priority" cards (the first ones on the page) load straight away. */}
        <img
          src={product.imageUrl}
          alt={productAlt(product)}
          width={300}
          height={400}
          loading={priority ? 'eager' : 'lazy'}
          decoding="async"
          className="aspect-[3/4] w-full bg-cream-dark object-cover"
        />
        <div className="p-4 pb-0">
          <p className="text-xs font-semibold uppercase tracking-wide text-gold-dark">{categoryName(product)}</p>
          <h3 className="font-serif text-lg font-bold text-navy group-hover:underline">{product.name}</h3>
          <p className="mt-1 text-sm text-slate-700">
            {product.volumeMl} ml · {product.alcoholPercent > 0 ? `${abv(product.alcoholPercent)}%` : t('Alcohol-free')}
          </p>
        </div>
      </Link>
      <div className="mt-auto flex items-center justify-between gap-2 p-4">
        <div>
          <p className="text-lg font-bold text-navy">{formatPrice(product.price)}</p>
          <StockNote stock={product.stock} />
        </div>
        <button
          onClick={addToCart}
          disabled={status === 'adding' || product.stock === 0}
          aria-label={t('Add {name} to cart', { name: product.name })}
          className="rounded-md border border-navy/30 bg-white px-3 py-2 text-sm font-medium text-navy hover:bg-cream-dark disabled:cursor-not-allowed disabled:opacity-60"
        >
          {status === 'added' ? t('Added ✓') : status === 'adding' ? t('Adding…') : t('Add')}
        </button>
      </div>
      {status === 'error' && (
        <p role="alert" className="px-4 pb-4 text-sm text-red-700">
          {error}
        </p>
      )}
    </article>
  );
};

export default ProductCard;
