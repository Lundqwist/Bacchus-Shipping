// "i18n" is short for "internationalization" (i + 18 letters + n): showing the site in more than one language.
import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import sv from './sv';

// Own storage helpers (not site.ts): api.ts imports this module, and site.ts imports api.ts.
// localStorage keeps small pieces of text in the browser, even after it is closed.
// try/catch: some browsers (e.g. in private mode) refuse localStorage; then we just carry on without it.
const storage = {
  get: (key: string) => {
    try {
      return window.localStorage.getItem(key);
    } catch {
      return null;
    }
  },
  set: (key: string, value: string) => {
    try {
      window.localStorage.setItem(key, value);
    } catch {
      /* the choice just isn't remembered */
    }
  },
};

/**
 * English / Swedish. The English text in the code is the key; src/sv.ts holds the Swedish for each one.
 * Text without a Swedish entry falls back to English, so a missed string shows in English rather than breaking.
 * Placeholders: t('Only {n} left', { n: 3 }).
 */
// A "type" that can only be one of these two texts.
export type Lang = 'en' | 'sv';

// The name under which the chosen language is saved in localStorage.
const KEY = 'bacchus.language';

/** The language to start with: the saved choice, or else the browser's own language. */
function initialLanguage(): Lang {
  const saved = storage.get(KEY);
  if (saved === 'en' || saved === 'sv') return saved;
  // "?." stops with undefined instead of crashing if navigator.language is missing.
  return navigator.language?.toLowerCase().startsWith('sv') ? 'sv' : 'en';
}

// The language in use right now. "let" because it changes when the visitor switches language.
let current: Lang = initialLanguage();

/** The current language ("en" or "sv"). */
export const getLang = (): Lang => current;

/** Date and number formats for the current language. */
export const locale = () => (current === 'sv' ? 'sv-SE' : 'en-GB');

/**
 * Translates a text. In English it returns the text itself; in Swedish it looks it up in sv.ts.
 * @param vars values for the {placeholders}, e.g. { n: 3 } fills in {n}.
 */
export function t(text: string, vars?: Record<string, string | number>): string {
  // "a ?? b" gives b when a is null or undefined (here: no Swedish text found).
  let result = current === 'sv' ? sv[text] ?? text : text;
  if (vars) {
    // Replace every {name} with its value. split + join replaces all occurrences, not just the first.
    for (const [name, value] of Object.entries(vars)) {
      result = result.split(`{${name}}`).join(String(value));
    }
  }
  return result;
}

/** A database text with an optional Swedish version: the Swedish one when Swedish is chosen and it is filled in. */
export const pick = (english: string, swedish?: string | null): string =>
  current === 'sv' && swedish && swedish.trim() ? swedish : english;

interface LanguageState {
  lang: Lang;
  setLang: (lang: Lang) => void;
}

// Shares the language and a way to change it with every component.
const LanguageContext = createContext<LanguageState>({ lang: current, setLang: () => undefined });

/**
 * Changing the language remounts the pages below, so every text, date and API answer
 * (error messages, checkout problems) is loaded again in the new language.
 */
export const LanguageProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [lang, setLangState] = useState<Lang>(current);

  // Tell the browser (and screen readers) which language the page is in: <html lang="sv">.
  useEffect(() => {
    document.documentElement.lang = lang;
  }, [lang]);

  const setLang = useCallback((next: Lang) => {
    current = next;
    storage.set(KEY, next);
    setLangState(next);
  }, []);

  // key={lang}: when the key changes, React throws away everything inside and builds it again from scratch.
  return (
    <LanguageContext.Provider value={{ lang, setLang }}>
      <React.Fragment key={lang}>{children}</React.Fragment>
    </LanguageContext.Provider>
  );
};

/** Use this in a component to read or change the language. */
export const useLanguage = () => useContext(LanguageContext);

/** "Svenska" while the site is in English, "English" while it is in Swedish. */
export const LanguageButton: React.FC<{ className?: string }> = ({ className = '' }) => {
  const { lang, setLang } = useLanguage();
  // The language the button switches TO.
  const other: Lang = lang === 'en' ? 'sv' : 'en';
  return (
    <button
      type="button"
      onClick={() => setLang(other)}
      // The text between `backticks` is a "template string": ${className} puts the extra classes in.
      className={`inline-flex items-center gap-1.5 rounded-md border border-gold/60 px-3 py-1.5 text-sm font-medium text-cream hover:bg-navy-light hover:text-gold-light ${className}`}
      // aria-label is read out by screen readers instead of the visible text.
      aria-label={other === 'sv' ? 'Byt språk till svenska' : 'Switch language to English'}
      lang={other}
    >
      {/* A small globe icon, drawn with SVG. aria-hidden: screen readers skip it. */}
      <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
        <circle cx="12" cy="12" r="10" />
        <path d="M2 12h20M12 2a15 15 0 0 1 0 20M12 2a15 15 0 0 0 0 20" />
      </svg>
      {other === 'sv' ? 'Svenska' : 'English'}
    </button>
  );
};
