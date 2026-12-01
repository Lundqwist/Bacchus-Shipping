import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { api, formatPrice, Product } from '../api';
import { useAuth } from '../auth';
import { productAlt, StockNote } from '../components/ProductCard';
import { card, ErrorBox, inputClass, Loading, primaryButton, textLink } from '../components/ui';
import { usePageMeta } from '../site';
import NotFound from './NotFound';

const ProductDetails: React.FC = () => {
  const { id } = useParams();
  const { user } = useAuth();
  const navigate = useNavigate();
  const [product, setProduct] = useState<Product | null>(null);
  const [missing, setMissing] = useState(false);
  const [quantity, setQuantity] = useState(1);
  const [status, setStatus] = useState<'idle' | 'adding' | 'added'>('idle');
  const [error, setError] = useState('');

  usePageMeta({
    title: product ? product.name : 'Drink',
    description: product
      ? `${product.name}: ${product.description.slice(0, 120)} ${product.volumeMl} ml, ${product.alcoholPercent}%. Delivered to your door.`
      : 'Drink details from Bacchus Shipping.',
    image: product?.imageUrl.endsWith('.svg') ? undefined : product?.imageUrl,
  });

  useEffect(() => {
    setProduct(null);
    setMissing(false);
    api
      .getProduct(Number(id))
      .then(setProduct)
      .catch(() => setMissing(true));
  }, [id]);

  if (missing) return <NotFound />;
  if (!product) return <Loading what="Loading drink" />;

  const max = Math.min(product.stock, 100);

  const add = async () => {
    if (!user) {
      navigate(`/login?next=${encodeURIComponent(`/products/${product.id}`)}`);
      return;
    }
    setError('');
    setStatus('adding');
    try {
      await api.addToCart(product.id, quantity);
      setStatus('added');
    } catch (e) {
      setError((e as Error).message);
      setStatus('idle');
    }
  };

  return (
    <div>
      <nav aria-label="Breadcrumb" className="mb-4 text-sm text-slate-700">
        <Link to="/products" className={textLink}>
          All drinks
        </Link>{' '}
        /{' '}
        <Link to={`/products?category=${product.categoryId}`} className={textLink}>
          {product.category?.name}
        </Link>
      </nav>
      <div className="grid gap-8 md:grid-cols-2">
        <img
          src={product.imageUrl}
          alt={productAlt(product)}
          width={300}
          height={400}
          className={`${card} mx-auto aspect-[3/4] w-full max-w-sm object-cover`}
        />
        <div>
          <h1 className="font-serif text-3xl font-bold text-navy">{product.name}</h1>
          <p className="mt-1 text-slate-700">
            {product.category?.name} · {product.volumeMl} ml ·{' '}
            {product.alcoholPercent > 0 ? `${product.alcoholPercent}% alcohol` : 'Alcohol-free'}
          </p>
          <p className="mt-4 text-3xl font-bold text-navy">{formatPrice(product.price)}</p>
          <p className="text-sm text-slate-700">
            {formatPrice((product.price / product.volumeMl) * 1000)} per litre
          </p>
          <p className="mt-2">
            <StockNote stock={product.stock} />
          </p>
          <p className="mt-6 leading-relaxed text-slate-800">{product.description}</p>

          {status === 'added' ? (
            <div className="mt-8 space-y-3">
              <p role="status" className="font-medium text-green-800">
                Added {quantity} to your cart.
              </p>
              <Link to="/cart" className={primaryButton}>
                Go to cart
              </Link>{' '}
              <Link to="/products" className={`${textLink} ml-3`}>
                Keep shopping
              </Link>
            </div>
          ) : (
            <div className="mt-8 flex flex-wrap items-end gap-3">
              {product.stock > 0 && (
                <div>
                  <label htmlFor="qty" className="block text-sm font-medium text-slate-800">
                    Quantity
                  </label>
                  <select id="qty" className={`${inputClass} w-24`} value={quantity} onChange={(e) => setQuantity(Number(e.target.value))}>
                    {Array.from({ length: Math.min(max, 24) }, (_, i) => i + 1).map((n) => (
                      <option key={n}>{n}</option>
                    ))}
                  </select>
                </div>
              )}
              <button onClick={add} disabled={product.stock === 0 || status === 'adding'} className={primaryButton}>
                {product.stock === 0 ? 'Out of stock' : status === 'adding' ? 'Adding…' : user ? 'Add to cart' : 'Log in to buy'}
              </button>
            </div>
          )}
          <div className="mt-4">
            <ErrorBox message={error} />
          </div>
          <p className="mt-6 text-sm text-slate-700">
            Our driver checks ID on delivery. Please drink responsibly.
          </p>
        </div>
      </div>
    </div>
  );
};

export default ProductDetails;
