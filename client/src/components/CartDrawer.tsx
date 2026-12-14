import React, { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { api, formatPrice } from '../api';
import { useCart } from '../CartContext';
import { t } from '../i18n';
import { ErrorBox, primaryButton, textLink } from './ui';

interface CartDrawerProps {
  open: boolean;
  onClose: () => void;
}

const CartDrawer: React.FC<CartDrawerProps> = ({ open, onClose }) => {
  const { items, itemCount, loading, error, refreshCart, syncCartItems } = useCart();
  const panelRef = useRef<HTMLElement>(null);
  const closeButtonRef = useRef<HTMLButtonElement>(null);
  const [removingId, setRemovingId] = useState<number | null>(null);
  const [removeError, setRemoveError] = useState('');

  useEffect(() => {
    if (!open) return;

    const previousFocus = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    closeButtonRef.current?.focus();

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        onClose();
        return;
      }

      if (event.key !== 'Tab') return;
      const focusable = panelRef.current?.querySelectorAll<HTMLElement>(
        'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])',
      );
      const first = focusable?.[0];
      const last = focusable?.[focusable.length - 1];

      if (!first || !last) {
        event.preventDefault();
        panelRef.current?.focus();
      } else if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };

    document.addEventListener('keydown', handleKeyDown);
    return () => {
      document.removeEventListener('keydown', handleKeyDown);
      document.body.style.overflow = previousOverflow;
      if (previousFocus?.isConnected) previousFocus.focus();
    };
  }, [open, onClose]);

  if (!open) return null;

  const cartItems = items ?? [];
  const subtotal = cartItems.reduce((sum, item) => sum + item.product.price * item.quantity, 0);
  const hasProblems = cartItems.some((item) => item.product.stock < item.quantity || !item.product.isActive);
  const countLabel =
    itemCount === 1 ? t('Cart, {n} item', { n: itemCount }) : t('Cart, {n} items', { n: itemCount });

  const removeItem = async (itemId: number) => {
    setRemovingId(itemId);
    setRemoveError('');
    try {
      await api.removeCartItem(itemId);
      syncCartItems(cartItems.filter((item) => item.id !== itemId));
      await refreshCart();
    } catch (e) {
      setRemoveError(e instanceof Error ? e.message : String(e));
    } finally {
      setRemovingId(null);
    }
  };

  return (
    <div className="fixed inset-0 z-50">
      <button
        type="button"
        aria-label={t('Close cart')}
        onClick={onClose}
        className="absolute inset-0 h-full w-full animate-[cart-backdrop-enter_180ms_ease-out] bg-black/50"
      />
      <aside
        id="cart-drawer"
        ref={panelRef}
        role="dialog"
        aria-modal="true"
        aria-labelledby="cart-drawer-title"
        tabIndex={-1}
        className="absolute inset-y-0 right-0 flex h-full w-full max-w-md animate-[cart-drawer-enter_250ms_ease-out] flex-col bg-cream shadow-2xl"
      >
        <header className="flex items-start justify-between border-b border-cream-dark px-5 py-4">
          <div>
            <h2 id="cart-drawer-title" className="font-serif text-xl font-bold text-navy">
              {t('Your cart')}
            </h2>
            <p className="mt-1 text-sm text-slate-700">{countLabel}</p>
          </div>
          <div className="flex items-center gap-3">
            {cartItems.length > 0 && (
              <Link to="/cart" onClick={onClose} className={`${textLink} whitespace-nowrap text-sm`}>
                {t('Edit cart')}
              </Link>
            )}
            <button
              ref={closeButtonRef}
              type="button"
              onClick={onClose}
              aria-label={t('Close cart')}
              className="rounded-md p-2 text-navy hover:bg-cream-dark"
            >
              <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2">
                <path d="m6 6 12 12M18 6 6 18" />
              </svg>
            </button>
          </div>
        </header>

        <div className="min-h-0 flex-1 overflow-y-auto p-5">
          {removeError && <ErrorBox message={removeError} />}
          {error ? (
            <ErrorBox message={t('Could not load cart: {error}', { error })} />
          ) : loading && !items ? (
            <p role="status" className="text-sm text-slate-700">{t('Loading your cart')}…</p>
          ) : cartItems.length === 0 ? (
            <div className="py-8 text-center">
              <p className="text-slate-700">{t('Your cart is empty.')}</p>
              <Link to="/products" onClick={onClose} className={`${textLink} mt-4 inline-block`}>
                {t('Keep shopping')}
              </Link>
            </div>
          ) : (
            <ul className="divide-y divide-cream-dark">
              {cartItems.map((item) => (
                <li key={item.id} className="flex gap-3 py-4 first:pt-0">
                  <img
                    src={item.product.imageUrl}
                    alt={item.product.name}
                    width={56}
                    height={72}
                    className="h-[4.5rem] w-14 rounded bg-cream-dark object-cover"
                  />
                  <div className="min-w-0 flex-1">
                    <Link
                      to={`/products/${item.productId}`}
                      onClick={onClose}
                      className="font-serif font-bold text-navy hover:underline"
                    >
                      {item.product.name}
                    </Link>
                    <p className="mt-1 text-sm text-slate-700">
                      {item.quantity} × {formatPrice(item.product.price)}
                    </p>
                  </div>
                  <span className="shrink-0 text-sm font-semibold text-navy">
                    {formatPrice(item.product.price * item.quantity)}
                  </span>
                  <button
                    type="button"
                    onClick={() => removeItem(item.id)}
                    disabled={removingId !== null}
                    aria-label={t('Remove {name} from cart', { name: item.product.name })}
                    title={t('Remove {name} from cart', { name: item.product.name })}
                    className="shrink-0 rounded-md p-2 text-wine hover:bg-red-50 disabled:cursor-wait disabled:opacity-50"
                  >
                    <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
                      <path d="M4 7h16M10 11v6m4-6v6M5 7l1 14h12l1-14M9 7V4h6v3" />
                    </svg>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </div>

        {cartItems.length > 0 && (
          <footer className="space-y-3 border-t border-cream-dark p-5">
            <div className="flex justify-between text-lg">
              <span>{t('Subtotal')}</span>
              <span className="font-bold text-navy">{formatPrice(subtotal)}</span>
            </div>
            <p className="text-sm text-slate-700">
              {t('Discounts and the delivery fee for your area are added at checkout.')}
            </p>
            {hasProblems && (
              <p className="text-sm font-medium text-wine">{t('Fix the items marked above to continue.')}</p>
            )}
            <div className="grid gap-2">
              {!hasProblems && (
                <Link to="/checkout" onClick={onClose} className={`${primaryButton} w-full`}>
                  {t('Go to checkout')}
                </Link>
              )}
            </div>
          </footer>
        )}
      </aside>
    </div>
  );
};

export default CartDrawer;
