import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, formatDateTime, formatPrice, Order } from '../api';
import OrderDetails from '../components/OrderDetails';
import { card, dangerButton, EmptyState, ErrorBox, Loading, PageHeading, secondaryButton, StatusBadge } from '../components/ui';
import { t } from '../i18n';
import { usePageMeta } from '../site';

// The customer's order history (/orders), with live status, "order again" and "cancel".
const MyOrders: React.FC = () => {
  usePageMeta({ title: t('My orders'), description: t('Your Bacchus Shipping orders and their delivery status.'), noindex: true });
  const navigate = useNavigate();
  const [orders, setOrders] = useState<Order[] | null>(null);
  const [error, setError] = useState('');
  // A success message, e.g. "Order #12 is cancelled."
  const [message, setMessage] = useState('');

  const load = useCallback(() => {
    api
      .getMyOrders()
      .then(setOrders)
      .catch((e: Error) => setError(e.message));
  }, []);

  // Live status: refresh every 30 seconds while the page is open.
  useEffect(() => {
    load();
    // setInterval runs "load" again every 30 000 milliseconds (30 seconds).
    const timer = window.setInterval(load, 30000);
    // Clean-up when leaving the page: stop the timer.
    return () => window.clearInterval(timer);
  }, [load]);

  // Cancel an order, after an "Are you sure?" pop-up (window.confirm returns true for OK).
  const cancel = async (order: Order) => {
    if (!window.confirm(t('Cancel order #{id}?', { id: order.id }))) return;
    setError('');
    try {
      await api.cancelOrder(order.id);
      setMessage(t('Order #{id} is cancelled.', { id: order.id }));
      load();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  // Put the order's drinks back in the cart and go there. Tell the user about any that are gone.
  const reorder = async (order: Order) => {
    setError('');
    try {
      const result = await api.reorder(order.id);
      if (result.skipped.length) {
        window.alert(t('Added to cart. Not available any more: {names}.', { names: result.skipped.join(', ') }));
      }
      navigate('/cart');
    } catch (e) {
      setError((e as Error).message);
    }
  };

  if (!orders) return error ? <ErrorBox message={error} /> : <Loading what={t('Loading your orders')} />;

  return (
    <div>
      <PageHeading title={t('My orders')}>{t('The status updates by itself while this page is open.')}</PageHeading>
      <div className="mb-4 space-y-2">
        <ErrorBox message={error} />
        {message && (
          <p role="status" className="text-green-800">
            {message}
          </p>
        )}
      </div>
      {orders.length === 0 ? (
        <EmptyState text={t("You haven't ordered anything yet.")} linkText={t('Browse all drinks')} to="/products" />
      ) : (
        <ul className="space-y-6">
          {orders.map((order) => (
            <li key={order.id} className={`${card} p-6`}>
              <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
                <h2 className="font-serif text-xl font-bold text-navy">
                  {t('Order #{id}', { id: order.id })}{' '}
                  <span className="text-sm font-normal text-slate-700">· {formatDateTime(order.orderDate)} · {formatPrice(order.total)}</span>
                </h2>
                <StatusBadge status={order.status} />
              </div>
              <OrderDetails order={order} />
              <div className="mt-4 flex flex-wrap gap-2">
                <button onClick={() => reorder(order)} className={secondaryButton}>
                  {t('Order again')}
                </button>
                {/* Cancelling is only possible before the shop starts preparing the order. */}
                {order.status === 'Placed' && (
                  <button onClick={() => cancel(order)} className={dangerButton}>
                    {t('Cancel order')}
                  </button>
                )}
              </div>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
};

export default MyOrders;
