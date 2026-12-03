# 7. React and TypeScript

## What it is

- **React 18:** a library for building the UI from **components** (functions that return JSX). When a component's
  **state** changes, React redraws it.
- **TypeScript:** JavaScript with types, checked while you write.
- **React Router 6:** shows a page component for each URL without reloading the page (a single-page app).
- **Create React App (CRA, `react-scripts`):** the build tool: dev server, bundling, `npm run build`.

## Why we used it

- React is the most used frontend library, and the frontend half of the course.
- **TypeScript types mirror the C# classes** (`Product`, `Order`… in `api.ts`), so a renamed field breaks the
  build instead of the page.
- **CRA** came with our template and needs no configuration.

Alternatives: **Vite** (the modern replacement for CRA, much faster; lundqwist.se uses it), Next.js (React with
server rendering), Vue, Angular, Blazor (C# in the browser).

## How we use it

**Routing** ([`App.tsx`](../../client/src/App.tsx)): one `<Route>` per page, wrapped in providers:

```tsx
<AuthProvider><LanguageProvider><Router> ... <Route path="/products" element={<RequireAge><Products /></RequireAge>} /> ...
```

Rarely used pages are **lazy-loaded** (`const Cart = lazy(() => import('./pages/Cart'))`), so their code is
downloaded only when needed and the first page loads faster.

**Guards** ([`Guards.tsx`](../../client/src/components/Guards.tsx)): `RequireAge` sends you to the age question
first; `RequireAuth` to the login page (with `?next=` so you come back), and checks the role.

**State with hooks** (for example [`Products.tsx`](../../client/src/pages/Products.tsx)):

```tsx
const [products, setProducts] = useState<Product[]>([]);
const [loading, setLoading] = useState(true);
useEffect(() => { /* fetch when the filters change */ }, [/* dependencies */]);
```

`useState` keeps a value between redraws; `useEffect` runs code after drawing, here to fetch data, again when its
dependencies change.

**Shared state with context** ([`auth.tsx`](../../client/src/auth.tsx), [`i18n.tsx`](../../client/src/i18n.tsx)):
`AuthProvider` holds the signed-in user; any component calls `useAuth()` instead of passing the user down through
every component ("prop drilling").

**One place for the API** ([`api.ts`](../../client/src/api.ts)): types, one `request<T>()` helper (sends cookies and
`Accept-Language`, turns error answers into readable messages) and an `api` object with one function per endpoint.
Pages never call `fetch` themselves.

**Dev proxy** ([`setupProxy.js`](../../client/src/setupProxy.js)): `/api`, `/sitemap.xml` and `/robots.txt` go to
the API on port 5110, so the cookie works without CORS.

**Page metadata** ([`site.ts`](../../client/src/site.ts)): `usePageMeta` sets title, description and social tags per
page.
