// Everything the React app needs to talk to the server's API:
//  1. TypeScript types that describe the data the API sends and receives,
//  2. a "request" helper that sends HTTP requests and turns errors into readable messages,
//  3. the "api" object with one function per API call,
//  4. small helpers to show prices, dates and order statuses nicely.
import { getLang, locale, t } from './i18n';

// ---- Types: the shape of the data. They match the C# classes on the server (server/Models). ----
// The server sends JSON with camelCase names (e.g. "categoryId"), so the names here are camelCase too.

// A type that can only hold one of the listed texts.
export type Role = 'Customer' | 'Distributor' | 'Driver' | 'Admin';
export type OrderStatus = 'Placed' | 'Preparing' | 'OutForDelivery' | 'Delivered' | 'Cancelled';
export type DeliveryStatus = 'Assigned' | 'PickedUp' | 'Delivered' | 'Refused';

// "string | null" means the value is either a text or null (empty). "category?:" means the field may be missing.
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
  /** On the "Christmas favourites" list on the shop's home page (admins change it with setFeatured). */
  isFeatured: boolean;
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
  isActive: boolean;
  // Dates arrive from the API as text, e.g. "1990-06-15" or "2026-12-01T14:00:00".
  dateOfBirth: string;
  phone: string | null;
  createdAt: string;
}

export interface AdminUser extends User {
  isUnderage: boolean;
  failedDeliveryCount: number;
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

/** The price summary shown at checkout before placing the order (CheckoutQuote on the server). */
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

/** An order as the API sends it (built by OrderView.From on the server). */
// "{ ... }[]" is a list of objects with those fields.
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

/** Visitor and order numbers for the admin page. */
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

// "extends SpamFields" = has all the fields of SpamFields, plus the ones listed here.
export interface RegisterData extends SpamFields {
  username: string;
  email: string;
  password: string;
  dateOfBirth: string;
  phone: string;
  acceptTerms: boolean;
}

/** What staff can edit; barcode, source and photo credit come from the Open Food Facts import. */
// Omit<T, 'a' | 'b'> = the type T without the fields a and b. Pick<T, ...> = only the listed fields.
// isFeatured is left out too: only admins change it, with its own call (setFeatured).
export type ProductInput = Omit<Product, 'id' | 'category' | 'barcode' | 'sourceUrl' | 'imageCredit' | 'isFeatured'>;
export type CampaignInput = Omit<Campaign, 'id'>;
export type ZoneInput = Omit<DeliveryZone, 'id'>;
export type AddressInput = Pick<Address, 'street' | 'postalCode' | 'city' | 'instructions'>;

// ---- Sending requests ----

/** An error from the API, with a message that can be shown to the user and the HTTP status code. */
// "public status: number" in the constructor both takes the value and stores it as a field.
export class ApiError extends Error {
  constructor(message: string, public status: number) {
    super(message);
  }
}

// Requests go to the same origin; in development src/setupProxy.js forwards /api to the ASP.NET server.
// No API keys are ever sent from here: the browser only has its HTTP-only session cookie.
/**
 * Sends one HTTP request to the API and returns the answer as data of type T.
 * Throws an ApiError when the server can't be reached or answers with an error.
 * <T> is a "generic": the caller says what kind of data to expect, e.g. request<User>(...).
 */
async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    // fetch is the browser's built-in way to send HTTP requests.
    response = await fetch(path, {
      method,
      // Send the login cookie along with the request.
      credentials: 'same-origin',
      headers: {
        Accept: 'application/json',
        // The API answers its messages (errors, checkout problems) in this language.
        'Accept-Language': getLang(),
        // "..." spreads an object's fields into this one: add Content-Type only when there is a body.
        ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      },
      // JSON.stringify turns the JavaScript object into JSON text.
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    // fetch itself failed: no network, or the server is down.
    throw new ApiError(t('Could not reach the shop. Check your connection and try again.'), 0);
  }

  // Read the answer as text first, because some answers are empty (204 No Content).
  const text = await response.text();
  // "any" switches off type checking for this variable; we don't know the shape yet.
  let data: any;
  try {
    data = text ? JSON.parse(text) : undefined;
  } catch {
    data = undefined;
  }

  // response.ok is true for status codes 200–299 (success).
  if (!response.ok) {
    throw new ApiError(errorMessage(data, response.status), response.status);
  }
  return data as T;
}

/** Finds the best message to show for an error answer. */
function errorMessage(data: any, status: number): string {
  // Our own errors: { message: "..." }. "data?.message" is undefined (not a crash) when data is undefined.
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

/** Builds a query string such as "?search=gin&maxPrice=400", leaving out empty values. */
// Record<string, X> = an object whose keys are texts and whose values are of type X.
const query = (params: Record<string, string | number | boolean | undefined | null>) => {
  const search = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') search.set(key, String(value));
  });
  const text = search.toString();
  return text ? `?${text}` : '';
};

/** The search and filter options of the drinks list. All are optional ("?"). */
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

// ---- The API calls ----
// One function per API endpoint, grouped like the server's controllers. Each returns a Promise,
// so pages use them as: const products = await api.getProducts({ search: 'gin' });

export const api = {
  // Account (server: AccountController)
  settings: () => request<{ minimumAge: number }>('GET', '/api/account/settings'),
  me: () => request<User>('GET', '/api/account/me'),
  login: (username: string, password: string, spam: SpamFields) =>
    request<User>('POST', '/api/account/login', { username, password, ...spam }),
  register: (data: RegisterData) => request<User>('POST', '/api/account/register', data),
  logout: () => request<void>('POST', '/api/account/logout'),
  updateProfile: (email: string, phone: string) => request<User>('PUT', '/api/account/profile', { email, phone }),
  // Only answers in the server's Development environment; elsewhere it 404s and no demo links show.
  getDemoAccounts: () => request<DemoAccount[]>('GET', '/api/account/demo-accounts'),

  // Catalogue (server: CatalogControllers.cs)
  getCategories: () => request<Category[]>('GET', '/api/categories'),
  getProducts: (filters: ProductFilters = {}) => request<Product[]>('GET', `/api/products${query({ ...filters })}`),
  getProduct: (id: number) => request<Product>('GET', `/api/products/${id}`),
  createProduct: (data: ProductInput) => request<Product>('POST', '/api/products', data),
  updateProduct: (id: number, data: ProductInput) => request<void>('PUT', `/api/products/${id}`, data),
  setStock: (id: number, stock: number) => request<void>('PUT', `/api/products/${id}/stock`, { stock }),
  setFeatured: (id: number, featured: boolean) => request<void>('PUT', `/api/products/${id}/featured`, { featured }),
  deleteProduct: (id: number) => request<{ message?: string } | undefined>('DELETE', `/api/products/${id}`),

  getCampaigns: (all = false) => request<Campaign[]>('GET', `/api/campaigns${query({ all: all || undefined })}`),
  createCampaign: (data: CampaignInput) => request<Campaign>('POST', '/api/campaigns', data),
  updateCampaign: (id: number, data: CampaignInput) => request<void>('PUT', `/api/campaigns/${id}`, data),
  deleteCampaign: (id: number) => request<void>('DELETE', `/api/campaigns/${id}`),

  getZones: () => request<DeliveryZone[]>('GET', '/api/deliveryzones'),
  createZone: (data: ZoneInput) => request<DeliveryZone>('POST', '/api/deliveryzones', data),
  updateZone: (id: number, data: ZoneInput) => request<void>('PUT', `/api/deliveryzones/${id}`, data),
  deleteZone: (id: number) => request<void>('DELETE', `/api/deliveryzones/${id}`),

  // The customer's cart, addresses and orders (server: CustomerControllers.cs)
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

  // Shop staff, drivers and admins (server: StaffControllers.cs)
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

  adminUsers: () => request<AdminUser[]>('GET', '/api/admin/users'),
  setRole: (id: number, role: Role) => request<void>('PUT', `/api/admin/users/${id}/role`, { role }),
  setUserStatus: (id: number, isActive: boolean) => request<void>('PUT', `/api/admin/users/${id}/status`, { isActive }),
  adminOrders: (status?: string) => request<Order[]>('GET', `/api/admin/orders${query({ status })}`),
  setOrderStatus: (id: number, status: OrderStatus) => request<void>('PUT', `/api/admin/orders/${id}/status`, { status }),
  analytics: () => request<Analytics>('GET', '/api/admin/analytics'),

  // Counts a page view (no personal data is sent).
  pageView: (path: string) => request<void>('POST', '/api/analytics/pageview', { path }),
};

// ---- Formatting helpers ----

// Intl.NumberFormat is the browser's built-in number formatter: 1234.5 → "1 234,50 kr".
const money = new Intl.NumberFormat('sv-SE', { style: 'currency', currency: 'SEK' });
/** A price in Swedish kronor. */
export const formatPrice = (value: number) => money.format(value);

/** A date and time, e.g. "Mon 1 Dec, 14:00", in the current language. */
export const formatDateTime = (value: string) =>
  new Date(value).toLocaleString(locale(), { weekday: 'short', day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });

/** A date, e.g. "1 December 2026". */
export const formatDate = (value: string) =>
  new Date(value).toLocaleDateString(locale(), { day: 'numeric', month: 'long', year: 'numeric' });

/** "Mon 1 Dec, 14:00–16:00" for a delivery window start. */
export const formatSlot = (value: string) => {
  const start = new Date(value);
  // getTime() is in milliseconds, so two hours = 2 × 60 × 60 × 1000.
  const end = new Date(start.getTime() + 2 * 60 * 60 * 1000);
  const day = start.toLocaleDateString(locale(), { weekday: 'short', day: 'numeric', month: 'short' });
  const time = (d: Date) => d.toLocaleTimeString(locale(), { hour: '2-digit', minute: '2-digit' });
  return `${day}, ${time(start)}–${time(end)}`;
};

/** Readable English names for the order statuses (also the keys for the Swedish texts in sv.ts). */
export const statusLabel: Record<OrderStatus, string> = {
  Placed: 'Placed',
  Preparing: 'Preparing',
  OutForDelivery: 'Out for delivery',
  Delivered: 'Delivered',
  Cancelled: 'Cancelled',
};

/** The status in the current language. */
export const statusText = (status: OrderStatus) => t(statusLabel[status]);
