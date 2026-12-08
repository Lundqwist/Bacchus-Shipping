import React, { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { card, primaryButton, secondaryButton, textLink } from '../components/ui';
import { t } from '../i18n';
import { confirmAge, safeNext, useMinimumAge, usePageMeta } from '../site';

// The "Are you old enough?" page shown before anyone can enter the shop (address: /age-check).
// Saying yes is remembered for 30 days (see site.ts); the real age checks are the date of birth
// at registration and the driver's ID check at the door.
const AgeGate: React.FC = () => {
  // noindex: search engines shouldn't list this page.
  usePageMeta({
    title: t('Age check'),
    description: t('Bacchus Shipping sells alcohol only to adults of legal drinking age.'),
    noindex: true,
  });
  const minimumAge = useMinimumAge();
  const navigate = useNavigate();
  // The query string of the address, e.g. ?next=/products/12 (where to go after answering).
  const [params] = useSearchParams();
  // True after clicking "No": then a friendly "come back later" message is shown instead.
  const [refused, setRefused] = useState(false);

  // "Yes": remember the answer, then go where the visitor was heading (or to the shop).
  const yes = () => {
    confirmAge();
    navigate(safeNext(params.get('next'), '/shop'), { replace: true });
  };

  // Two versions of the card: one after "No" (refused), one with the question.

  return (
    <div className={`${card} mx-auto max-w-lg p-8 text-center`}>
      <img src="/favicon.svg" alt="" width="64" height="64" className="mx-auto" />
      {refused ? (
        <>
          <h1 className="mt-4 font-serif text-3xl font-bold text-navy">{t("Come back when you're {age}", { age: minimumAge })}</h1>
          <p className="mt-3 text-slate-700">
            {t('We only sell to adults of legal drinking age. In the meantime, our alcohol-free drinks are available in shops near you.')}
          </p>
          <p className="mt-4">
            {/* target="_blank" opens a new tab; rel="noopener noreferrer" stops that site from controlling ours. */}
            <a className={textLink} href="https://www.alkoholhjalpen.se/" rel="noopener noreferrer" target="_blank">
              {t('Facts about alcohol (Alkoholhjälpen)')}
            </a>
          </p>
          <p className="mt-6">
            <Link to="/" reloadDocument className={textLink}>
              {t('Back to the shop front')}
            </Link>
          </p>
        </>
      ) : (
        <>
          <h1 className="mt-4 font-serif text-3xl font-bold text-navy">{t('Are you {age} or older?', { age: minimumAge })}</h1>
          <p className="mt-3 text-slate-700">
            {t('Bacchus Shipping sells wine, beer and spirits. You must be at least {age} to enter the shop, and our driver checks your ID when your order arrives.', { age: minimumAge })}
          </p>
          <div className="mt-6 flex flex-col justify-center gap-3 sm:flex-row">
            {/* autoFocus puts the keyboard focus on this button when the page opens. */}
            <button onClick={yes} className={primaryButton} autoFocus>
              {t('Yes, I am {age} or older', { age: minimumAge })}
            </button>
            <button onClick={() => setRefused(true)} className={secondaryButton}>
              {t('No')}
            </button>
          </div>
          <p className="mt-6 text-xs text-slate-700">
            {t('By entering you agree to our')} <Link to="/terms" className={textLink}>{t('terms')}</Link>.{' '}
            {t('We remember your answer for 30 days in this browser only.')}
          </p>
        </>
      )}
    </div>
  );
};

export default AgeGate;
