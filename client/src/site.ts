import { useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { api } from './api';

export const SITE_NAME = 'Bacchus Shipping';
export const SITE_URL = (process.env.REACT_APP_SITE_URL || window.location.origin).replace(/\/$/, '');
const DEFAULT_IMAGE = `${SITE_URL}/og-image.jpg`;

// ---------------------------------------------------------------- page meta

interface PageMeta {
  title: string;
  description: string;
  /** Private or error pages: keep them out of search results. */
  noindex?: boolean;
  image?: string;
}

function setMeta(attribute: 'name' | 'property', key: string, content: string) {
  let tag = document.head.querySelector<HTMLMetaElement>(`meta[${attribute}="${key}"]`);
  if (!tag) {
    tag = document.createElement('meta');
    tag.setAttribute(attribute, key);
    document.head.appendChild(tag);
  }
  tag.content = content;
}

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
export function usePageMeta({ title, description, noindex = false, image }: PageMeta) {
  const { pathname } = useLocation();
  useEffect(() => {
    const fullTitle = title === SITE_NAME ? title : `${title} | ${SITE_NAME}`;
    const url = `${SITE_URL}${pathname}`;
    document.title = fullTitle;
    setMeta('name', 'description', description);
    setMeta('name', 'robots', noindex ? 'noindex, nofollow' : 'index, follow');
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

const AGE_KEY = 'bacchus.ageConfirmed';
const AGE_VALID_DAYS = 30;
let ageConfirmedThisVisit = false;

export function isAgeConfirmed(): boolean {
  if (ageConfirmedThisVisit) return true;
  const saved = Number(storage.get(AGE_KEY));
  return saved > 0 && Date.now() - saved < AGE_VALID_DAYS * 24 * 60 * 60 * 1000;
}

export function confirmAge() {
  ageConfirmedThisVisit = true;
  storage.set(AGE_KEY, String(Date.now()));
}

export function useMinimumAge(): number {
  const [age, setAge] = useState(20);
  useEffect(() => {
    api
      .settings()
      .then((s) => setAge(s.minimumAge))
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
    const nav = navigator as Navigator & { globalPrivacyControl?: boolean };
    if (nav.doNotTrack === '1' || nav.globalPrivacyControl) return;
    // Product pages are counted per product; strip anything unexpected.
    const path = pathname.replace(/[^A-Za-z0-9/_-]/g, '').slice(0, 200) || '/';
    api.pageView(path).catch(() => undefined);
  }, [pathname]);
}

// ---------------------------------------------------------------- misc

/** A `?next=` path inside this site, never another site (no open redirects). */
export function safeNext(next: string | null, fallback: string): string {
  if (!next || !next.startsWith('/') || next.startsWith('//') || next.includes('\\')) return fallback;
  return next;
}

export function useMediaQuery(query: string): boolean {
  const get = () => (typeof window.matchMedia === 'function' ? window.matchMedia(query).matches : false);
  const [matches, setMatches] = useState(get);
  useEffect(() => {
    if (typeof window.matchMedia !== 'function') return;
    const list = window.matchMedia(query);
    const onChange = () => setMatches(list.matches);
    onChange();
    list.addEventListener('change', onChange);
    return () => list.removeEventListener('change', onChange);
  }, [query]);
  return matches;
}
