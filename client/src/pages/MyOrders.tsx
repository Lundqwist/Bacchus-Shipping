import React, { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, formatDateTime, formatPrice, Order } from '../api';
import OrderDetails from '../components/OrderDetails';
import { card, dangerButton, EmptyState, ErrorBox, Loading, PageHeading, secondaryButton, StatusBadge } from '../components/ui';
import { usePageMeta } from '../site';

const MyOrders: React.FC = () => {
  usePageMeta({ title: 'My orders', description: 'Your Bacchus Shipping orders and their delivery status.', noindex: true });
  const navigate = useNavigate();
  const [orders, setOrders] = useState<Order[] | null>(null);
  const [error, setError] = useState('');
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
    const timer = window.setInterval(load, 30000);
    return () => window.clearInterval(timer);
  }, [load]);

  const cancel = async (order: Order) => {
    if (!window.confirm(`Cancel order #${order.id}?`)) return;
    setError('');
    try {
      await api.cancelOrder(order.id);
      setMessage(`Order #${order.id} is cancelled.`);
      load();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  const reorder = async (order: Order) => {
    setError('');
    try {
      const result = await api.reorder(order.id);
      if (result.skipped.length) {
        window.alert(`Added to cart. Not available any more: ${result.skipped.join(', ')}.`);
      }
      navigate('/cart');
    } catch (e) {
      setError((e as Error).message);
    }
  };

  if (!orders) return error ? <ErrorBox message={error} /> : <Loading what="Loading your orders" />;

  return (
    <div>
      <PageHeading title="My orders">The status updates by itself while this page is open.</PageHeading>
      <div className="mb-4 space-y-2">
        <ErrorBox message={error} />
        {message && (
          <p role="status" className="text-green-800">
            {message}
          </p>
        )}
      </div>
      {orders.length === 0 ? (
        <EmptyState text="You haven't ordered anything yet." linkText="Browse all drinks" to="/products" />
      ) : (
        <ul className="space-y-6">
          {orders.map((order) => (
            <li key={order.id} className={`${card} p-6`}>
              <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
                <h2 className="font-serif text-xl font-bold text-navy">
                  Order #{order.id}{' '}
                  <span className="text-sm font-normal text-slate-700">· {formatDateTime(order.orderDate)} · {formatPrice(order.total)}</span>
                </h2>
                <StatusBadge status={order.status} />
              </div>
              <OrderDetails order={order} />
              <div className="mt-4 flex flex-wrap gap-2">
                <button onClick={() => reorder(order)} className={secondaryButton}>
                  Order again
                </button>
                {order.status === 'Placed' && (
                  <button onClick={() => cancel(order)} className={dangerButton}>
                    Cancel order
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
