import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api, Campaign, formatDate } from '../api';
import { card, EmptyState, Loading, PageHeading, primaryButton } from '../components/ui';
import { pick, t } from '../i18n';
import { usePageMeta } from '../site';

// The offers page (/campaigns): running and upcoming campaigns.
const Campaigns: React.FC = () => {
  usePageMeta({
    title: t('Christmas offers and campaigns'),
    description: t('Current Bacchus Shipping campaigns: percentage discounts on your whole drinks order, applied automatically at checkout.'),
  });
  // null = still loading; an array (maybe empty) = loaded.
  const [campaigns, setCampaigns] = useState<Campaign[] | null>(null);
  const [error, setError] = useState('');

  // Load the campaigns once when the page opens.
  useEffect(() => {
    api
      .getCampaigns()
      .then(setCampaigns)
      .catch((e: Error) => setError(e.message));
  }, []);

  // Is the campaign on right now? (Compares times in milliseconds.)
  const now = Date.now();
  const isRunning = (c: Campaign) => new Date(c.startDate).getTime() <= now && now <= new Date(c.endDate).getTime();

  return (
    <div>
      <PageHeading title={t('Offers')}>
        {t('Discounts come off your whole order automatically at checkout. If two offers overlap you get the bigger one.')}
      </PageHeading>
      {error && <p className="text-red-700">{t('Could not load offers: {error}', { error })}</p>}
      {/* Three cases: still loading, no campaigns, or the list. */}
      {!campaigns && !error ? (
        <Loading what={t('Loading offers')} />
      ) : campaigns && campaigns.length === 0 ? (
        <EmptyState text={t('No offers right now. Check back soon!')} linkText={t('Browse all drinks')} to="/products" />
      ) : (
        <>
          <ul className="grid gap-6 md:grid-cols-2">
            {campaigns?.map((c) => {
              const running = isRunning(c);
              return (
                <li key={c.id} className={`${card} relative overflow-hidden p-6 ${running ? 'border-2 border-gold' : ''}`}>
                  <p className={`text-xs font-bold uppercase tracking-widest ${running ? 'text-green-800' : 'text-slate-700'}`}>
                    {running ? t('On now') : t('Starts {date}', { date: formatDate(c.startDate) })}
                  </p>
                  <h2 className="mt-1 font-serif text-2xl font-bold text-navy">{pick(c.name, c.nameSv)}</h2>
                  <p className="mt-1 font-serif text-4xl font-bold text-wine">{t('{discount}% off', { discount: c.discount })}</p>
                  <p className="mt-3 text-slate-800">{pick(c.description, c.descriptionSv)}</p>
                  <p className="mt-3 text-sm text-slate-700">
                    {formatDate(c.startDate)} – {formatDate(c.endDate)}
                  </p>
                </li>
              );
            })}
          </ul>
          <div className="mt-8 text-center">
            <Link to="/products" className={primaryButton}>
              {t('Shop the offers')}
            </Link>
          </div>
        </>
      )}
    </div>
  );
};

export default Campaigns;
