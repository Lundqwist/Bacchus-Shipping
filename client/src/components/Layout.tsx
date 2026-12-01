import React, { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth';
import CookieNotice from './CookieNotice';
import { RoleBadge } from './ui';

const navClass = ({ isActive }: { isActive: boolean }) =>
  `block rounded-md px-3 py-2 text-sm font-medium ${
    isActive ? 'bg-gold text-navy' : 'text-cream hover:bg-navy-light hover:text-gold-light'
  }`;

const Layout: React.FC = () => {
  const { user, loading, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [menuOpen, setMenuOpen] = useState(false);

  // Close the phone menu when the page changes.
  useEffect(() => {
    setMenuOpen(false);
  }, [location.pathname]);

  const handleLogout = async () => {
    await logout();
    navigate('/shop');
  };

  const links = (
    <>
      <NavLink to="/shop" end className={navClass}>
        Home
      </NavLink>
      <NavLink to="/products" className={navClass}>
        Drinks
      </NavLink>
      <NavLink to="/campaigns" className={navClass}>
        Offers
      </NavLink>
      {user && (
        <>
          <NavLink to="/cart" className={navClass}>
            Cart
          </NavLink>
          <NavLink to="/orders" className={navClass}>
            My orders
          </NavLink>
        </>
      )}
      {(user?.role === 'Distributor' || user?.role === 'Admin') && (
        <NavLink to="/staff" className={navClass}>
          Staff
        </NavLink>
      )}
      {user?.role === 'Driver' && (
        <NavLink to="/driver" className={navClass}>
          Deliveries
        </NavLink>
      )}
      {user?.role === 'Admin' && (
        <NavLink to="/admin" className={navClass}>
          Admin
        </NavLink>
      )}
    </>
  );

  const account = loading ? null : user ? (
    <>
      <NavLink to="/profile" className={navClass}>
        <span className="inline-flex items-center gap-2">
          {user.username} <RoleBadge role={user.role} />
        </span>
      </NavLink>
      <button onClick={handleLogout} className="block w-full rounded-md px-3 py-2 text-left text-sm font-medium text-cream hover:bg-navy-light hover:text-gold-light">
        Log out
      </button>
    </>
  ) : (
    <>
      <NavLink to="/login" className={navClass}>
        Log in
      </NavLink>
      <NavLink to="/register" className={navClass}>
        Register
      </NavLink>
    </>
  );

  return (
    <div className="flex min-h-screen flex-col text-slate-900">
      {/* The shop interior behind every page, under a cream veil so text stays readable (index.css). */}
      <div className="site-backdrop" aria-hidden="true" />
      <a href="#main" className="sr-only focus:not-sr-only focus:absolute focus:left-2 focus:top-2 focus:z-50 focus:rounded focus:bg-gold focus:px-3 focus:py-2 focus:text-navy">
        Skip to content
      </a>
      <header className="bg-navy shadow">
        <nav className="mx-auto flex h-16 max-w-6xl items-center gap-2 px-4" aria-label="Main">
          <Link to="/" className="mr-4 flex items-center gap-2 font-serif text-xl font-bold text-gold" title="Back to the shop front">
            <img src="/favicon.svg" alt="" width="32" height="32" />
            Bacchus Shipping
          </Link>
          <div className="hidden flex-1 items-center gap-1 lg:flex">{links}</div>
          <div className="ml-auto hidden items-center gap-1 lg:flex">{account}</div>
          <button
            className="ml-auto rounded-md px-3 py-2 text-cream hover:bg-navy-light lg:hidden"
            aria-expanded={menuOpen}
            aria-controls="mobile-menu"
            onClick={() => setMenuOpen((open) => !open)}
          >
            <span className="sr-only">{menuOpen ? 'Close menu' : 'Open menu'}</span>
            <svg width="24" height="24" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2">
              {menuOpen ? <path d="M6 6l12 12M18 6L6 18" /> : <path d="M4 7h16M4 12h16M4 17h16" />}
            </svg>
          </button>
        </nav>
        {menuOpen && (
          <div id="mobile-menu" className="space-y-1 border-t border-navy-light px-4 pb-4 pt-2 lg:hidden">
            {links}
            <div className="border-t border-navy-light pt-2">{account}</div>
          </div>
        )}
      </header>

      <main id="main" className="mx-auto w-full max-w-6xl flex-1 px-4 py-8">
        <Outlet />
      </main>

      <footer className="bg-navy-dark text-cream">
        <div className="mx-auto flex max-w-6xl flex-col gap-4 px-4 py-8 text-sm sm:flex-row sm:items-center sm:justify-between">
          <p>
            &copy; {new Date().getFullYear()} Bacchus Shipping. Drink responsibly; we only sell to adults of legal drinking age.
          </p>
          <ul className="flex flex-wrap gap-4">
            <li>
              <Link to="/privacy" className="underline decoration-gold underline-offset-2 hover:text-gold-light">
                Privacy policy
              </Link>
            </li>
            <li>
              <Link to="/terms" className="underline decoration-gold underline-offset-2 hover:text-gold-light">
                Terms
              </Link>
            </li>
            <li>
              <Link to="/campaigns" className="underline decoration-gold underline-offset-2 hover:text-gold-light">
                Offers
              </Link>
            </li>
          </ul>
        </div>
      </footer>
      <CookieNotice />
    </div>
  );
};

export default Layout;
