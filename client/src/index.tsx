// The starting point of the React app (the website the visitor sees).
// The browser loads public/index.html, which has an empty <div id="root">; this file fills it with the app.
import React from 'react';
import ReactDOM from 'react-dom/client';
// Importing a CSS file adds its styles to the page (Tailwind CSS plus our own styles).
import './index.css';
import App from './App';

// Find the empty <div id="root"> and let React take control of it.
// "as HTMLElement" tells TypeScript we are sure the element exists.
const root = ReactDOM.createRoot(document.getElementById('root') as HTMLElement);

// Draw the whole app inside it. StrictMode adds extra checks that warn about mistakes while developing
// (it does nothing in the finished, built site).
root.render(
  <React.StrictMode>
    <App />
  </React.StrictMode>
);
