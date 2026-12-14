import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api, CartItem, formatPrice } from '../api';
import { useCart } from '../CartContext';
import { productAlt } from '../components/ProductCard';
import { card, EmptyState, ErrorBox, Loading, PageHeading, primaryButton, textLink } from '../components/ui';
import { t } from '../i18n';
import { usePageMeta } from '../site';

// The shopping cart page (/cart): change quantities, remove drinks, then go to checkout.
const Cart: React.FC = () => {
  usePageMeta({ title: t('Your cart'), description: t('Your Bacchus Shipping shopping cart.'), noindex: true });
  const { syncCartItems } = useCart();
  // null = still loading.
  const [items, setItems] = useState<CartItem[] | null>(null);
  const [error, setError] = useState('');

  // Loads the cart from the server. Kept in a function because it is called again after every change.
  const load = useCallback(() => {
    api
      .getCart()
      .then((cartItems) => {
        setItems(cartItems);
        syncCartItems(cartItems);
      })
      .catch((e: Error) => setError(e.message));
  }, [syncCartItems]);

  // Load once when the page opens.
  useEffect(load, [load]);

  // Runs a change (new quantity, remove), shows any error, then reloads the cart so the page matches the server.
  const run = async (action: () => Promise<void>) => {
    setError('');
    try {
      await action();
    } catch (e) {
      setError((e as Error).message);
    }
    load();
  };

  if (!items) return error ? <ErrorBox message={error} /> : <Loading what={t('Loading your cart')} />;

  // reduce adds up price × quantity for every line, starting from 0.
  const subtotal = items.reduce((sum, item) => sum + item.product.price * item.quantity, 0);
  // Lines that can't be bought as they are (not enough stock, or the product was hidden).
  const problems = items.filter((i) => i.product.stock < i.quantity || !i.product.isActive);

  return (
    <div>
      <PageHeading title={t('Your cart')} />
      <div className="mb-4">
        <ErrorBox message={error} />
      </div>
      {items.length === 0 ? (
        <EmptyState text={t('Your cart is empty.')} linkText={t('Browse all drinks')} to="/products" />
      ) : (
        <div className="grid gap-8 lg:grid-cols-[1fr_20rem]">
          <ul className={`${card} divide-y divide-cream-dark`}>
            {items.map((item) => (
              <li key={item.id} className="flex flex-wrap items-center gap-4 p-4">
                <img src={item.product.imageUrl} alt={productAlt(item.product)} width={60} height={80} className="h-20 w-15 rounded bg-cream-dark object-cover" />
                <div className="min-w-[10rem] flex-1">
                  <Link to={`/products/${item.productId}`} className="font-serif font-bold text-navy hover:underline">
                    {item.product.name}
                  </Link>
                  <p className="text-sm text-slate-700">{t('{price} each', { price: formatPrice(item.product.price) })}</p>
                  {item.product.stock < item.quantity && (
                    <p className="text-sm font-medium text-wine">
                      {item.product.stock === 0 ? t('Out of stock: please remove it.') : t('Only {n} left.', { n: item.product.stock })}
                    </p>
                  )}
                </div>
                <label className="sr-only" htmlFor={`qty-${item.id}`}>
                  {t('Quantity of {name}', { name: item.product.name })}
                </label>
                <select
                  id={`qty-${item.id}`}
                  value={item.quantity}
                  onChange={(e) => run(() => api.updateCartItem(item.id, Number(e.target.value)))}
                  className="rounded-md border border-slate-400 bg-white px-2 py-1"
                >
                  {/* The choices 1, 2, 3, ... up to the stock (at most 24), but never fewer than the current quantity. */}
                  {Array.from({ length: Math.max(Math.min(item.product.stock, 24), item.quantity) }, (_, i) => i + 1).map((n) => (
                    <option key={n} value={n}>
                      {n}
                    </option>
                  ))}
                </select>
                <span className="w-24 text-right font-semibold">{formatPrice(item.product.price * item.quantity)}</span>
                <button
                  type="button"
                  onClick={() => run(() => api.removeCartItem(item.id))}
                  aria-label={t('Remove {name} from cart', { name: item.product.name })}
                  title={t('Remove {name} from cart', { name: item.product.name })}
                  className="shrink-0 rounded-md p-2 text-wine hover:bg-red-50"
                >
                  <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                    <path d="M4 7h16M10 11v6m4-6v6M5 7l1 14h12l1-14M9 7V4h6v3" />
                  </svg>
                </button>
              </li>
            ))}
          </ul>

          {/* The summary box next to the list (under it on small screens). */}
          <aside className={`${card} h-fit space-y-4 p-6`}>
            <div className="flex justify-between text-lg">
              <span>{t('Subtotal')}</span>
              <span className="font-bold">{formatPrice(subtotal)}</span>
            </div>
            <p className="text-sm text-slate-700">{t('Discounts and the delivery fee for your area are added at checkout.')}</p>
            {problems.length > 0 ? (
              <p className="text-sm font-medium text-wine">{t('Fix the items marked above to continue.')}</p>
            ) : (
              <Link to="/checkout" className={`${primaryButton} w-full`}>
                {t('Go to checkout')}
              </Link>
            )}
            <Link to="/products" className={`${textLink} block text-center text-sm`}>
              {t('Keep shopping')}
            </Link>
          </aside>
        </div>
      )}
    </div>
  );
};

export default Cart;
