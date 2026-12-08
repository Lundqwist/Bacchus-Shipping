# 9. English and Swedish

## What it is

**Internationalisation (i18n):** making the app able to show more than one language. In Bacchus Shipping the whole
site switches between English and Swedish, and the translation happens in three places:

| Layer | Where | How |
|---|---|---|
| Page texts | [`i18n.tsx`](../../client/src/i18n.tsx), [`sv.ts`](../../client/src/sv.ts) | `t('English text')` looks up the Swedish in `sv.ts` |
| API messages | [`Localization.cs`](../../server/Services/Localization.cs), [`SwedishText.cs`](../../server/Services/SwedishText.cs) | `Text.T("English text")`, language from the `Accept-Language` header |
| Shop data | `NameSv`, `DescriptionSv` columns | Staff write both; an empty Swedish text falls back to English |

## Why we used it (the way we did)

- The customers are in Sweden, and the course project brief asked for it.
- **English text as the key** (`t('Only {n} left', { n })`) keeps the code readable, and a missing translation
  simply shows English instead of a key like `cart.stockWarning`.
- **Small and our own:** no library to learn for two languages.

Alternatives: **react-i18next** / **FormatJS** in React, `.resx` resource files with `IStringLocalizer` in
ASP.NET Core, or a translation table in the database. They pay off with many languages or professional
translators.

## How we use it

### Client: `t()` and `sv.ts`

[`sv.ts`](../../client/src/sv.ts) maps each English text to its Swedish:

```ts
const sv: Record<string, string> = {
  'Home': 'Hem',
  'Drinks': 'Drycker',
  'Cart': 'Varukorg',
  ...
  'Only {n} left': 'Bara {n} kvar',
```

and `t()` looks the text up and fills in the placeholders
([`i18n.tsx`](../../client/src/i18n.tsx#L57-L71)):

```ts
export function t(text: string, vars?: Record<string, string | number>): string {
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
```

In a component ([`ProductCard.tsx`](../../client/src/components/ProductCard.tsx#L23-L30),
[`Campaigns.tsx`](../../client/src/pages/Campaigns.tsx#L51-L53)):

```tsx
<span className="text-sm text-amber-800">{t('Only {n} left', { n: stock })}</span>

<h2 className="mt-1 font-serif text-2xl font-bold text-navy">{pick(c.name, c.nameSv)}</h2>
```

**To translate a new text:** write it in English in the component with `t('...')`, then add the same English text
with its Swedish to `sv.ts`.

### Client: choosing the language

`LanguageProvider` ([`i18n.tsx`](../../client/src/i18n.tsx#L85-L105)) keeps the language in React context and in
`localStorage`; the first visit follows the browser's language. Changing it rebuilds every page below, so all
texts and API answers come again in the new language:

```tsx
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
```

Prices are always Swedish kronor (`Intl.NumberFormat('sv-SE', …)`); dates and decimal commas follow the chosen
language through `locale()` (`'sv-SE'` or `'en-GB'`).

### Client → server

`request()` in [`api.ts`](../../client/src/api.ts#L192-L230) sends the language with every call:

```ts
'Accept-Language': getLang(),
```

### Server: one flag per request

`LanguageMiddleware`, the **first** step in the pipeline, reads that header
([`Localization.cs`](../../server/Services/Localization.cs#L55-L64)):

```csharp
public async Task Invoke(HttpContext context)
{
    var header = context.Request.Headers.AcceptLanguage.ToString();
    Text.Swedish = header.TrimStart().StartsWith("sv", StringComparison.OrdinalIgnoreCase);
    // Answers differ by language, so caches must keep one copy per language.
    context.Response.Headers.Append("Vary", "Accept-Language");
    await _next(context);
}
```

`Text.Swedish` is stored in an `AsyncLocal<bool>`: each request has its own value even though many run at the
same time, and the thread's culture (number and date formatting) is left alone. The helpers
([`Localization.cs`](../../server/Services/Localization.cs#L30-L41)):

```csharp
public static string T(string english) =>
    Swedish && SwedishText.Messages.TryGetValue(english, out var swedish) ? swedish : english;

public static string F(string englishFormat, params object[] args) =>
    string.Format(CultureInfo.InvariantCulture, T(englishFormat), args);

public static string Pick(string english, string swedish) =>
    Swedish && !string.IsNullOrWhiteSpace(swedish) ? swedish : english;
```

[`SwedishText.cs`](../../server/Services/SwedishText.cs) is a dictionary keyed by the English:

```csharp
["Wrong username or password."] = "Fel användarnamn eller lösenord.",
["You must be at least {0} years old to shop with us."] = "Du måste ha fyllt {0} år för att handla hos oss.",
["Your cart is empty."] = "Din varukorg är tom.",
```

So `Text.F("Only {0} of {1} left.", stock, name)` in `OrderService` comes back in the customer's language. Even the
validation messages from `[Required(ErrorMessage = ...)]` are translated, through `ShopStringLocalizer`, which is
registered in `Startup` with `AddDataAnnotationsLocalization` (topic 4).

### Database texts

Categories, product descriptions, campaigns and delivery zones have Swedish columns (`NameSv`, `DescriptionSv`),
filled in by [`SeedData.cs`](../../server/Models/SeedData.cs):

```csharp
new Category { Id = 2, Name = "Wine", NameSv = "Vin" },
new DeliveryZone { Id = 1, Name = "Stockholm inner city", NameSv = "Stockholms innerstad", PostalCodePrefix = "11", ... },
```

Product names are brand names and stay the same. The catalogue endpoints send both columns and the client picks
with `pick()`; where the server builds the text itself, such as an order's zone and campaign name in `OrderView`
or the minimum-order message, it picks with `Text.Pick`.

The test `Swedish_requests_get_Swedish_messages_and_Swedish_database_texts` in
[`RulesTests.cs`](../../tests/BacchusShipping.Tests/RulesTests.cs) checks both.
