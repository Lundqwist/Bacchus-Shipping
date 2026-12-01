import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import sv from './sv';

// Own storage helpers (not site.ts): api.ts imports this module, and site.ts imports api.ts.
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
export type Lang = 'en' | 'sv';

const KEY = 'bacchus.language';

function initialLanguage(): Lang {
  const saved = storage.get(KEY);
  if (saved === 'en' || saved === 'sv') return saved;
  return navigator.language?.toLowerCase().startsWith('sv') ? 'sv' : 'en';
}

let current: Lang = initialLanguage();

export const getLang = (): Lang => current;

/** Date and number formats for the current language. */
export const locale = () => (current === 'sv' ? 'sv-SE' : 'en-GB');

export function t(text: string, vars?: Record<string, string | number>): string {
  let result = current === 'sv' ? sv[text] ?? text : text;
  if (vars) {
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

const LanguageContext = createContext<LanguageState>({ lang: current, setLang: () => undefined });

/**
 * Changing the language remounts the pages below, so every text, date and API answer
 * (error messages, checkout problems) is loaded again in the new language.
 */
export const LanguageProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [lang, setLangState] = useState<Lang>(current);

  useEffect(() => {
    document.documentElement.lang = lang;
  }, [lang]);

  const setLang = useCallback((next: Lang) => {
    current = next;
    storage.set(KEY, next);
    setLangState(next);
  }, []);

  return (
    <LanguageContext.Provider value={{ lang, setLang }}>
      <React.Fragment key={lang}>{children}</React.Fragment>
    </LanguageContext.Provider>
  );
};

export const useLanguage = () => useContext(LanguageContext);

/** "Svenska" while the site is in English, "English" while it is in Swedish. */
export const LanguageButton: React.FC<{ className?: string }> = ({ className = '' }) => {
  const { lang, setLang } = useLanguage();
  const other: Lang = lang === 'en' ? 'sv' : 'en';
  return (
    <button
      type="button"
      onClick={() => setLang(other)}
      className={`inline-flex items-center gap-1.5 rounded-md border border-gold/60 px-3 py-1.5 text-sm font-medium text-cream hover:bg-navy-light hover:text-gold-light ${className}`}
      aria-label={other === 'sv' ? 'Byt språk till svenska' : 'Switch language to English'}
      lang={other}
    >
      <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
        <circle cx="12" cy="12" r="10" />
        <path d="M2 12h20M12 2a15 15 0 0 1 0 20M12 2a15 15 0 0 0 0 20" />
      </svg>
      {other === 'sv' ? 'Svenska' : 'English'}
    </button>
  );
};
