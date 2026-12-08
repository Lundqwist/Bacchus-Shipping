import React from 'react';
import { Link } from 'react-router-dom';
import { primaryButton, textLink } from '../components/ui';
import { t } from '../i18n';
import { usePageMeta } from '../site';

// The "page not found" (404) page, shown for any address the app doesn't know (see the "*" route in App.tsx).
const NotFound: React.FC = () => {
  usePageMeta({ title: t('Page not found'), description: t('This page does not exist at Bacchus Shipping.'), noindex: true });
  return (
    <div className="mx-auto max-w-xl py-12 text-center">
      <p className="font-serif text-7xl font-bold text-gold-dark">404</p>
      <h1 className="mt-2 font-serif text-3xl font-bold text-navy">{t('This bottle seems to be empty')}</h1>
      <p className="mt-3 text-slate-700">
        {t("We couldn't find the page you were looking for. It may have moved, or the link may be wrong.")}
      </p>
      <Link to="/products" className={`${primaryButton} mt-6`}>
        {t('Browse all drinks')}
      </Link>
      <p className="mt-4 text-sm">
        <Link to="/" reloadDocument className={textLink}>
          {t('Back to the shop front')}
        </Link>
      </p>
    </div>
  );
};

export default NotFound;
