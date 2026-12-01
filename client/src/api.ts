import { getLang, locale, t } from './i18n';

export type Role = 'Customer' | 'Distributor' | 'Driver' | 'Admin';
export type OrderStatus = 'Placed' | 'Preparing' | 'OutForDelivery' | 'Delivered' | 'Cancelled';
export type DeliveryStatus = 'Assigned' | 'PickedUp' | 'Delivered' | 'Refused';

export interface Category {
  id: number;
  name: string;
  nameSv: string | null;
}

export interface Product {
  id: number;
  categoryId: number;
  category?: Category;
  name: string;
  description: string;
  descriptionSv: string | null;
  price: number;
  imageUrl: string;
  alcoholPercent: number;
  volumeMl: number;
  stock: number;
  isActive: boolean;
  brand: string | null;
  barcode: string | null;
  /** Open Food Facts page the data and photo come from (credited on the product page). */
  sourceUrl: string | null;
  imageCredit: string | null;
}

export interface User {
  id: number;
  username: string;
  email: string;
  role: Role;
  dateOfBirth: string;
  phone: string | null;
  createdAt: string;
}

export interface DemoAccount {
  username: string;
  password: string;
  role: Role;
  description: string;
}

export interface CartItem {
  id: number;
  productId: number;
  quantity: number;
  price: number;
  product: Product;
}

export interface Campaign {
  id: number;
  name: string;
  nameSv: string | null;
  description: string;
  descriptionSv: string | null;
  discount: number;
  startDate: string;
  endDate: string;
}

export interface DeliveryZone {
  id: number;
  name: string;
  nameSv: string | null;
  postalCodePrefix: string;
  deliveryFee: number;
  minOrderAmount: number;
}

export interface Address {
  id: number;
  street: string;
  postalCode: string;
  city: string;
  instructions: string | null;
  deliveryZoneId: number;
  deliveryZone?: DeliveryZone;
}

export interface Quote {
  subtotal: number;
  discount: number;
  campaign: Campaign | null;
  deliveryFee: number;
  total: number;
  zone: DeliveryZone | null;
  meetsMinimum: boolean;
  problems: string[];
  timeSlots: string[];
}

export interface Order {
  id: number;
  orderDate: string;
  requestedDeliveryTime: string;
  status: OrderStatus;
  subtotal: number;
  discount: number;
  deliveryFee: number;
  total: number;
  campaignName: string | null;
  address: { street: string; postalCode: string; city: string; instructions: string | null; zone: string | null };
  items: { productId: number; name: string; imageUrl: string; quantity: number; unitPrice: number }[];
  delivery: {
    id: number;
    status: DeliveryStatus;
    driverName: string | null;
    pickedUpAt: string | null;
    deliveredAt: string | null;
    idChecked: boolean;
    notes: string | null;
  } | null;
  customer: { id: number; username: string; phone: string | null } | null;
}

export interface Analytics {
  from: string;
  to: string;
  totalViews: number;
  byDay: { day: string; views: number; orders: number }[];
  topPages: { path: string; views: number }[];
  orderCount: number;
  revenue: number;
}

/** Spam-protection fields every public form sends (see components/Form.tsx). */
export interface SpamFields {
  website: string;
  formStartedAt: number;
}

export interface RegisterData extends SpamFields {
  username: string;
  email: string;
  password: string;
  dateOfBirth: string;
  phone: string;
  acceptTerms: boolean;
}

/** What staff can edit; barcode, source and photo credit come from the Open Food Facts import. */
export type ProductInput = Omit<Product, 'id' | 'category' | 'barcode' | 'sourceUrl' | 'imageCredit'>;
export type CampaignInput = Omit<Campaign, 'id'>;
export type ZoneInput = Omit<DeliveryZone, 'id'>;
export type AddressInput = Pick<Address, 'street' | 'postalCode' | 'city' | 'instructions'>;

export class ApiError extends Error {
  constructor(message: string, public status: number) {
    super(message);
  }
}

// Requests go to the same origin; in development src/setupProxy.js forwards /api to the ASP.NET server.
// No API keys are ever sent from here: the browser only has its HTTP-only session cookie.
async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch(path, {
      method,
      credentials: 'same-origin',
      headers: {
        Accept: 'application/json',
        // The API answers its messages (errors, checkout problems) in this language.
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

function errorMessage(data: any, status: number): string {
  if (data?.message) return data.message;
  // ASP.NET validation errors: { errors: { Field: ["message", ...] } }
  if (data?.errors) {
    const first = Object.values(data.errors as Record<string, string[]>)[0];
    if (first?.length) return first[0];
  }
  if (status === 401) return t('Please log in first.');
  if (status === 403) return t('You do not have access to this.');
  if (status === 429) return t('Too many attempts. Please wait a minute and try again.');
  return t('Something went wrong (HTTP {status}).', { status });
}

const query = (params: Record<string, string | number | boolean | undefined | null>) => {
  const search = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') search.set(key, String(value));
  });
  const text = search.toString();
  return text ? `?${text}` : '';
};

export interface ProductFilters {
  search?: string;
  categoryId?: number;
  minPrice?: number;
  maxPrice?: number;
  minAbv?: number;
  maxAbv?: number;
  inStockOnly?: boolean;
  sort?: string;
  all?: boolean;
}

export const api = {
  settings: () => request<{ minimumAge: number }>('GET', '/api/account/settings'),
  me: () => request<User>('GET', '/api/account/me'),
  login: (username: string, password: string, spam: SpamFields) =>
    request<User>('POST', '/api/account/login', { username, password, ...spam }),
  register: (data: RegisterData) => request<User>('POST', '/api/account/register', data),
  logout: () => request<void>('POST', '/api/account/logout'),
  updateProfile: (email: string, phone: string) => request<User>('PUT', '/api/account/profile', { email, phone }),
  // Only answers in the server's Development environment; elsewhere it 404s and no demo links show.
  getDemoAccounts: () => request<DemoAccount[]>('GET', '/api/account/demo-accounts'),

  getCategories: () => request<Category[]>('GET', '/api/categories'),
  getProducts: (filters: ProductFilters = {}) => request<Product[]>('GET', `/api/products${query({ ...filters })}`),
  getProduct: (id: number) => request<Product>('GET', `/api/products/${id}`),
  createProduct: (data: ProductInput) => request<Product>('POST', '/api/products', data),
  updateProduct: (id: number, data: ProductInput) => request<void>('PUT', `/api/products/${id}`, data),
  setStock: (id: number, stock: number) => request<void>('PUT', `/api/products/${id}/stock`, { stock }),
  deleteProduct: (id: number) => request<{ message?: string } | undefined>('DELETE', `/api/products/${id}`),

  getCampaigns: (all = false) => request<Campaign[]>('GET', `/api/campaigns${query({ all: all || undefined })}`),
  createCampaign: (data: CampaignInput) => request<Campaign>('POST', '/api/campaigns', data),
  updateCampaign: (id: number, data: CampaignInput) => request<void>('PUT', `/api/campaigns/${id}`, data),
  deleteCampaign: (id: number) => request<void>('DELETE', `/api/campaigns/${id}`),

  getZones: () => request<DeliveryZone[]>('GET', '/api/deliveryzones'),
  createZone: (data: ZoneInput) => request<DeliveryZone>('POST', '/api/deliveryzones', data),
  updateZone: (id: number, data: ZoneInput) => request<void>('PUT', `/api/deliveryzones/${id}`, data),
  deleteZone: (id: number) => request<void>('DELETE', `/api/deliveryzones/${id}`),

  getCart: () => request<CartItem[]>('GET', '/api/cart'),
  addToCart: (productId: number, quantity = 1) => request<CartItem>('POST', '/api/cart', { productId, quantity }),
  updateCartItem: (id: number, quantity: number) => request<void>('PUT', `/api/cart/${id}`, { quantity }),
  removeCartItem: (id: number) => request<void>('DELETE', `/api/cart/${id}`),

  getAddresses: () => request<Address[]>('GET', '/api/addresses'),
  addAddress: (data: AddressInput) => request<Address>('POST', '/api/addresses', data),
  updateAddress: (id: number, data: AddressInput) => request<void>('PUT', `/api/addresses/${id}`, data),
  deleteAddress: (id: number) => request<void>('DELETE', `/api/addresses/${id}`),

  getQuote: (addressId?: number) => request<Quote>('GET', `/api/orders/quote${query({ addressId })}`),
  placeOrder: (addressId: number, requestedDeliveryTime: string, confirmAge: boolean, spam: SpamFields) =>
    request<Order>('POST', '/api/orders', { addressId, requestedDeliveryTime, confirmAge, ...spam }),
  getMyOrders: () => request<Order[]>('GET', '/api/orders'),
  getOrder: (id: number) => request<Order>('GET', `/api/orders/${id}`),
  cancelOrder: (id: number) => request<void>('POST', `/api/orders/${id}/cancel`),
  reorder: (id: number) => request<{ added: number; skipped: string[] }>('POST', `/api/orders/${id}/reorder`),

  staffOrders: () => request<Order[]>('GET', '/api/staff/orders'),
  staffDrivers: () => request<{ id: number; username: string }[]>('GET', '/api/staff/drivers'),
  prepareOrder: (id: number) => request<void>('POST', `/api/staff/orders/${id}/prepare`),
  assignDriver: (id: number, driverId: number) => request<void>('POST', `/api/staff/orders/${id}/assign`, { driverId }),

  myDeliveries: () => request<{ open: Order[]; done: Order[] }>('GET', '/api/driver/deliveries'),
  pickUp: (deliveryId: number) => request<void>('POST', `/api/driver/deliveries/${deliveryId}/pickup`),
  deliver: (deliveryId: number, idChecked: boolean) =>
    request<void>('POST', `/api/driver/deliveries/${deliveryId}/deliver`, { idChecked }),
  refuse: (deliveryId: number, reason: string) =>
    request<void>('POST', `/api/driver/deliveries/${deliveryId}/refuse`, { reason }),

  adminUsers: () => request<User[]>('GET', '/api/admin/users'),
  setRole: (id: number, role: Role) => request<void>('PUT', `/api/admin/users/${id}/role`, { role }),
  adminOrders: (status?: string) => request<Order[]>('GET', `/api/admin/orders${query({ status })}`),
  setOrderStatus: (id: number, status: OrderStatus) => request<void>('PUT', `/api/admin/orders/${id}/status`, { status }),
  analytics: () => request<Analytics>('GET', '/api/admin/analytics'),

  pageView: (path: string) => request<void>('POST', '/api/analytics/pageview', { path }),
};

const money = new Intl.NumberFormat('sv-SE', { style: 'currency', currency: 'SEK' });
export const formatPrice = (value: number) => money.format(value);

export const formatDateTime = (value: string) =>
  new Date(value).toLocaleString(locale(), { weekday: 'short', day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });

export const formatDate = (value: string) =>
  new Date(value).toLocaleDateString(locale(), { day: 'numeric', month: 'long', year: 'numeric' });

/** "Mon 1 Dec, 14:00–16:00" for a delivery window start. */
export const formatSlot = (value: string) => {
  const start = new Date(value);
  const end = new Date(start.getTime() + 2 * 60 * 60 * 1000);
  const day = start.toLocaleDateString(locale(), { weekday: 'short', day: 'numeric', month: 'short' });
  const time = (d: Date) => d.toLocaleTimeString(locale(), { hour: '2-digit', minute: '2-digit' });
  return `${day}, ${time(start)}–${time(end)}`;
};

export const statusLabel: Record<OrderStatus, string> = {
  Placed: 'Placed',
  Preparing: 'Preparing',
  OutForDelivery: 'Out for delivery',
  Delivered: 'Delivered',
  Cancelled: 'Cancelled',
};

/** The status in the current language. */
export const statusText = (status: OrderStatus) => t(statusLabel[status]);
