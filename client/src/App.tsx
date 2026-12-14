// The top of the React app: it sets up shared state (who is logged in, which language)
// and the "routes": which page component is shown for which address (URL) in the browser.
import React, { lazy, Suspense, useEffect } from 'react';
import { BrowserRouter as Router, Route, Routes, useLocation } from 'react-router-dom';
import { AuthProvider } from './auth';
import { CartProvider } from './CartContext';
import { LanguageProvider } from './i18n';
import Layout from './components/Layout';
import { RequireAge, RequireAuth } from './components/Guards';
import { Loading } from './components/ui';
import { usePageViewTracking } from './site';
import Landing from './pages/Landing';
import AgeGate from './pages/AgeGate';
import Home from './pages/Home';
import Products from './pages/Products';
import ProductDetails from './pages/ProductDetails';
import Campaigns from './pages/Campaigns';
import Login from './pages/Login';
import Register from './pages/Register';
import NotFound from './pages/NotFound';

// Pages most visitors never open are loaded on demand, which keeps the first download small.
// lazy(...) means the page's code is only downloaded the first time someone visits that page.
const Cart = lazy(() => import('./pages/Cart'));
const Checkout = lazy(() => import('./pages/Checkout'));
const OrderConfirmation = lazy(() => import('./pages/OrderConfirmation'));
const MyOrders = lazy(() => import('./pages/MyOrders'));
const Profile = lazy(() => import('./pages/Profile'));
const Staff = lazy(() => import('./pages/Staff'));
const Driver = lazy(() => import('./pages/Driver'));
const Admin = lazy(() => import('./pages/Admin'));
const Privacy = lazy(() => import('./pages/Privacy'));
const Terms = lazy(() => import('./pages/Terms'));

/** Scroll to the top on every page change, and count the page view. */
// React.FC = "function component": a function that returns what to draw. This one draws nothing (null);
// it only does work when the page changes.
const RouteEffects: React.FC = () => {
  // The current path, e.g. "/products/12".
  const { pathname } = useLocation();
  // useEffect runs the code after drawing, and again whenever a value in [pathname] changes.
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [pathname]);
  usePageViewTracking();
  return null;
};

// Small helpers that wrap a page in "guards" (see components/Guards.tsx):
// shop pages need the age question answered; customer pages also need the visitor to be logged in.
const shop = (page: React.ReactElement) => <RequireAge>{page}</RequireAge>;
const customer = (page: React.ReactElement) => (
  <RequireAge>
    <RequireAuth>{page}</RequireAuth>
  </RequireAge>
);

function App() {
  // The "providers" around everything share data with every page below them:
  // AuthProvider = the logged-in user, LanguageProvider = English or Swedish.
  return (
    <AuthProvider>
      <LanguageProvider>
      <Router>
        <RouteEffects />
        {/* While a lazy page is still downloading, show "Loading..." instead. */}
        <Suspense fallback={<div className="p-8"><Loading /></div>}>
          {/* Routes shows the first Route whose path matches the address. */}
          <Routes>
            {/* The landing page (the shop front picture) has no menu bar, so it sits outside the Layout. */}
            <Route path="/" element={<Landing />} />
            {/* Every page inside this Route gets the shared Layout: top bar, background and footer. */}
            <Route element={<CartProvider><Layout /></CartProvider>}>
              <Route path="/age-check" element={<AgeGate />} />
              <Route path="/shop" element={shop(<Home />)} />
              <Route path="/products" element={shop(<Products />)} />
              {/* ":id" is a placeholder: /products/12 shows product 12. */}
              <Route path="/products/:id" element={shop(<ProductDetails />)} />
              <Route path="/campaigns" element={shop(<Campaigns />)} />
              <Route path="/login" element={<Login />} />
              <Route path="/register" element={<Register />} />
              <Route path="/cart" element={customer(<Cart />)} />
              <Route path="/checkout" element={customer(<Checkout />)} />
              <Route path="/orders" element={customer(<MyOrders />)} />
              <Route path="/orders/:id/confirmation" element={customer(<OrderConfirmation />)} />
              <Route path="/profile" element={<RequireAuth><Profile /></RequireAuth>} />
              {/* Work pages: only users with one of the listed roles may see them. */}
              <Route path="/staff" element={<RequireAuth roles={['Distributor', 'Admin']} loginAs="staff"><Staff /></RequireAuth>} />
              <Route path="/driver" element={<RequireAuth roles={['Driver']} loginAs="driver"><Driver /></RequireAuth>} />
              <Route path="/admin" element={<RequireAuth roles={['Admin']} loginAs="staff"><Admin /></RequireAuth>} />
              <Route path="/privacy" element={<Privacy />} />
              <Route path="/terms" element={<Terms />} />
              {/* "*" matches any other address: the "page not found" page. */}
              <Route path="*" element={<NotFound />} />
            </Route>
          </Routes>
        </Suspense>
      </Router>
      </LanguageProvider>
    </AuthProvider>
  );
}

// "export default" lets index.tsx import this component with: import App from './App'.
export default App;
