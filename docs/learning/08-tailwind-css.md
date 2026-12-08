# 8. Tailwind CSS

## What it is

**Tailwind CSS 3** is a *utility-first* CSS framework: instead of writing a class like `.product-card` in a CSS
file, you put many small classes straight on the element. The product card in
[`ProductCard.tsx`](../../client/src/components/ProductCard.tsx#L72-L78):

```tsx
<div className="p-4 pb-0">
  <p className="text-xs font-semibold uppercase tracking-wide text-gold-dark">{categoryName(product)}</p>
  <h3 className="font-serif text-lg font-bold text-navy group-hover:underline">{product.name}</h3>
  <p className="mt-1 text-sm text-slate-700">
    {product.volumeMl} ml · {product.alcoholPercent > 0 ? `${abv(product.alcoholPercent)}%` : t('Alcohol-free')}
  </p>
</div>
```

`p-4` = padding 1 rem, `text-xs` = small text, `uppercase tracking-wide` = capitals with a little letter spacing,
`text-gold-dark` = our own colour, `group-hover:underline` = underline when the mouse is anywhere over the card.
When building, Tailwind scans the code and puts **only the classes we use** into the final CSS file.

## Why we used it

- **No naming and no switching files:** the look is next to the markup it styles.
- **A built-in design system:** fixed steps for spacing, sizes and colours, so pages look consistent without effort.
- **Responsive by prefix:** `sm:`, `md:`, `lg:` instead of writing media queries.
- **Small CSS:** unused classes never ship (our whole stylesheet is a few KB gzipped).
- It came with our template, and CRA 5 runs Tailwind through its built-in PostCSS as soon as
  `tailwind.config.js` exists.

Drawbacks to know: long `className` strings, and you have to learn the class names. Alternatives: plain CSS or CSS
Modules, **Bootstrap** (ready-made components, more "Bootstrap look"), Sass, CSS-in-JS (styled-components), or a
component library (MUI, Chakra).

## How we use it

### Theme

[`client/tailwind.config.js`](../../client/tailwind.config.js): our own colours from the shop front picture, added
with `extend` so Tailwind's own colours stay:

```js
module.exports = {
  // The files Tailwind scans for class names. Only classes that are used end up in the final CSS file.
  content: ['./src/**/*.{js,jsx,ts,tsx}', './public/index.html'],
  theme: {
    extend: {
      colors: {
        // Colours from the storefront picture. Text pairs are checked for WCAG AA contrast.
        navy: { DEFAULT: '#14213d', light: '#1f3260', dark: '#0c1428' },
        gold: { DEFAULT: '#d4af37', light: '#e9cf75', dark: '#8a6d12' },
        cream: { DEFAULT: '#fbf7ee', dark: '#f1e8d4' },
        wine: { DEFAULT: '#7f1d1d', light: '#9f2a2a' },
      },
      fontFamily: {
        serif: ['Georgia', 'Cambria', '"Times New Roman"', 'serif'],
      },
    },
  },
  plugins: [],
};
```

That gives classes like `bg-navy`, `text-gold-dark`, `border-cream-dark` and `font-serif`. A slash adds
transparency: `text-cream/90`, `border-navy/30`.

Because Tailwind only finds **whole class names** in the code, never build a class from pieces
(`'bg-' + colour`): write the full name, as in `stock === 0 ? 'text-wine' : 'text-green-800'`.

### Our own CSS

[`client/src/index.css`](../../client/src/index.css):

```css
@tailwind base;
@tailwind components;
@tailwind utilities;

@layer base {
  body {
    /* @apply uses Tailwind classes inside CSS: cream background, dark text, smoother letters. */
    @apply bg-cream text-slate-900 antialiased;
  }
  /* A clear gold outline around whatever has keyboard focus, for people who use the Tab key. */
  :focus-visible {
    outline: 3px solid #d4af37;
    outline-offset: 2px;
  }
}
```

Plain CSS where utilities would be clumsy: `.site-backdrop` (the fixed interior picture with a cream veil), the
landing page hotspots, and `.content-panel`, the see-through panel under every page
([`index.css`](../../client/src/index.css#L44-L52)):

```css
.content-panel {
  background: rgba(251, 247, 238, 0.6);
  border-radius: 1rem;
  box-shadow: 0 10px 30px rgba(12, 20, 40, 0.25);
  -webkit-backdrop-filter: blur(6px);
  backdrop-filter: blur(6px);
}
```

### Reused class strings

[`components/ui.tsx`](../../client/src/components/ui.tsx#L14-L27) keeps the button and field classes in one place,
so every page's main button looks the same:

```tsx
export const primaryButton =
  'inline-flex items-center justify-center gap-2 rounded-md bg-navy px-5 py-2.5 font-semibold text-cream shadow-sm hover:bg-navy-light focus:outline-none focus-visible:ring-4 focus-visible:ring-gold disabled:cursor-not-allowed disabled:opacity-60';
export const card = 'rounded-lg border border-cream-dark bg-white shadow-sm';
```

Used like `<Link to="/shop" className={primaryButton}>` or combined with a template string:
`` className={`${card} flex flex-col overflow-hidden`} ``.

### Responsive

Mobile first: classes without a prefix are for phones, `sm:`, `md:`, `lg:` and `xl:` add the bigger layouts. The
drinks page ([`Products.tsx`](../../client/src/pages/Products.tsx#L122-L154)) puts the filters in a side column from
`lg` up, and folds them away behind a button on small screens:

```tsx
<div className="grid gap-8 lg:grid-cols-[16rem_1fr]">
  <aside aria-label={t('Filters')} className="space-y-5">
    ...
    <button type="button" className="... lg:hidden" aria-expanded={showFilters} onClick={() => setShowFilters((s) => !s)}>
      {showFilters ? t('Hide filters') : t('Filters and sorting')}
    </button>
    <div id="more-filters" className={`space-y-5 ${showFilters ? '' : 'hidden'} lg:block`}>
```

and the product grid grows from one column to two and three
(`grid gap-6 sm:grid-cols-2 xl:grid-cols-3`). `lg:grid-cols-[16rem_1fr]` is an *arbitrary value*: square brackets
let you use any CSS value Tailwind has no class for.
