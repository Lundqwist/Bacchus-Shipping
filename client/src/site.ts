// Small site-wide helpers: page titles for search engines, safe browser storage,
// the "are you old enough?" check, page-view counting and a few other bits.
import { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { api } from './api';

export const SITE_NAME = 'Bacchus Shipping';
// The site's public address, from client/.env (or the current address). The regular expression /\/$/
// matches a "/" at the very end, which is removed so we can add paths like "/shop" afterwards.
export const SITE_URL = (process.env.REACT_APP_SITE_URL || window.location.origin).replace(/\/$/, '');
const DEFAULT_IMAGE = `${SITE_URL}/og-image.jpg`;

// ---------------------------------------------------------------- page meta
// "Meta tags" in the page's <head> tell search engines and social media what a page is about.

interface PageMeta {
  title: string;
  description: string;
  /** Private or error pages: keep them out of search results. */
  noindex?: boolean;
  image?: string;
}

/** Sets a <meta> tag in the page's <head>, creating it if it isn't there yet. */
function setMeta(attribute: 'name' | 'property', key: string, content: string) {
  // querySelector finds the first element matching a CSS selector, e.g. meta[name="description"].
  let tag = document.head.querySelector<HTMLMetaElement>(`meta[${attribute}="${key}"]`);
  if (!tag) {
    tag = document.createElement('meta');
    tag.setAttribute(attribute, key);
    document.head.appendChild(tag);
  }
  tag.content = content;
}

/** Sets the "canonical" link: the one official address of this page, for search engines. */
function setCanonical(href: string) {
  let link = document.head.querySelector<HTMLLinkElement>('link[rel="canonical"]');
  if (!link) {
    link = document.createElement('link');
    link.rel = 'canonical';
    document.head.appendChild(link);
  }
  link.href = href;
}

/** Sets the title, description, canonical link and social tags for the current page. */
// Every page calls this hook near the top, e.g. usePageMeta({ title: 'Cart', description: '...' }).
// "noindex = false" in the braces gives noindex a default value when the page leaves it out.
export function usePageMeta({ title, description, noindex = false, image }: PageMeta) {
  const { pathname } = useLocation();
  // Runs again whenever one of the values in the list at the end changes.
  useEffect(() => {
    const fullTitle = title === SITE_NAME ? title : `${title} | ${SITE_NAME}`;
    const url = `${SITE_URL}${pathname}`;
    document.title = fullTitle;
    setMeta('name', 'description', description);
    setMeta('name', 'robots', noindex ? 'noindex, nofollow' : 'index, follow');
    // "og:" tags are read by Facebook, LinkedIn and others when someone shares a link.
    setMeta('property', 'og:title', fullTitle);
    setMeta('property', 'og:description', description);
    setMeta('property', 'og:url', url);
    setMeta('property', 'og:image', image ? new URL(image, SITE_URL).href : DEFAULT_IMAGE);
    setMeta('name', 'twitter:title', fullTitle);
    setMeta('name', 'twitter:description', description);
    setCanonical(url);
  }, [title, description, noindex, image, pathname]);
}

// ---------------------------------------------------------------- browser storage

/** localStorage that never throws (private windows, blocked storage). */
export const storage = {
  get(key: string): string | null {
    try {
      return window.localStorage.getItem(key);
    } catch {
      return null;
    }
  },
  set(key: string, value: string) {
    try {
      window.localStorage.setItem(key, value);
    } catch {
      /* the page still works, it just asks again next time */
    }
  },
};

// ---------------------------------------------------------------- age gate
// Visitors must say they are old enough before they see the shop (see pages/AgeGate.tsx).
// The answer is remembered for 30 days in localStorage, as the time (in milliseconds) it was given.

const AGE_KEY = 'bacchus.ageConfirmed';
const AGE_VALID_DAYS = 30;
// Also remembered in memory, for browsers that block localStorage.
let ageConfirmedThisVisit = false;

/** True if the visitor has answered the age question within the last 30 days (or during this visit). */
export function isAgeConfirmed(): boolean {
  if (ageConfirmedThisVisit) return true;
  // Number(null) is 0, so "nothing saved" counts as not confirmed.
  const saved = Number(storage.get(AGE_KEY));
  // Date.now() is the current time in milliseconds; 30 days = 30 × 24 × 60 × 60 × 1000 ms.
  return saved > 0 && Date.now() - saved < AGE_VALID_DAYS * 24 * 60 * 60 * 1000;
}

/** Remembers that the visitor said they are old enough. */
export function confirmAge() {
  ageConfirmedThisVisit = true;
  storage.set(AGE_KEY, String(Date.now()));
}

/** The minimum age from the server's settings (20 until the answer arrives). */
export function useMinimumAge(): number {
  const [age, setAge] = useState(20);
  useEffect(() => {
    api
      .settings()
      .then((s) => setAge(s.minimumAge))
      // If the request fails, just keep 20.
      .catch(() => undefined);
  }, []);
  return age;
}

// ---------------------------------------------------------------- analytics

/**
 * Counts one page view per route change on our own server. No cookies, no ids, no third parties,
 * so no consent banner is needed for it. Visitors with Do Not Track or Global Privacy Control on are skipped.
 */
export function usePageViewTracking() {
  const { pathname } = useLocation();
  useEffect(() => {
    // "as Navigator & {...}" tells TypeScript that navigator may also have a globalPrivacyControl field.
    const nav = navigator as Navigator & { globalPrivacyControl?: boolean };
    if (nav.doNotTrack === '1' || nav.globalPrivacyControl) return;
    // Product pages are counted per product; strip anything unexpected.
    // The regular expression removes every character that is not a letter, digit, "/", "_" or "-".
    const path = pathname.replace(/[^A-Za-z0-9/_-]/g, '').slice(0, 200) || '/';
    // Fire and forget: if counting fails, the visitor shouldn't notice.
    api.pageView(path).catch(() => undefined);
  }, [pathname]);
}

// ---------------------------------------------------------------- misc

/** A `?next=` path inside this site, never another site (no open redirects). */
// After login the visitor is sent to "next". Without this check, a link like ?next=//evil.example
// could send them to another website.
export function safeNext(next: string | null, fallback: string): string {
  if (!next || !next.startsWith('/') || next.startsWith('//') || next.includes('\\')) return fallback;
  return next;
}

/**
 * True while a CSS media query matches, e.g. useMediaQuery('(max-width: 640px)') for small screens.
 * Updates automatically when the window is resized or the phone is turned.
 */
export function useMediaQuery(query: string): boolean {
  const get = () => (typeof window.matchMedia === 'function' ? window.matchMedia(query).matches : false);
  const [matches, setMatches] = useState(get);
  useEffect(() => {
    if (typeof window.matchMedia !== 'function') return;
    const list = window.matchMedia(query);
    const onChange = () => setMatches(list.matches);
    onChange();
    list.addEventListener('change', onChange);
    // The function returned from useEffect is the "clean-up": it runs when the component goes away,
    // so we stop listening.
    return () => list.removeEventListener('change', onChange);
  }, [query]);
  return matches;
}
