import React, { useCallback, useEffect, useRef, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth';
import { useCart } from '../CartContext';
import { LanguageButton, t } from '../i18n';
import CartDrawer from './CartDrawer';
import CookieNotice from './CookieNotice';
import SchoolProjectBanner from './SchoolProjectBanner';
import SocialMediaLinks from './SocialMediaLinks';
import { primaryButton, RoleBadge, secondaryButton } from './ui';

// The frame around every page except the landing page: the top bar with the menu,
// the background picture, the bright content panel, the footer and the cookie notice.

// The CSS classes for a menu link. NavLink calls this with isActive = true for the page we are on,
// which then gets a gold background.
const navClass = ({ isActive }: { isActive: boolean }) =>
  `block rounded-md px-3 py-2 text-sm font-medium ${
    isActive ? 'bg-gold text-navy' : 'text-cream hover:bg-navy-light hover:text-gold-light'
  }`;

const Layout: React.FC = () => {
  const { user, loading, logout } = useAuth();
  const { itemCount, error: cartError, refreshCart } = useCart();
  // navigate('/shop') sends the browser to another page from code.
  const navigate = useNavigate();
  const location = useLocation();
  // Is the phone menu open?
  const [menuOpen, setMenuOpen] = useState(false);
  const [cartOpen, setCartOpen] = useState(false);
  const [logoutMessage, setLogoutMessage] = useState<string | null>(null);
  const logoutDialogRef = useRef<HTMLDialogElement>(null);

  // Close the phone menu when the page changes.
  useEffect(() => {
    setMenuOpen(false);
  }, [location.pathname]);

  useEffect(() => {
    if (logoutMessage && !logoutDialogRef.current?.open) {
      logoutDialogRef.current?.showModal();
    }
  }, [logoutMessage]);

  const openCart = useCallback(() => {
    setMenuOpen(false);
    setCartOpen(true);
    void refreshCart();
  }, [refreshCart]);

  const closeCart = useCallback(() => setCartOpen(false), []);

  const finishLogout = async () => {
    if (logoutDialogRef.current?.open) logoutDialogRef.current.close();
    await logout();
    navigate('/shop');
  };

  const handleLogout = async () => {
    if (user?.role === 'Customer') {
      const currentItemCount = await refreshCart();
      if (currentItemCount === null) {
        setLogoutMessage(t('Could not verify your basket. Log out anyway?'));
        return;
      } else if (currentItemCount > 0) {
        setLogoutMessage(
          currentItemCount === 1
            ? t('Your basket has {n} item. It will still be there when you sign back in. Log out anyway?', {
                n: currentItemCount,
              })
            : t('Your basket has {n} items. They will still be here when you sign back in. Log out anyway?', {
                n: currentItemCount,
              }),
        );
        return;
      }
    }

    await finishLogout();
  };

  // The menu links, kept in a variable because they are drawn twice: in the wide bar and in the phone menu.
  // <>...</> is a "fragment": it groups elements without adding an extra element to the page.
  const links = (
    <>
      {/* "end" means: only active on exactly /shop, not on pages below it. */}
      <NavLink to="/shop" end className={navClass}>
        {t('Home')}
      </NavLink>
      <NavLink to="/products" className={navClass}>
        {t('Drinks')}
      </NavLink>
      <NavLink to="/campaigns" className={navClass}>
        {t('Offers')}
      </NavLink>
      {/* Work pages, depending on the user's role. "user?.role" is undefined when nobody is logged in. */}
      {(user?.role === 'Distributor' || user?.role === 'Admin') && (
        <NavLink to="/staff" className={navClass}>
          {t('Staff')}
        </NavLink>
      )}
      {user?.role === 'Driver' && (
        <NavLink to="/driver" className={navClass}>
          {t('Deliveries')}
        </NavLink>
      )}
      {user?.role === 'Admin' && (
        <NavLink to="/admin" className={navClass}>
          {t('Admin')}
        </NavLink>
      )}
    </>
  );

  // The right-hand part of the bar: nothing while loading, the user's name and "Log out" when logged in,
  // or "Log in" and "Register" otherwise. (Two "? :" choices in a row.)
  const account = loading ? null : user ? (
    <>
      <NavLink to="/profile" className={navClass}>
        <span className="inline-flex items-center gap-2">
          {user.username} <RoleBadge role={user.role} />
        </span>
      </NavLink>
      <button onClick={handleLogout} className="block w-full rounded-md px-3 py-2 text-left text-sm font-medium text-cream hover:bg-navy-light hover:text-gold-light">
        {t('Log out')}
      </button>
    </>
  ) : (
    <>
      <NavLink to="/login" className={navClass}>
        {t('Log in')}
      </NavLink>
      <NavLink to="/register" className={navClass}>
        {t('Register')}
      </NavLink>
    </>
  );

  const cartButton = (className: string) => {
    if (!user) return null;
    const label =
      itemCount === 1
        ? t('Cart, {n} item', { n: itemCount })
        : itemCount > 1
          ? t('Cart, {n} items', { n: itemCount })
          : t('Cart');

    return (
      <button
        type="button"
        onClick={openCart}
        aria-label={label}
        aria-haspopup="dialog"
        aria-expanded={cartOpen}
        aria-controls={cartOpen ? 'cart-drawer' : undefined}
        className={`inline-flex items-center gap-2 rounded-md px-3 py-2 text-cream hover:bg-navy-light hover:text-gold-light ${className}`}
      >
        <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
          <path d="M4 10h16l-1.5 9h-13L4 10Z" />
          <path d="m8 10 3-6m5 6-3-6M9 13v3m6-3v3" />
        </svg>
        {itemCount > 0 && (
          <span aria-hidden="true" className="min-w-5 rounded-full bg-gold px-1 text-center text-xs font-bold leading-5 text-navy">
            {itemCount}
          </span>
        )}
      </button>
    );
  };

  return (
    <div className="flex min-h-screen flex-col text-slate-900">
      {/* The shop interior behind every page, under a light veil (index.css). */}
      <div className="site-backdrop" aria-hidden="true" />
      {/* A "skip link" for keyboard users: hidden until it gets focus with Tab, then jumps past the menu. */}
      <a href="#main" className="sr-only focus:not-sr-only focus:absolute focus:left-2 focus:top-2 focus:z-50 focus:rounded focus:bg-gold focus:px-3 focus:py-2 focus:text-navy">
        {t('Skip to content')}
      </a>
      <SchoolProjectBanner />
      <header className="bg-navy shadow">
        <nav className="mx-auto flex h-16 max-w-6xl items-center gap-2 px-4" aria-label={t('Main')}>
          <Link to="/" reloadDocument className="mr-4 flex items-center gap-2 text-gold" title={t('Back to the shop front')}>
            <svg width="32" height="32" viewBox="0 0 40 40" aria-hidden="true">
              <defs>
                <clipPath id="main-nav-wineglass-bowl">
                  <path d="M16 8v9a4 4 0 0 0 8 0V8Z" />
                </clipPath>
              </defs>
              <circle cx="20" cy="20" r="18.5" fill="none" stroke="#d9a441" strokeWidth="1.5" />
              <g>
                <g clipPath="url(#main-nav-wineglass-bowl)">
                  <path d="M14 14.6h12v10H14z" fill="#7e1d35" />
                  <ellipse cx="20" cy="14.6" rx="4" ry="1" fill="#c94d60" />
                </g>
                <path d="M15 8v9a5 5 0 0 0 10 0V8" fill="none" stroke="#f3e6c8" strokeWidth="2" strokeLinecap="round" />
                <path d="M20 22v9M15 31h10" stroke="#f3e6c8" strokeWidth="2" strokeLinecap="round" />
              </g>
            </svg>
            <span className="flex flex-col">
              <span className="font-serif text-base font-bold leading-tight">Bacchus Shipping</span>
              <span className="text-[9px] font-medium uppercase leading-tight tracking-[0.12em] text-cream/75">
                Wines · Beers · Spirits
              </span>
            </span>
          </Link>
          {/* "hidden ... lg:flex": hidden on small screens, shown on large (lg) screens. */}
          <div className="hidden flex-1 items-center gap-1 lg:flex">{links}</div>
          <div className="ml-auto hidden items-center gap-1 lg:flex">
            {account}
            <LanguageButton className="ml-2" />
            {cartButton('ml-2')}
          </div>
          {/* Phones: the language button stays in the bar, next to the menu button. */}
          <LanguageButton className="lg:hidden" />
          {/* The "hamburger" menu button for phones. aria-expanded tells screen readers whether the menu is open. */}
          <button
            className="ml-2 rounded-md px-3 py-2 text-cream hover:bg-navy-light lg:hidden"
            aria-expanded={menuOpen}
            aria-controls="mobile-menu"
            onClick={() => setMenuOpen((open) => !open)}
          >
            <span className="sr-only">{menuOpen ? t('Close menu') : t('Open menu')}</span>
            <svg width="24" height="24" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2">
              {menuOpen ? <path d="M6 6l12 12M18 6L6 18" /> : <path d="M4 7h16M4 12h16M4 17h16" />}
            </svg>
          </button>
          {cartButton('ml-auto lg:hidden')}
        </nav>
        {menuOpen && (
          <div id="mobile-menu" className="space-y-1 border-t border-navy-light px-4 pb-4 pt-2 lg:hidden">
            {links}
            <div className="border-t border-navy-light pt-2">{account}</div>
          </div>
        )}
      </header>
      <CartDrawer open={cartOpen} onClose={closeCart} />
      <dialog
        ref={logoutDialogRef}
        aria-labelledby="logout-confirm-title"
        className="logout-confirm-dialog w-[calc(100%-2rem)] max-w-md rounded-xl border border-cream-dark bg-cream p-6 text-slate-900 shadow-2xl"
        onClose={() => setLogoutMessage(null)}
        onClick={(event) => {
          const bounds = event.currentTarget.getBoundingClientRect();
          const clickedInside =
            bounds.left <= event.clientX &&
            event.clientX <= bounds.right &&
            bounds.top <= event.clientY &&
            event.clientY <= bounds.bottom;
          if (!clickedInside) event.currentTarget.close();
        }}
      >
        <h2 id="logout-confirm-title" className="font-serif text-xl font-bold text-navy">
          {t('Before you log out')}
        </h2>
        {logoutMessage && <p className="mt-3 text-slate-700">{logoutMessage}</p>}
        <div className="mt-6 flex flex-wrap justify-end gap-3">
          <button type="button" className={secondaryButton} onClick={() => logoutDialogRef.current?.close()}>
            {t('Stay signed in')}
          </button>
          <button type="button" className={primaryButton} onClick={finishLogout}>
            {t('Log out anyway')}
          </button>
        </div>
      </dialog>
      {cartError && (
        <p role="alert" className="mx-auto w-full max-w-6xl px-4 pt-2 text-sm text-wine">
          {t('Could not load cart count: {error}', { error: cartError })}
        </p>
      )}

      {/* The content sits on a bright panel so text is never directly on the shop picture. */}
      <div className="w-full flex-1 px-2 py-4 sm:px-4 sm:py-8">
        <main id="main" className="content-panel mx-auto w-full max-w-6xl px-4 py-8 sm:px-8">
          {/* <Outlet /> is where React Router draws the current page (Home, Cart, ...). */}
          <Outlet />
        </main>
      </div>

      <footer className="bg-navy-dark text-cream">
        <div className="mx-auto flex max-w-6xl flex-col gap-4 px-4 py-8 text-sm sm:flex-row sm:items-center sm:justify-between">
          <p>
            &copy; {new Date().getFullYear()} Bacchus Shipping. {t('Drink responsibly; we only sell to adults of legal drinking age.')}
          </p>
          <ul className="flex flex-wrap gap-4">
            <li>
              <Link to="/privacy" className="underline decoration-gold underline-offset-2 hover:text-gold-light">
                {t('Privacy policy')}
              </Link>
            </li>
            <li>
              <Link to="/terms" className="underline decoration-gold underline-offset-2 hover:text-gold-light">
                {t('Terms')}
              </Link>
            </li>
            <li>
              <Link to="/campaigns" className="underline decoration-gold underline-offset-2 hover:text-gold-light">
                {t('Offers')}
              </Link>
            </li>
            <li>
              <SocialMediaLinks />
            </li>
          </ul>
        </div>
      </footer>
      <CookieNotice />
    </div>
  );
};

export default Layout;
