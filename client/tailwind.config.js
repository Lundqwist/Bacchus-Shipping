// Settings for Tailwind CSS. Tailwind styles elements with short class names such as
// "bg-navy text-white p-4" (navy background, white text, padding) instead of separate CSS files.
/** @type {import('tailwindcss').Config} */
module.exports = {
  // The files Tailwind scans for class names. Only classes that are used end up in the final CSS file.
  content: ['./src/**/*.{js,jsx,ts,tsx}', './public/index.html'],
  theme: {
    // "extend" adds to Tailwind's built-in theme instead of replacing it.
    extend: {
      // Our own colour names. For example "bg-navy", "text-gold-dark" or "border-cream-dark" become usable.
      colors: {
        // Colours from the storefront picture. Text pairs are checked for WCAG AA contrast.
        navy: { DEFAULT: '#14213d', light: '#1f3260', dark: '#0c1428' },
        gold: { DEFAULT: '#d4af37', light: '#e9cf75', dark: '#8a6d12' },
        cream: { DEFAULT: '#fbf7ee', dark: '#f1e8d4' },
        wine: { DEFAULT: '#7f1d1d', light: '#9f2a2a' },
      },
      // "font-serif" uses the first of these fonts that the visitor's computer has.
      fontFamily: {
        serif: ['Georgia', 'Cambria', '"Times New Roman"', 'serif'],
      },
    },
  },
  plugins: [],
};
