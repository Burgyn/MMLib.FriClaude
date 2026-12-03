/** Typed API contract — see docs/demo-contract.md. */

export interface Category {
  id: string;
  slug: string;
  name: string;
  description: string;
}

export interface Product {
  id: string;
  sku: string;
  slug: string;
  name: string;
  shortDescription: string;
  price: number;
  categorySlug: string;
  imageUrl: string;
  origin: string;
  roastLevel: string;
  tastingNotes: string[];
  weightGrams: number;
  inStock: boolean;
}

export interface ProductDetail extends Product {
  description: string;
}

export interface Address {
  street: string;
  city: string;
  zip: string;
}

export interface OrderLineRequest {
  productId: string;
  quantity: number;
}

export interface CreateOrderRequest {
  customerEmail: string;
  customerName: string;
  address: Address;
  lines: OrderLineRequest[];
}

export interface OrderLine {
  productId: string;
  sku?: string;
  name?: string;
  quantity: number;
  unitPrice?: number;
}

export interface Order {
  id: string;
  orderNumber: string;
  status: string;
  total: number;
  lines: OrderLine[];
  placedAt: string;
  customerEmail?: string;
  customerName?: string;
  invoiceNumber?: string | null;
  invoiceUrl?: string | null;
}

export type LoyaltyTierName = 'Zrnko' | 'Strieborné zrnko' | 'Zlaté zrnko';

export interface LoyaltyHistoryEntry {
  orderNumber: string;
  points: number;
  at: string;
}

export interface LoyaltyAccount {
  email: string;
  points: number;
  tier: LoyaltyTierName;
  history: LoyaltyHistoryEntry[];
}

export interface ChaosSettings {
  latencyMs: number;
  failureRate: number;
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
}
