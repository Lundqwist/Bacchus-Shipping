import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import { t } from '../i18n';
import { storage } from '../site';

// The bar at the bottom of the page that explains which cookies the site uses.

// Where we remember (in localStorage) that the visitor has clicked OK.
const KEY = 'bacchus.cookieNotice';

/**
 * We only use strictly necessary storage (the sign-in cookie, the age confirmation and the chosen language),
 * which needs no consent under GDPR/ePrivacy. This notice just tells visitors so, once.
 */
const CookieNotice: React.FC = () => {
  // Show the notice unless it was seen before. The function form "() => ..." only runs once, at the start.
  const [visible, setVisible] = useState(() => storage.get(KEY) !== 'seen');
  // Returning null draws nothing.
  if (!visible) return null;

  // The OK button: remember the click and hide the notice.
  const dismiss = () => {
    storage.set(KEY, 'seen');
    setVisible(false);
  };

  // role and aria-label help screen readers announce what this area is.
  // "fixed inset-x-0 bottom-0" (Tailwind) pins the bar to the bottom of the screen.
  return (
    <div
      role="region"
      aria-label={t('Cookie notice')}
      className="fixed inset-x-0 bottom-0 z-40 border-t-2 border-gold bg-navy px-4 py-3 text-sm text-cream shadow-2xl"
    >
      <div className="mx-auto flex max-w-6xl flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <p>
          {t('We only use what the shop needs to work: one cookie that keeps you signed in, and notes in your browser that you confirmed your age and which language you chose. No tracking or advertising cookies.')}{' '}
          <Link to="/privacy" className="underline decoration-gold underline-offset-2 hover:text-gold-light">
            {t('Privacy policy')}
          </Link>
        </p>
        <button
          onClick={dismiss}
          className="shrink-0 rounded-md bg-gold px-4 py-2 font-semibold text-navy hover:bg-gold-light focus:outline-none focus-visible:ring-4 focus-visible:ring-cream"
        >
          OK
        </button>
      </div>
    </div>
  );
};

export default CookieNotice;
