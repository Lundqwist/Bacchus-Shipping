import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import SchoolProjectBanner from '../components/SchoolProjectBanner';
import { LanguageButton, t } from '../i18n';
import { SITE_NAME, useMediaQuery, usePageMeta } from '../site';

// The landing page (/): the shop front picture fills the screen, and parts of it are clickable.

// Hotspots in the picture's own pixels (1376 x 768), so they scale with it. Labels are translated with t() when shown.
// A "hotspot" is a clickable area drawn over the picture as an invisible shape.
interface Hotspot {
  id: string;
  /** The page to go to when clicked. */
  to: string;
  /** Short name, shown as a label when the mouse is over it. */
  label: string;
  /** Longer description for screen readers. */
  hint: string;
  /** The corners of the shape: "x,y x,y ..." pairs. */
  points: string[];
  /** Where the label appears. */
  tip: { x: number; y: number };
}

const HOTSPOTS: Hotspot[] = [
  {
    id: 'door',
    to: '/shop',
    label: 'Enter the shop',
    hint: 'Step through the door to browse wines, beers and spirits as a customer',
    points: ['614,258 706,252 708,590 612,594'],
    tip: { x: 660, y: 625 },
  },
  {
    id: 'cart',
    to: '/staff',
    label: 'Distributors',
    hint: 'The delivery man: sign in as a distributor to manage products, stock and orders',
    points: ['346,346 478,344 496,420 556,436 562,622 470,624 400,600 346,560'],
    tip: { x: 420, y: 320 },
  },
  {
    id: 'tree',
    to: '/campaigns',
    label: 'Christmas offers',
    hint: 'The Christmas tree: see the campaigns running now',
    points: ['1040,232 1086,300 1122,382 1152,470 1186,560 1196,650 1160,712 1100,744 1000,736 940,690 930,610 950,520 976,420 1006,320'],
    tip: { x: 1064, y: 206 },
  },
];

/** The shop front picture is the whole page: the door, the carts and the tree are links. */
const Landing: React.FC = () => {
  usePageMeta({
    title: SITE_NAME,
    description: t(
      'Wines, beers, ciders and spirits delivered to your door in a two-hour window. Step inside the Bacchus Shipping shop.'
    ),
  });
  const navigate = useNavigate();
  // True on tall screens (most phones held upright).
  const portrait = useMediaQuery('(max-aspect-ratio: 5/4)');
  // The id of the hotspot under the mouse (or with keyboard focus), so its label can be shown.
  const [active, setActive] = useState<string | null>(null);
  // Landscape screens: fill the window (crop the edges). Portrait phones: show the whole picture.
  const fit = portrait ? 'xMidYMid meet' : 'xMidYMid slice';

  // The hotspots are real links (<a href>), but we let React Router change the page
  // instead of the browser loading it again from scratch.
  const go = (e: React.MouseEvent | React.KeyboardEvent, to: string) => {
    e.preventDefault();
    navigate(to);
  };

  return (
    // The disclaimer on top, the picture filling the rest of the window.
    <div className={`flex flex-col bg-navy-dark ${portrait ? 'min-h-[100svh]' : 'h-[100svh]'}`}>
      <SchoolProjectBanner />
      <main
        className={`landing relative flex w-full flex-1 flex-col overflow-hidden bg-navy-dark ${
          portrait ? 'justify-center gap-6' : 'min-h-0'
        }`}
      >
        {/* "sr-only" hides the heading on screen but keeps it for screen readers and search engines. */}
        <h1 className="sr-only">{t('Bacchus Shipping: wines, beers and spirits delivered to your door')}</h1>
        {/* No navbar on this page, so the language button sits in the corner. */}
        <div className="absolute right-3 top-3 z-10">
          <LanguageButton className="bg-navy-dark/80" />
        </div>
        {portrait && (
          <p aria-hidden="true" className="px-4 text-center font-serif text-3xl font-bold text-gold">
            Bacchus Shipping
          </p>
        )}
        <div className={portrait ? 'relative aspect-[1376/768] w-full shrink-0' : 'relative min-h-0 flex-1'}>
          {/* srcSet offers two sizes; the browser downloads the one that fits the screen best. */}
          <picture>
            <source type="image/webp" srcSet="/images/storefront-800.webp 800w, /images/storefront-1376.webp 1376w" sizes="100vw" />
            <img
              src="/images/storefront-1376.jpg"
              srcSet="/images/storefront-800.jpg 800w, /images/storefront-1376.jpg 1376w"
              sizes="100vw"
              width={1376}
              height={768}
              // fetchpriority: download this big picture first. Written this way because React 18's types don't know it yet.
              {...{ fetchpriority: 'high' }}
              decoding="async"
              alt={t(
                'A Victorian street on a snowy evening. The Bacchus Shipping shop, selling wines, beers and spirits, has an Open sign on its lit door; a delivery man unloads crates from a horse-drawn cart on the left, and a decorated Christmas tree stands by the window.'
              )}
              className={`absolute inset-0 h-full w-full ${portrait ? 'object-contain' : 'object-cover'}`}
            />
          </picture>
  
          {/* An SVG layer exactly on top of the picture. viewBox uses the picture's own pixel sizes,
              so the hotspot shapes stay over the right spots whatever the screen size. */}
          <svg
            className="absolute inset-0 h-full w-full"
            viewBox="0 0 1376 768"
            preserveAspectRatio={fit}
            role="group"
            aria-label={t('Shop front')}
          >
            {HOTSPOTS.map((spot) => (
              <a
                key={spot.id}
                href={spot.to}
                className={`hotspot ${active === spot.id ? 'is-active' : ''}`}
                aria-label={`${t(spot.label)}: ${t(spot.hint)}`}
                onClick={(e) => go(e, spot.to)}
                onMouseEnter={() => setActive(spot.id)}
                onMouseLeave={() => setActive(null)}
                onFocus={() => setActive(spot.id)}
                onBlur={() => setActive(null)}
              >
                <title>{t(spot.label)}</title>
                {spot.points.map((points) => (
                  <polygon key={points} points={points} />
                ))}
              </a>
            ))}
            {/* The label box for the active hotspot (at most one). */}
            {HOTSPOTS.filter((spot) => spot.id === active).map((spot) => (
              <g key={spot.id} className="pointer-events-none" aria-hidden="true">
                <rect x={spot.tip.x - 120} y={spot.tip.y - 26} width="240" height="44" rx="10" fill="#14213d" stroke="#d4af37" strokeWidth="2" opacity="0.95" />
                <text x={spot.tip.x} y={spot.tip.y + 4} textAnchor="middle" fill="#e9cf75" fontFamily="Georgia, serif" fontSize="24" fontWeight="bold">
                  {t(spot.label)}
                </text>
              </g>
            ))}
          </svg>
        </div>
  
        {/* On tall phone screens the picture is small, so the three ways in are also written out. */}
        {portrait && (
          <nav aria-label={t('Ways in')} className="flex shrink-0 flex-col gap-2 px-4 pb-8">
            {HOTSPOTS.map((spot) => (
              <a
                key={spot.id}
                href={spot.to}
                onClick={(e) => go(e, spot.to)}
                className={`rounded-md px-4 py-3 text-center font-semibold ${
                  spot.id === 'door' ? 'bg-gold text-navy' : 'border border-gold/60 text-cream'
                }`}
              >
                {t(spot.label)}
              </a>
            ))}
          </nav>
        )}
      </main>
    </div>
  );
};

export default Landing;
