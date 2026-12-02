import React from 'react';
import { formatDateTime, formatPrice, formatSlot, Order } from '../api';
import { t } from '../i18n';
import { OrderProgress } from './ui';

/** Items, totals, address and delivery progress of one order. */
// Used on the customer's order pages and the staff/driver pages.
// This component has no logic of its own, so it is written as "=> ( ... )": it just returns what to draw.
const OrderDetails: React.FC<{ order: Order; showProgress?: boolean }> = ({ order, showProgress = true }) => (
  <div className="space-y-4">
    {showProgress && <OrderProgress status={order.status} />}
    {/* Two columns on wider screens: delivery details on the left, prices on the right. */}
    <div className="grid gap-4 text-sm sm:grid-cols-2">
      <div>
        <p className="font-semibold text-navy">{t('Delivery')}</p>
        <p>{formatSlot(order.requestedDeliveryTime)}</p>
        <p>
          {order.address.street}, {order.address.postalCode} {order.address.city}
        </p>
        {order.address.instructions && <p className="text-slate-700">“{order.address.instructions}”</p>}
        {order.delivery?.driverName && <p className="mt-1 text-slate-700">{t('Driver: {name}', { name: order.delivery.driverName })}</p>}
        {order.delivery?.deliveredAt && <p className="text-slate-700">{t('Delivered {date}, ID checked', { date: formatDateTime(order.delivery.deliveredAt) })}</p>}
        {order.delivery?.status === 'Refused' && (
          <p className="text-wine">
            {t('Delivery refused')}
            {order.delivery.notes ? `: ${order.delivery.notes}` : ''}
          </p>
        )}
      </div>
      {/* <dl> is a "description list": pairs of a term (<dt>) and its value (<dd>). */}
      <dl className="space-y-0.5 sm:text-right">
        <div className="flex justify-between sm:block">
          <dt className="inline">{t('Subtotal')} </dt>
          <dd className="inline">{formatPrice(order.subtotal)}</dd>
        </div>
        {order.discount > 0 && (
          <div className="flex justify-between text-green-800 sm:block">
            <dt className="inline">{order.campaignName ?? t('Discount')} </dt>
            <dd className="inline">−{formatPrice(order.discount)}</dd>
          </div>
        )}
        <div className="flex justify-between sm:block">
          <dt className="inline">{t('Delivery')} </dt>
          <dd className="inline">{formatPrice(order.deliveryFee)}</dd>
        </div>
        <div className="flex justify-between font-bold sm:block">
          <dt className="inline">{t('Total')} </dt>
          <dd className="inline">{formatPrice(order.total)}</dd>
        </div>
      </dl>
    </div>
    {/* One row per drink in the order. */}
    <ul className="divide-y divide-cream-dark text-sm">
      {order.items.map((item) => (
        <li key={item.productId} className="flex items-center gap-3 py-2">
          <img src={item.imageUrl} alt="" width={30} height={40} className="h-10 w-[30px] rounded object-cover" />
          <span className="flex-1">
            {item.quantity} × {item.name}
          </span>
          <span>{formatPrice(item.unitPrice * item.quantity)}</span>
        </li>
      ))}
    </ul>
  </div>
);

export default OrderDetails;
