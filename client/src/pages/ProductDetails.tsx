import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { api, formatPrice, Product } from '../api';
import { useAuth } from '../auth';
import { useCart } from '../CartContext';
import { abv, categoryName, productAlt, StockNote } from '../components/ProductCard';
import { card, ErrorBox, inputClass, Loading, primaryButton, textLink } from '../components/ui';
import { pick, t } from '../i18n';
import { usePageMeta } from '../site';
import NotFound from './NotFound';

// One drink's own page (/products/12): photo, facts, price and "Add to cart".
const ProductDetails: React.FC = () => {
  const { id } = useParams();
  const { user } = useAuth();
  const { refreshCart } = useCart();
  const navigate = useNavigate();
  const [product, setProduct] = useState<Product | null>(null);
  // True if the server said there is no such product: then the 404 page is shown.
  const [missing, setMissing] = useState(false);
  const [quantity, setQuantity] = useState(1);
  const [status, setStatus] = useState<'idle' | 'adding' | 'added'>('idle');
  const [error, setError] = useState('');

  // The page title and search-engine description are built from the product once it has loaded.
  // The social preview image uses the product photo, but not the old drawn SVG pictures.
  const description = product ? pick(product.description, product.descriptionSv) : '';
  usePageMeta({
    title: product ? product.name : t('Drink'),
    description: product
      ? t('{name}: {text} {ml} ml, {abv}%. Delivered to your door.', {
          name: product.name,
          text: description.slice(0, 120),
          ml: product.volumeMl,
          abv: abv(product.alcoholPercent),
        })
      : t('Drink details from Bacchus Shipping.'),
    image: product?.imageUrl.endsWith('.svg') ? undefined : product?.imageUrl,
  });

  // Load the product, and again when the address changes to another product (a new id).
  useEffect(() => {
    setProduct(null);
    setMissing(false);
    api
      .getProduct(Number(id))
      .then(setProduct)
      .catch(() => setMissing(true));
  }, [id]);

  if (missing) return <NotFound />;
  if (!product) return <Loading what={t('Loading drink')} />;

  // The most that can be chosen in the quantity list.
  const max = Math.min(product.stock, 100);

  const add = async () => {
    // Not logged in: go to the login page first, and come back here afterwards.
    if (!user) {
      navigate(`/login?next=${encodeURIComponent(`/products/${product.id}`)}`);
      return;
    }
    setError('');
    setStatus('adding');
    try {
      await api.addToCart(product.id, quantity);
      await refreshCart();
      setStatus('added');
    } catch (e) {
      setError((e as Error).message);
      setStatus('idle');
    }
  };

  return (
    <div>
      {/* "Breadcrumb" trail: All drinks / Category, to go back up. */}
      <nav aria-label={t('Breadcrumb')} className="mb-4 text-sm text-slate-700">
        <Link to="/products" className={textLink}>
          {t('All drinks')}
        </Link>{' '}
        /{' '}
        <Link to={`/products?category=${product.categoryId}`} className={textLink}>
          {categoryName(product)}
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
          {product.brand && <p className="mt-1 font-medium text-gold-dark">{product.brand}</p>}
          <p className="mt-1 text-slate-700">
            {categoryName(product)} · {product.volumeMl} ml ·{' '}
            {product.alcoholPercent > 0 ? t('{abv}% alcohol', { abv: abv(product.alcoholPercent) }) : t('Alcohol-free')}
          </p>
          <p className="mt-4 text-3xl font-bold text-navy">{formatPrice(product.price)}</p>
          {/* Price per litre = price ÷ millilitres × 1000. */}
          <p className="text-sm text-slate-700">
            {t('{price} per litre', { price: formatPrice((product.price / product.volumeMl) * 1000) })}
          </p>
          <p className="mt-2">
            <StockNote stock={product.stock} />
          </p>
          <p className="mt-6 leading-relaxed text-slate-800">{description}</p>

          {/* After adding: links to the cart. Before: the quantity list and the button. */}
          {status === 'added' ? (
            <div className="mt-8 space-y-3">
              <p role="status" className="font-medium text-green-800">
                {t('Added {n} to your cart.', { n: quantity })}
              </p>
              <Link to="/cart" className={primaryButton}>
                {t('Go to cart')}
              </Link>{' '}
              <Link to="/products" className={`${textLink} ml-3`}>
                {t('Keep shopping')}
              </Link>
            </div>
          ) : (
            <div className="mt-8 flex flex-wrap items-end gap-3">
              {product.stock > 0 && (
                <div>
                  <label htmlFor="qty" className="block text-sm font-medium text-slate-800">
                    {t('Quantity')}
                  </label>
                  <select id="qty" className={`${inputClass} w-24`} value={quantity} onChange={(e) => setQuantity(Number(e.target.value))}>
                    {Array.from({ length: Math.min(max, 24) }, (_, i) => i + 1).map((n) => (
                      <option key={n}>{n}</option>
                    ))}
                  </select>
                </div>
              )}
              <button onClick={add} disabled={product.stock === 0 || status === 'adding'} className={primaryButton}>
                {product.stock === 0 ? t('Out of stock') : status === 'adding' ? t('Adding…') : user ? t('Add to cart') : t('Log in to buy')}
              </button>
            </div>
          )}
          <div className="mt-4">
            <ErrorBox message={error} />
          </div>
          <p className="mt-6 text-sm text-slate-700">
            {t('Our driver checks ID on delivery. Please drink responsibly.')}
          </p>
          {/* Credit for imported drinks: the licences require naming Open Food Facts and the photographer. */}
          {product.sourceUrl && (
            <p className="mt-6 border-t border-navy/10 pt-4 text-xs text-slate-700">
              {t('Product facts and photo')}
              {product.imageCredit ? ` (${t('photo by {name}', { name: product.imageCredit })})` : ''}:{' '}
              <a href={product.sourceUrl} className={textLink} target="_blank" rel="noopener noreferrer">
                Open Food Facts
              </a>
              , {t('licensed under ODbL and CC BY-SA.')} {t('The price is a demo price for this school project.')}
            </p>
          )}
        </div>
      </div>
    </div>
  );
};

export default ProductDetails;
