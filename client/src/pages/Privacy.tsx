import React from 'react';
import { Link } from 'react-router-dom';
import { card, primaryButton, textLink } from '../components/ui';
import { usePageMeta } from '../site';

const UPDATED = '1 December 2026';

const Privacy: React.FC = () => {
  usePageMeta({
    title: 'Privacy policy',
    description: 'What personal data Bacchus Shipping collects, why, how long we keep it, and your rights under the GDPR.',
  });
  return (
    <article className={`${card} prose-like mx-auto max-w-3xl space-y-5 p-8 leading-relaxed text-slate-800`}>
      <h1 className="font-serif text-3xl font-bold text-navy">Privacy policy</h1>
      <p className="text-sm text-slate-700">Last updated {UPDATED}</p>
      <p className="rounded-md bg-cream p-3 text-sm">
        Bacchus Shipping is a student project built for a course. No real orders are delivered and no payments are taken.
        The policy below describes how the site handles data as if it were a real shop.
      </p>

      <h2 className="font-serif text-xl font-bold text-navy">What we collect</h2>
      <ul className="list-disc space-y-1 pl-6">
        <li><strong>Account:</strong> username, email address, date of birth, phone number (optional) and a hashed password. We never store your password itself.</li>
        <li><strong>Delivery addresses</strong> you save, with any instructions for the driver.</li>
        <li><strong>Orders:</strong> what you bought, prices, the delivery window, and the delivery outcome, including whether the driver checked your ID.</li>
        <li><strong>Page views:</strong> a count per page and day. No IP address, device id or cookie is stored with it.</li>
      </ul>

      <h2 className="font-serif text-xl font-bold text-navy">Why, and on what legal basis</h2>
      <ul className="list-disc space-y-1 pl-6">
        <li>To run your account and deliver your orders (performance of a contract, GDPR art. 6.1 b).</li>
        <li>To check that you are of legal drinking age, which the law requires when selling alcohol (legal obligation, art. 6.1 c).</li>
        <li>To keep order records for bookkeeping (legal obligation, the Swedish Bookkeeping Act).</li>
        <li>To see which pages are used, so we can improve the shop (legitimate interest, art. 6.1 f), without any personal data.</li>
      </ul>

      <h2 className="font-serif text-xl font-bold text-navy">Cookies and browser storage</h2>
      <p>We only use what is strictly necessary, so we don't ask for consent:</p>
      <ul className="list-disc space-y-1 pl-6">
        <li><code>bacchus.auth</code>: an HTTP-only cookie that keeps you signed in for up to 7 days.</li>
        <li><code>bacchus.ageConfirmed</code> (local storage): remembers for 30 days that you answered the age question.</li>
        <li><code>bacchus.cookieNotice</code> (local storage): remembers that you closed the cookie notice.</li>
      </ul>
      <p>There are no advertising, social media or third-party analytics cookies. If your browser sends Do Not Track or Global Privacy Control, we don't even count your page views.</p>

      <h2 className="font-serif text-xl font-bold text-navy">Who sees your data</h2>
      <p>
        Shop staff see orders so they can prepare them; the driver assigned to your order sees your name, phone number, address and
        what to deliver. We don't sell or share your data with anyone else. Card payments, when added, will be handled by the payment
        provider, so we never see your card number.
      </p>

      <h2 className="font-serif text-xl font-bold text-navy">How long we keep it</h2>
      <p>
        Account details are kept while you have an account. Order records are kept for seven years, as bookkeeping law requires.
        Page-view counts are kept as totals.
      </p>

      <h2 className="font-serif text-xl font-bold text-navy">Security</h2>
      <p>
        The site is only served over HTTPS, passwords are hashed with PBKDF2, the sign-in cookie can't be read by scripts, and forms
        are protected against spam and repeated guessing.
      </p>

      <h2 className="font-serif text-xl font-bold text-navy">Your rights</h2>
      <p>
        You can ask to see, correct, export or delete your data, or object to how we use it. You can change your email and phone on
        your <Link to="/profile" className={textLink}>profile page</Link>. You may also complain to the Swedish Authority for Privacy
        Protection (IMY).
      </p>

      <div className="pt-4">
        <Link to="/products" className={primaryButton}>
          Back to the drinks
        </Link>
      </div>
    </article>
  );
};

export default Privacy;
