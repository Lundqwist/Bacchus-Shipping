import React from 'react';
import { Link } from 'react-router-dom';
import { card, primaryButton, textLink } from '../components/ui';
import { useMinimumAge, usePageMeta } from '../site';

const Terms: React.FC = () => {
  usePageMeta({
    title: 'Terms of sale',
    description: 'Terms for buying from Bacchus Shipping: age limits, ID checks, delivery windows, payment, cancellation and returns.',
  });
  const minimumAge = useMinimumAge();
  return (
    <article className={`${card} mx-auto max-w-3xl space-y-5 p-8 leading-relaxed text-slate-800`}>
      <h1 className="font-serif text-3xl font-bold text-navy">Terms of sale</h1>
      <p className="text-sm text-slate-700">Last updated 1 December 2026</p>
      <p className="rounded-md bg-cream p-3 text-sm">
        Bacchus Shipping is a student project. Nothing is actually sold or delivered; these terms show how a real shop would work.
      </p>

      <h2 className="font-serif text-xl font-bold text-navy">1. Who can buy</h2>
      <p>
        You must be at least {minimumAge} years old to create an account and to receive alcohol. We check your date of birth when you
        register and the driver checks valid photo ID (passport, national ID card or driving licence) on every delivery.
      </p>

      <h2 className="font-serif text-xl font-bold text-navy">2. Delivery</h2>
      <ul className="list-disc space-y-1 pl-6">
        <li>We deliver to the postal codes listed at checkout. Each area has its own delivery fee and minimum order (before discounts).</li>
        <li>You choose a two-hour delivery window at least 90 minutes ahead.</li>
        <li>The person receiving the order must be the account holder, or another adult of legal age who shows ID.</li>
        <li>
          The driver must refuse the delivery if nobody can show valid ID, if the receiver is under age, or if anyone receiving it
          appears intoxicated. A refused order is cancelled and not charged.
        </li>
      </ul>

      <h2 className="font-serif text-xl font-bold text-navy">3. Prices and payment</h2>
      <p>
        Prices are in Swedish kronor including VAT. Campaign discounts are applied automatically at checkout; if campaigns overlap,
        the bigger discount applies and they don't stack. You pay the driver by card or Swish on delivery.
      </p>

      <h2 className="font-serif text-xl font-bold text-navy">4. Cancelling and returns</h2>
      <p>
        You can cancel an order from <Link to="/orders" className={textLink}>My orders</Link> until the shop starts preparing it. Under
        the Swedish Distance Contracts Act you have 14 days to return unopened products; opened products and perishables can't be
        returned unless they are faulty. Faulty products are replaced or refunded.
      </p>

      <h2 className="font-serif text-xl font-bold text-navy">5. Responsible drinking</h2>
      <p>
        We don't sell to anyone who appears intoxicated, and we don't sell to someone buying for a person under age. Please drink
        responsibly.
      </p>

      <h2 className="font-serif text-xl font-bold text-navy">6. Your data</h2>
      <p>
        How we handle your personal data is described in our <Link to="/privacy" className={textLink}>privacy policy</Link>.
      </p>

      <div className="pt-4">
        <Link to="/products" className={primaryButton}>
          Start shopping
        </Link>
      </div>
    </article>
  );
};

export default Terms;
