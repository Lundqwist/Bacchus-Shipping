import React, { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { api, formatSlot, Order } from '../api';
import OrderDetails from '../components/OrderDetails';
import { card, ErrorBox, Loading, primaryButton, textLink } from '../components/ui';
import { t } from '../i18n';
import { usePageMeta } from '../site';

// The "thank you" page shown right after checkout (/orders/12/confirmation).
const OrderConfirmation: React.FC = () => {
  usePageMeta({ title: t('Order confirmed'), description: t('Your Bacchus Shipping order is placed.'), noindex: true });
  // useParams reads the ":id" part of the address (as text).
  const { id } = useParams();
  const [order, setOrder] = useState<Order | null>(null);
  const [error, setError] = useState('');

  // Load the order; [id] = load again if the address changes to another order.
  useEffect(() => {
    api
      .getOrder(Number(id))
      .then(setOrder)
      .catch((e: Error) => setError(e.message));
  }, [id]);

  // "Early returns": show an error or "loading" first, and the real page only once the order is here.
  if (error) return <ErrorBox message={error} />;
  if (!order) return <Loading what={t('Loading your order')} />;

  return (
    <div className={`${card} mx-auto max-w-2xl p-8`}>
      <p className="text-center text-4xl" aria-hidden="true">
        🍷
      </p>
      <h1 className="mt-2 text-center font-serif text-3xl font-bold text-navy">{t('Thank you! Order #{id} is placed', { id: order.id })}</h1>
      <p className="mt-2 text-center text-slate-700">
        {t("We'll deliver it {slot}. Have your ID ready: the driver checks it at the door.", { slot: formatSlot(order.requestedDeliveryTime) })}
      </p>
      <div className="mt-8">
        <OrderDetails order={order} />
      </div>
      <div className="mt-8 flex flex-col items-center gap-3">
        <Link to="/orders" className={primaryButton}>
          {t('Follow your order')}
        </Link>
        <Link to="/products" className={textLink}>
          {t('Keep shopping')}
        </Link>
      </div>
    </div>
  );
};

export default OrderConfirmation;
