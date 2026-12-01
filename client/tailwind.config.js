/** @type {import('tailwindcss').Config} */
module.exports = {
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
