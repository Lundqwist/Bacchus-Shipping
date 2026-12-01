import React, { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { card, primaryButton, secondaryButton, textLink } from '../components/ui';
import { confirmAge, safeNext, useMinimumAge, usePageMeta } from '../site';

const AgeGate: React.FC = () => {
  usePageMeta({
    title: 'Age check',
    description: 'Bacchus Shipping sells alcohol only to adults of legal drinking age.',
    noindex: true,
  });
  const minimumAge = useMinimumAge();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [refused, setRefused] = useState(false);

  const yes = () => {
    confirmAge();
    navigate(safeNext(params.get('next'), '/shop'), { replace: true });
  };

  return (
    <div className={`${card} mx-auto max-w-lg p-8 text-center`}>
      <img src="/favicon.svg" alt="" width="64" height="64" className="mx-auto" />
      {refused ? (
        <>
          <h1 className="mt-4 font-serif text-3xl font-bold text-navy">Come back when you're {minimumAge}</h1>
          <p className="mt-3 text-slate-700">
            We only sell to adults of legal drinking age. In the meantime, our alcohol-free drinks are available in shops near you.
          </p>
          <p className="mt-4">
            <a className={textLink} href="https://www.alkoholhjalpen.se/" rel="noopener noreferrer" target="_blank">
              Facts about alcohol (Alkoholhjälpen)
            </a>
          </p>
          <p className="mt-6">
            <Link to="/" className={textLink}>
              Back to the shop front
            </Link>
          </p>
        </>
      ) : (
        <>
          <h1 className="mt-4 font-serif text-3xl font-bold text-navy">Are you {minimumAge} or older?</h1>
          <p className="mt-3 text-slate-700">
            Bacchus Shipping sells wine, beer and spirits. You must be at least {minimumAge} to enter the shop, and our driver
            checks your ID when your order arrives.
          </p>
          <div className="mt-6 flex flex-col justify-center gap-3 sm:flex-row">
            <button onClick={yes} className={primaryButton} autoFocus>
              Yes, I am {minimumAge} or older
            </button>
            <button onClick={() => setRefused(true)} className={secondaryButton}>
              No
            </button>
          </div>
          <p className="mt-6 text-xs text-slate-700">
            By entering you agree to our <Link to="/terms" className={textLink}>terms</Link>. We remember your answer for 30
            days in this browser only.
          </p>
        </>
      )}
    </div>
  );
};

export default AgeGate;
