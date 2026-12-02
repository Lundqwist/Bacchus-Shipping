import React from 'react';
import { Link } from 'react-router-dom';
import { card, primaryButton, textLink } from '../components/ui';
import { useLanguage } from '../i18n';
import { usePageMeta } from '../site';

// The privacy policy page (/privacy): the full text in English and in Swedish.

// Shared CSS classes for the headings and bullet lists below.
const h2 = 'font-serif text-xl font-bold text-navy';
const list = 'list-disc space-y-1 pl-6';

// A legal text reads better written whole in each language than pieced together from translated sentences.
// So there are two components, English and Swedish, and the page shows the one for the chosen language.
const English: React.FC = () => (
  <>
    <h1 className="font-serif text-3xl font-bold text-navy">Privacy policy</h1>
    <p className="text-sm text-slate-700">Last updated 1 December 2026</p>
    <p className="rounded-md bg-cream p-3 text-sm">
      Bacchus Shipping is a student project built for a course. No real orders are delivered and no payments are taken.
      The policy below describes how the site handles data as if it were a real shop.
    </p>

    <h2 className={h2}>What we collect</h2>
    <ul className={list}>
      <li><strong>Account:</strong> username, email address, date of birth, phone number (optional) and a hashed password. We never store your password itself.</li>
      <li><strong>Delivery addresses</strong> you save, with any instructions for the driver.</li>
      <li><strong>Orders:</strong> what you bought, prices, the delivery window, and the delivery outcome, including whether the driver checked your ID.</li>
      <li><strong>Page views:</strong> a count per page and day. No IP address, device id or cookie is stored with it.</li>
    </ul>

    <h2 className={h2}>Why, and on what legal basis</h2>
    <ul className={list}>
      <li>To run your account and deliver your orders (performance of a contract, GDPR art. 6.1 b).</li>
      <li>To check that you are of legal drinking age, which the law requires when selling alcohol (legal obligation, art. 6.1 c).</li>
      <li>To keep order records for bookkeeping (legal obligation, the Swedish Bookkeeping Act).</li>
      <li>To see which pages are used, so we can improve the shop (legitimate interest, art. 6.1 f), without any personal data.</li>
    </ul>

    <h2 className={h2}>Cookies and browser storage</h2>
    <p>We only use what is strictly necessary, so we don't ask for consent:</p>
    <ul className={list}>
      <li><code>bacchus.auth</code>: an HTTP-only cookie that keeps you signed in for up to 7 days.</li>
      <li><code>bacchus.ageConfirmed</code> (local storage): remembers for 30 days that you answered the age question.</li>
      <li><code>bacchus.language</code> (local storage): remembers whether you chose English or Swedish.</li>
      <li><code>bacchus.cookieNotice</code> (local storage): remembers that you closed the cookie notice.</li>
    </ul>
    <p>There are no advertising, social media or third-party analytics cookies. If your browser sends Do Not Track or Global Privacy Control, we don't even count your page views.</p>

    <h2 className={h2}>Who sees your data</h2>
    <p>
      Shop staff see orders so they can prepare them; the driver assigned to your order sees your name, phone number, address and
      what to deliver. We don't sell or share your data with anyone else. Card payments, when added, will be handled by the payment
      provider, so we never see your card number.
    </p>

    <h2 className={h2}>How long we keep it</h2>
    <p>
      Account details are kept while you have an account. Order records are kept for seven years, as bookkeeping law requires.
      Page-view counts are kept as totals.
    </p>

    <h2 className={h2}>Security</h2>
    <p>
      The site is only served over HTTPS, passwords are hashed with PBKDF2, the sign-in cookie can't be read by scripts, and forms
      are protected against spam and repeated guessing.
    </p>

    <h2 className={h2}>Your rights</h2>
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
  </>
);

const Swedish: React.FC = () => (
  <>
    <h1 className="font-serif text-3xl font-bold text-navy">Integritetspolicy</h1>
    <p className="text-sm text-slate-700">Senast uppdaterad 1 december 2026</p>
    <p className="rounded-md bg-cream p-3 text-sm">
      Bacchus Shipping är ett studentprojekt som byggts för en kurs. Inga riktiga beställningar levereras och inga betalningar tas
      emot. Policyn nedan beskriver hur webbplatsen hanterar uppgifter som om den vore en riktig butik.
    </p>

    <h2 className={h2}>Vad vi samlar in</h2>
    <ul className={list}>
      <li><strong>Konto:</strong> användarnamn, e-postadress, födelsedatum, telefonnummer (frivilligt) och ett hashat lösenord. Vi sparar aldrig själva lösenordet.</li>
      <li><strong>Leveransadresser</strong> som du sparar, med eventuella instruktioner till chauffören.</li>
      <li><strong>Beställningar:</strong> vad du köpt, priser, leveransfönstret och hur leveransen gick, bland annat om chauffören kontrollerade din legitimation.</li>
      <li><strong>Sidvisningar:</strong> ett antal per sida och dag. Ingen IP-adress, enhets-id eller cookie sparas med dem.</li>
    </ul>

    <h2 className={h2}>Varför, och med vilken rättslig grund</h2>
    <ul className={list}>
      <li>För att sköta ditt konto och leverera dina beställningar (fullgörande av avtal, GDPR art. 6.1 b).</li>
      <li>För att kontrollera att du har uppnått åldersgränsen, vilket lagen kräver vid försäljning av alkohol (rättslig förpliktelse, art. 6.1 c).</li>
      <li>För att spara beställningar för bokföringen (rättslig förpliktelse enligt bokföringslagen).</li>
      <li>För att se vilka sidor som används, så att vi kan förbättra butiken (berättigat intresse, art. 6.1 f), utan några personuppgifter.</li>
    </ul>

    <h2 className={h2}>Cookies och lagring i webbläsaren</h2>
    <p>Vi använder bara det som är strikt nödvändigt, och därför ber vi inte om samtycke:</p>
    <ul className={list}>
      <li><code>bacchus.auth</code>: en HTTP-only-cookie som håller dig inloggad i upp till 7 dagar.</li>
      <li><code>bacchus.ageConfirmed</code> (lokal lagring): kommer ihåg i 30 dagar att du har svarat på åldersfrågan.</li>
      <li><code>bacchus.language</code> (lokal lagring): kommer ihåg om du valt engelska eller svenska.</li>
      <li><code>bacchus.cookieNotice</code> (lokal lagring): kommer ihåg att du har stängt cookie-meddelandet.</li>
    </ul>
    <p>Det finns inga cookies för reklam, sociala medier eller analys från tredje part. Om din webbläsare skickar Do Not Track eller Global Privacy Control räknar vi inte ens dina sidvisningar.</p>

    <h2 className={h2}>Vem som ser dina uppgifter</h2>
    <p>
      Butikens personal ser beställningar så att de kan förbereda dem; chauffören som får din beställning ser ditt namn,
      telefonnummer, din adress och vad som ska levereras. Vi säljer inte och delar inte dina uppgifter med någon annan.
      Kortbetalningar, när de läggs till, kommer att skötas av betalningsleverantören, så vi ser aldrig ditt kortnummer.
    </p>

    <h2 className={h2}>Hur länge vi sparar dem</h2>
    <p>
      Kontouppgifter sparas så länge du har ett konto. Beställningar sparas i sju år, som bokföringslagen kräver. Antalet
      sidvisningar sparas som totalsummor.
    </p>

    <h2 className={h2}>Säkerhet</h2>
    <p>
      Webbplatsen visas bara över HTTPS, lösenord hashas med PBKDF2, inloggningscookien kan inte läsas av skript och formulären är
      skyddade mot spam och upprepade gissningar.
    </p>

    <h2 className={h2}>Dina rättigheter</h2>
    <p>
      Du kan begära att få se, rätta, exportera eller radera dina uppgifter, eller invända mot hur vi använder dem. Du kan ändra din
      e-postadress och ditt telefonnummer på din <Link to="/profile" className={textLink}>profilsida</Link>. Du kan också klaga hos
      Integritetsskyddsmyndigheten (IMY).
    </p>

    <div className="pt-4">
      <Link to="/products" className={primaryButton}>
        Tillbaka till dryckerna
      </Link>
    </div>
  </>
);

/** The page itself: picks the English or Swedish text. */
const Privacy: React.FC = () => {
  const { lang } = useLanguage();
  usePageMeta(
    lang === 'sv'
      ? {
          title: 'Integritetspolicy',
          description: 'Vilka personuppgifter Bacchus Shipping samlar in, varför, hur länge vi sparar dem och dina rättigheter enligt GDPR.',
        }
      : {
          title: 'Privacy policy',
          description: 'What personal data Bacchus Shipping collects, why, how long we keep it, and your rights under the GDPR.',
        }
  );
  return (
    <article className={`${card} prose-like mx-auto max-w-3xl space-y-5 p-8 leading-relaxed text-slate-800`}>
      {lang === 'sv' ? <Swedish /> : <English />}
    </article>
  );
};

export default Privacy;
