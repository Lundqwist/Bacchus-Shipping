import React from 'react';
import { Link } from 'react-router-dom';
import { card, primaryButton, textLink } from '../components/ui';
import { useLanguage } from '../i18n';
import { useMinimumAge, usePageMeta } from '../site';

// The terms of sale page (/terms): the full text in English and in Swedish.

// Shared CSS classes for the headings and bullet lists below.
const h2 = 'font-serif text-xl font-bold text-navy';
const list = 'list-disc space-y-1 pl-6';

// A legal text reads better written whole in each language than pieced together from translated sentences.
// The minimum age comes from the server, so it is passed in as a prop ({minimumAge} in the text).
const English: React.FC<{ minimumAge: number }> = ({ minimumAge }) => (
  <>
    <h1 className="font-serif text-3xl font-bold text-navy">Terms of sale</h1>
    <p className="text-sm text-slate-700">Last updated 14 December 2026</p>
    <p className="rounded-md bg-cream p-3 text-sm">
      Bacchus Shipping is a student project. Nothing is actually sold or delivered; these terms show how a real shop would work.
    </p>

    <h2 className={h2}>1. Who can buy</h2>
    <p>
      You must be at least {minimumAge} years old to create an account and to receive alcohol. We check your date of birth when you
      register and the driver checks valid photo ID (passport, national ID card or driving licence) on every delivery.
    </p>

    <h2 className={h2}>2. Delivery</h2>
    <ul className={list}>
      <li>We deliver to the postal codes listed at checkout. Each area has its own delivery fee and minimum order (before discounts).</li>
      <li>You choose a two-hour delivery window at least 90 minutes ahead.</li>
      <li>The person receiving the order must be the account holder, or another adult of legal age who shows ID.</li>
      <li>
        The driver must refuse the delivery if nobody can show valid ID, if the receiver is under age, or if anyone receiving it
        appears intoxicated. A refused order is cancelled and not charged.
      </li>
    </ul>

    <h2 className={h2}>3. Prices and payment</h2>
    <p>
      Prices are in Swedish kronor including VAT. Campaign discounts are applied automatically at checkout; if campaigns overlap,
      the bigger discount applies and they don't stack. You pay the driver by card or Swish on delivery.
    </p>

    <h2 className={h2}>4. Cancelling and returns</h2>
    <p>
      You can cancel an order from <Link to="/orders" className={textLink}>My orders</Link> until the shop starts preparing it. Under
      the Swedish Distance Contracts Act you have 14 days to return unopened products; opened products and perishables can't be
      returned unless they are faulty. Faulty products are replaced or refunded.
    </p>

    <h2 className={h2}>5. Responsible drinking</h2>
    <p>
      We don't sell to anyone who appears intoxicated, and we don't sell to someone buying for a person under age. Please drink
      responsibly.
    </p>

    <h2 className={h2}>6. Your data</h2>
    <p>
      How we handle your personal data is described in our <Link to="/privacy" className={textLink}>privacy policy</Link>.
    </p>

    <h2 className={h2}>7. Account status</h2>
    <p>
      Underage applicants are not accepted. If an existing account holder is found to be underage, their account will be
      deactivated. Three cancelled deliveries will result in the user's account being deactivated.
    </p>

    <div className="pt-4">
      <Link to="/products" className={primaryButton}>
        Start shopping
      </Link>
    </div>
  </>
);

const Swedish: React.FC<{ minimumAge: number }> = ({ minimumAge }) => (
  <>
    <h1 className="font-serif text-3xl font-bold text-navy">Köpvillkor</h1>
    <p className="text-sm text-slate-700">Senast uppdaterade 14 december 2026</p>
    <p className="rounded-md bg-cream p-3 text-sm">
      Bacchus Shipping är ett studentprojekt. Ingenting säljs eller levereras på riktigt; villkoren visar hur en riktig butik skulle
      fungera.
    </p>

    <h2 className={h2}>1. Vem som får handla</h2>
    <p>
      Du måste ha fyllt {minimumAge} år för att skapa ett konto och för att ta emot alkohol. Vi kontrollerar ditt födelsedatum när du
      registrerar dig, och chauffören kontrollerar giltig fotolegitimation (pass, nationellt id-kort eller körkort) vid varje
      leverans.
    </p>

    <h2 className={h2}>2. Leverans</h2>
    <ul className={list}>
      <li>Vi levererar till de postnummer som visas i kassan. Varje område har sin egen leveransavgift och sitt eget minsta ordervärde (före rabatter).</li>
      <li>Du väljer ett leveransfönster på två timmar, minst 90 minuter i förväg.</li>
      <li>Den som tar emot beställningen måste vara kontoinnehavaren, eller en annan vuxen över åldersgränsen som visar legitimation.</li>
      <li>
        Chauffören måste neka leveransen om ingen kan visa giltig legitimation, om mottagaren är under åldersgränsen eller om någon
        som tar emot den verkar berusad. En nekad beställning avbryts och debiteras inte.
      </li>
    </ul>

    <h2 className={h2}>3. Priser och betalning</h2>
    <p>
      Priserna anges i svenska kronor inklusive moms. Kampanjrabatter dras automatiskt i kassan; om kampanjer överlappar gäller den
      största rabatten, och rabatterna läggs inte ihop. Du betalar chauffören med kort eller Swish vid leveransen.
    </p>

    <h2 className={h2}>4. Avbokning och retur</h2>
    <p>
      Du kan avbryta en beställning under <Link to="/orders" className={textLink}>Mina beställningar</Link> tills butiken börjar
      förbereda den. Enligt distansavtalslagen har du 14 dagar på dig att returnera oöppnade varor; öppnade varor och färskvaror kan
      inte returneras om de inte är felaktiga. Felaktiga varor byts ut eller återbetalas.
    </p>

    <h2 className={h2}>5. Ansvarsfull konsumtion</h2>
    <p>
      Vi säljer inte till någon som verkar berusad, och inte till någon som köper åt en person under åldersgränsen. Drick ansvarsfullt.
    </p>

    <h2 className={h2}>6. Dina uppgifter</h2>
    <p>
      Hur vi hanterar dina personuppgifter står i vår <Link to="/privacy" className={textLink}>integritetspolicy</Link>.
    </p>

    <h2 className={h2}>7. Kontostatus</h2>
    <p>
      Ansökningar från personer under åldersgränsen godkänns inte. Om det upptäcks att en befintlig kontoinnehavare är under
      åldersgränsen inaktiveras kontot. Tre avbrutna leveranser leder till att användarens konto inaktiveras.
    </p>

    <div className="pt-4">
      <Link to="/products" className={primaryButton}>
        Börja handla
      </Link>
    </div>
  </>
);

/** The page itself: picks the English or Swedish text. */
const Terms: React.FC = () => {
  const { lang } = useLanguage();
  usePageMeta(
    lang === 'sv'
      ? {
          title: 'Köpvillkor',
          description: 'Villkor för att handla hos Bacchus Shipping: åldersgräns, legitimationskontroll, leveransfönster, betalning, avbokning, kontostatus och retur.',
        }
      : {
          title: 'Terms of sale',
          description: 'Terms for buying from Bacchus Shipping: age limits, ID checks, delivery windows, payment, cancellation, account status and returns.',
        }
  );
  const minimumAge = useMinimumAge();
  return (
    <article className={`${card} mx-auto max-w-3xl space-y-5 p-8 leading-relaxed text-slate-800`}>
      {lang === 'sv' ? <Swedish minimumAge={minimumAge} /> : <English minimumAge={minimumAge} />}
    </article>
  );
};

export default Terms;
