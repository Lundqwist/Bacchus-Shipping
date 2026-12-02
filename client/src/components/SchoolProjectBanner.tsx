import React from 'react';
import { t } from '../i18n';

/** Always shown at the very top of every page: this is not a real shop. */
// {' '} adds a space between the bold text and the rest (JSX drops spaces at line breaks).
const SchoolProjectBanner: React.FC = () => (
  <div role="note" aria-label={t('Disclaimer')} className="bg-gold px-4 py-2 text-center text-sm text-navy">
    <strong>{t('School project:')}</strong>{' '}
    {t('Bacchus Shipping is a student project made for a course. It is not a real shop: nothing is sold or delivered and no payments are taken.')}
  </div>
);

export default SchoolProjectBanner;
