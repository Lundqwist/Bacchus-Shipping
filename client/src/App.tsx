import React, { lazy, Suspense, useEffect } from 'react';
import { BrowserRouter as Router, Route, Routes, useLocation } from 'react-router-dom';
import { AuthProvider } from './auth';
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
const RouteEffects: React.FC = () => {
  const { pathname } = useLocation();
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [pathname]);
  usePageViewTracking();
  return null;
};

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
              <Route path="/age-check" element={<AgeGate />} />
              <Route path="/shop" element={shop(<Home />)} />
              <Route path="/products" element={shop(<Products />)} />
              <Route path="/products/:id" element={shop(<ProductDetails />)} />
              <Route path="/campaigns" element={shop(<Campaigns />)} />
              <Route path="/login" element={<Login />} />
              <Route path="/register" element={<Register />} />
              <Route path="/cart" element={customer(<Cart />)} />
              <Route path="/checkout" element={customer(<Checkout />)} />
              <Route path="/orders" element={customer(<MyOrders />)} />
              <Route path="/orders/:id/confirmation" element={customer(<OrderConfirmation />)} />
              <Route path="/profile" element={<RequireAuth><Profile /></RequireAuth>} />
              <Route path="/staff" element={<RequireAuth roles={['Distributor', 'Admin']} loginAs="staff"><Staff /></RequireAuth>} />
              <Route path="/driver" element={<RequireAuth roles={['Driver']} loginAs="driver"><Driver /></RequireAuth>} />
              <Route path="/admin" element={<RequireAuth roles={['Admin']} loginAs="staff"><Admin /></RequireAuth>} />
              <Route path="/privacy" element={<Privacy />} />
              <Route path="/terms" element={<Terms />} />
              <Route path="*" element={<NotFound />} />
            </Route>
          </Routes>
        </Suspense>
      </Router>
      </LanguageProvider>
    </AuthProvider>
  );
}

export default App;
