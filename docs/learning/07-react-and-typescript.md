# 7. React and TypeScript

## What it is

- **React 18:** a library for building the UI from **components** (functions that return JSX). When a component's
  **state** changes, React redraws it.
- **TypeScript 4.9:** JavaScript with types, checked while you write.
- **React Router 6:** shows a page component for each URL without reloading the page (a single-page app).
- **Create React App (CRA, `react-scripts` 5):** the build tool: dev server, bundling, `npm run build`.

The versions are in [`client/package.json`](../../client/package.json).

## Why we used it

- React is the most used frontend library, and the frontend half of the course.
- **TypeScript types mirror the C# classes** (`Product`, `Order`… in `api.ts`), so a renamed field breaks the
  build instead of the page.
- **CRA** came with our template and needs no configuration.

Alternatives: **Vite** (the modern replacement for CRA, much faster), Next.js (React with server rendering), Vue,
Angular, Blazor (C# in the browser).

## How we use it

### Routing

[`App.tsx`](../../client/src/App.tsx#L57-L101): providers around everything, then one `<Route>` per page. Small
helpers wrap pages in **guards**:

```tsx
const shop = (page: React.ReactElement) => <RequireAge>{page}</RequireAge>;
const customer = (page: React.ReactElement) => (
  <RequireAge>
    <RequireAuth>{page}</RequireAuth>
  </RequireAge>
);

function App() {
  return (
    <AuthProvider>
      <LanguageProvider>
      <Router>
        <RouteEffects />
        <Suspense fallback={<div className="p-8"><Loading /></div>}>
          <Routes>
            <Route path="/" element={<Landing />} />
            <Route element={<Layout />}>
              <Route path="/shop" element={shop(<Home />)} />
              <Route path="/products/:id" element={shop(<ProductDetails />)} />
              <Route path="/cart" element={customer(<Cart />)} />
              <Route path="/staff" element={<RequireAuth roles={['Distributor', 'Admin']} loginAs="staff"><Staff /></RequireAuth>} />
              ...
              <Route path="*" element={<NotFound />} />
            </Route>
          </Routes>
        </Suspense>
      </Router>
      </LanguageProvider>
    </AuthProvider>
  );
}
```

`<Route element={<Layout />}>` without a path gives every page inside it the same top bar, background and footer;
the landing page sits outside it.

Rarely used pages are **lazy-loaded**, so their code is downloaded only when needed and the first page loads faster
([`App.tsx`](../../client/src/App.tsx#L23-L32)):

```tsx
const Cart = lazy(() => import('./pages/Cart'));
const Checkout = lazy(() => import('./pages/Checkout'));
const Staff = lazy(() => import('./pages/Staff'));
```

### Guards

[`Guards.tsx`](../../client/src/components/Guards.tsx#L48-L63): `RequireAuth` sends visitors to the login page
with `?next=` so they come back, and checks the role:

```tsx
export const RequireAuth: React.FC<{ children: React.ReactElement; roles?: Role[]; loginAs?: string }> = ({
  children,
  roles,
  loginAs,
}) => {
  const { user, loading } = useAuth();
  const location = useLocation();
  // Still asking the server who is logged in: wait instead of sending them to the login page too early.
  if (loading) return <Loading />;
  if (!user) {
    const as = loginAs ? `&as=${loginAs}` : '';
    return <Navigate to={`/login?next=${nextParam(location)}${as}`} replace />;
  }
  if (roles && !roles.includes(user.role)) return <NoAccess roles={roles} />;
  return children;
};
```

`RequireAge` does the same for the "Are you of legal drinking age?" question.

### State with hooks

`useState` keeps a value between redraws; `useEffect` runs code after drawing, and again when its dependencies
change. The drinks page loads products whenever the filters in the address change
([`Products.tsx`](../../client/src/pages/Products.tsx#L55-L78)):

```tsx
useEffect(() => {
  // If the filters change again before this answer arrives, "cancelled" becomes true (see the clean-up
  // at the end) and the old, out-of-date answer is ignored.
  let cancelled = false;
  setLoading(true);
  api
    .getProducts({
      search: params.get('q') ?? undefined,
      categoryId,
      minPrice: num(params.get('minPrice')),
      maxPrice: num(params.get('maxPrice')),
      inStockOnly: params.get('inStock') === '1' || undefined,
      sort: params.get('sort') ?? 'name',
      ...
    })
    .then((data) => !cancelled && (setProducts(data), setError('')))
    .catch((e: Error) => !cancelled && setError(e.message))
    .finally(() => !cancelled && setLoading(false));
  return () => {
    cancelled = true;
  };
}, [params, categoryId]);
```

The filters live in the URL (`?q=gin&inStock=1`), so a filtered list can be bookmarked or shared.

### Shared state with context

[`auth.tsx`](../../client/src/auth.tsx#L24-L70): `AuthProvider` holds the signed-in user and restores it from the
cookie when the page loads. Any component calls `useAuth()` instead of passing the user down through every
component ("prop drilling"):

```tsx
export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);

  // Restore the session from the auth cookie on page load.
  useEffect(() => {
    api
      .me()
      .then(setUser)
      .catch(() => setUser(null))
      .finally(() => setLoading(false));
  }, []);
  ...
  return (
    <AuthContext.Provider value={{ user, loading, login, register, logout, setUser }}>{children}</AuthContext.Provider>
  );
};

export function useAuth(): AuthState {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>');
  return context;
}
```

`LanguageProvider` in [`i18n.tsx`](../../client/src/i18n.tsx) works the same way for the language (topic 9).

### One place for the API

[`api.ts`](../../client/src/api.ts) has three parts.

**Types that match the C# classes** ([`api.ts`](../../client/src/api.ts#L12-L43)):

```ts
export type Role = 'Customer' | 'Distributor' | 'Driver' | 'Admin';

export interface Product {
  id: number;
  categoryId: number;
  category?: Category;
  name: string;
  price: number;
  stock: number;
  isActive: boolean;
  isFeatured: boolean;
  brand: string | null;
  ...
}

// What staff can edit: the Product without the fields they may not set.
export type ProductInput = Omit<Product, 'id' | 'category' | 'barcode' | 'sourceUrl' | 'imageCredit' | 'isFeatured'>;
```

**One `request<T>()` helper** ([`api.ts`](../../client/src/api.ts#L192-L230)) that sends the cookie and the language
and turns error answers into an `ApiError` with a readable message:

```ts
async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch(path, {
      method,
      credentials: 'same-origin',
      headers: {
        Accept: 'application/json',
        'Accept-Language': getLang(),
        ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new ApiError(t('Could not reach the shop. Check your connection and try again.'), 0);
  }

  const text = await response.text();
  let data: any;
  try {
    data = text ? JSON.parse(text) : undefined;
  } catch {
    data = undefined;
  }

  if (!response.ok) {
    throw new ApiError(errorMessage(data, response.status), response.status);
  }
  return data as T;
}
```

**An `api` object** with one function per endpoint. Pages never call `fetch` themselves:

```ts
getProducts: (filters: ProductFilters = {}) => request<Product[]>('GET', `/api/products${query({ ...filters })}`),
getProduct: (id: number) => request<Product>('GET', `/api/products/${id}`),
addToCart: (productId: number, quantity = 1) => request<CartItem>('POST', '/api/cart', { productId, quantity }),
```

### Dev proxy

[`setupProxy.js`](../../client/src/setupProxy.js): `/api`, `/sitemap.xml` and `/robots.txt` go to the API on port
5110, so the cookie works without CORS. `API_URL` lets a second copy run side by side. The port 3110 itself comes
from [`client/.env`](../../client/.env) (`PORT=3110`).

### Page metadata

[`site.ts`](../../client/src/site.ts#L50-L68): `usePageMeta` sets the title, description, `robots` and social
tags per page:

```tsx
usePageMeta({
  title: category ? t('{category} delivered', { category: categoryName }) : t('All drinks'),
  description: ...,
});
```
