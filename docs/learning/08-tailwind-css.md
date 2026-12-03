# 8. Tailwind CSS

## What it is

**Tailwind** is a *utility-first* CSS framework: instead of writing a class like `.product-card` in a CSS file, you
put many small classes straight on the element:

```tsx
<div className="rounded-lg bg-white p-4 shadow md:p-6">
```

`rounded-lg` = rounded corners, `bg-white` = white background, `p-4` = padding 1 rem, `shadow` = a shadow,
`md:p-6` = more padding from 768 px wide. When building, Tailwind scans the code and puts **only the classes we
use** into the final CSS file.

## Why we used it

- **No naming and no switching files:** the look is next to the markup it styles.
- **A built-in design system:** fixed steps for spacing, sizes and colours, so pages look consistent without effort.
- **Responsive by prefix:** `sm:`, `md:`, `lg:` instead of writing media queries.
- **Small CSS:** unused classes never ship (our whole stylesheet is a few KB gzipped).
- It came with our template and works with CRA through PostCSS.

Drawbacks to know: long `className` strings, and you have to learn the class names. Alternatives: plain CSS or CSS
Modules, **Bootstrap** (ready-made components, more "Bootstrap look"), Sass, CSS-in-JS (styled-components), or a
component library (MUI, Chakra).

## How we use it

**Theme** ([`client/tailwind.config.js`](../../client/tailwind.config.js)): our own colours from the shop front
picture, added with `extend` so Tailwind's own colours stay:

```js
colors: {
  navy: { DEFAULT: '#14213d', light: '#1f3260', dark: '#0c1428' },
  gold: { DEFAULT: '#d4af37', light: '#e9cf75', dark: '#8a6d12' },
  cream: { DEFAULT: '#fbf7ee', dark: '#f1e8d4' },
  wine: { DEFAULT: '#7f1d1d', light: '#9f2a2a' },
},
```

That gives classes like `bg-navy`, `text-gold-dark`, `border-cream-dark`. `content: ['./src/**/*.{js,jsx,ts,tsx}', ...]`
tells Tailwind where to look for class names.

**Our own CSS** ([`client/src/index.css`](../../client/src/index.css)):

- `@tailwind base; @tailwind components; @tailwind utilities;` are replaced by Tailwind's CSS at build time.
- `@layer base { body { @apply bg-cream text-slate-900 antialiased; } }` uses Tailwind classes inside CSS.
- A gold `:focus-visible` outline for keyboard users.
- Plain CSS where utilities would be clumsy: `.site-backdrop` (the fixed interior picture with a cream veil),
  `.content-panel` (60% see-through, `backdrop-filter: blur(6px)`), and the landing page hotspots.

**Reused class strings** ([`components/ui.tsx`](../../client/src/components/ui.tsx)): constants such as
`primaryButton` hold the button classes once, so every page's main button looks the same.

**Responsive:** mobile first: classes without a prefix are for phones, `md:` and `lg:` add the desktop layout
(for example the filters on the drinks page fold away on small screens).
