# 9. English and Swedish

## What it is

**Internationalisation (i18n):** making the app able to show more than one language. In Bacchus Shipping the whole
site switches between English and Swedish, and the translation happens in three places:

| Layer | Where | How |
|---|---|---|
| Page texts | [`i18n.tsx`](../../client/src/i18n.tsx), [`sv.ts`](../../client/src/sv.ts) | `t('English text')` looks up the Swedish in `sv.ts` |
| API messages | [`Localization.cs`](../../server/Services/Localization.cs), [`SwedishText.cs`](../../server/Services/SwedishText.cs) | `Text.T("English text")`, language from the `Accept-Language` header |
| Shop data | `NameSv`, `DescriptionSv` columns | Staff write both; empty Swedish falls back to English |

## Why we used it (the way we did)

- The customers are in Sweden, and the course project brief asked for it.
- **English text as the key** (`t('Only {n} left', { n })`) keeps the code readable, and a missing translation
  simply shows English instead of a key like `cart.stockWarning`.
- **Small and our own:** no library to learn for two languages.

Alternatives: **react-i18next** / **FormatJS** in React, `.resx` resource files with `IStringLocalizer` in
ASP.NET Core, or a translation table in the database. They pay off with many languages or professional
translators.

## How we use it

**Client:** `LanguageProvider` keeps the current language in React context and in `localStorage`; the first visit
follows the browser's language. `t()` replaces `{n}`-style placeholders. Prices are always Swedish kronor
(`Intl.NumberFormat('sv-SE', …)`); dates follow the chosen language (`toLocaleString(locale(), …)`).

**Client → server:** `request()` in `api.ts` sends `Accept-Language: sv` or `en` with every call.

**Server:** `LanguageMiddleware` (first in the pipeline) reads that header and sets the current culture. Error
messages, rate-limit messages and even validation messages from `[Required]` (through `ShopStringLocalizer`) come
back in the same language. It also adds `Vary: Accept-Language` so caches keep the two answers apart.

**Database:** categories, product descriptions, campaigns and zones have Swedish columns (migration
`SwedishTexts`). The API picks the right one for the request's language.
