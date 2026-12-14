import React, { createContext, useCallback, useContext, useEffect, useRef, useState } from 'react';
import { api, CartItem } from './api';
import { useAuth } from './auth';

interface CartState {
  items: CartItem[] | null;
  itemCount: number;
  loading: boolean;
  error: string;
  refreshCart: () => Promise<number | null>;
  syncCartItems: (items: CartItem[]) => void;
}

const CartContext = createContext<CartState | undefined>(undefined);

export const CartProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const { user, loading } = useAuth();
  const [items, setItems] = useState<CartItem[] | null>(null);
  const [cartLoading, setCartLoading] = useState(true);
  const [error, setError] = useState('');
  const requestId = useRef(0);
  const customerId = user?.role === 'Customer' ? user.id : null;
  const itemCount = items?.reduce((total, item) => total + item.quantity, 0) ?? 0;

  const syncCartItems = useCallback((cartItems: CartItem[]) => {
    requestId.current += 1;
    setItems(cartItems);
    setCartLoading(false);
    setError('');
  }, []);

  const refreshCart = useCallback(async () => {
    const currentRequest = ++requestId.current;
    if (customerId === null) {
      setItems([]);
      setCartLoading(false);
      setError('');
      return 0;
    }

    setCartLoading(true);
    try {
      const cartItems = await api.getCart();
      if (currentRequest === requestId.current) syncCartItems(cartItems);
      return cartItems.reduce((total, item) => total + item.quantity, 0);
    } catch (e) {
      if (currentRequest === requestId.current) {
        setError(e instanceof Error ? e.message : String(e));
        setCartLoading(false);
      }
      return null;
    }
  }, [customerId, syncCartItems]);

  useEffect(() => {
    if (loading) return;
    void refreshCart();
    return () => {
      requestId.current += 1;
    };
  }, [loading, refreshCart]);

  return (
    <CartContext.Provider value={{ items, itemCount, loading: cartLoading, error, refreshCart, syncCartItems }}>
      {children}
    </CartContext.Provider>
  );
};

export function useCart(): CartState {
  const context = useContext(CartContext);
  if (!context) throw new Error('useCart must be used inside <CartProvider>');
  return context;
}
