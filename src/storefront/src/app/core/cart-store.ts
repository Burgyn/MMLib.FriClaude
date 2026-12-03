import { Injectable, InjectionToken, computed, effect, inject, signal } from '@angular/core';
import { Product } from './models';

export interface CartLine {
  productId: string;
  slug: string;
  name: string;
  price: number;
  imageUrl: string;
  weightGrams: number;
  quantity: number;
}

export const CART_STORAGE_KEY = 'zrnko.cart.v1';
export const MAX_QUANTITY = 20;

function safeStorage(): Storage | null {
  try {
    return typeof localStorage === 'undefined' || !localStorage ? null : localStorage;
  } catch {
    return null;
  }
}

/** Storage used to persist the cart (localStorage in the browser; swappable in tests). */
export const CART_STORAGE = new InjectionToken<Storage | null>('CART_STORAGE', {
  providedIn: 'root',
  factory: safeStorage,
});

function isCartLine(value: unknown): value is CartLine {
  if (!value || typeof value !== 'object') return false;
  const v = value as Record<string, unknown>;
  return (
    typeof v['productId'] === 'string' &&
    typeof v['name'] === 'string' &&
    typeof v['price'] === 'number' &&
    typeof v['quantity'] === 'number' &&
    (v['quantity'] as number) > 0
  );
}

export function readStoredCart(storage: Storage | null): CartLine[] {
  if (!storage) return [];
  try {
    const parsed: unknown = JSON.parse(storage.getItem(CART_STORAGE_KEY) ?? '[]');
    return Array.isArray(parsed) ? parsed.filter(isCartLine) : [];
  } catch {
    return [];
  }
}

/** Signal-based cart, persisted to localStorage. */
@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly storage = inject(CART_STORAGE);
  private readonly _lines = signal<CartLine[]>(readStoredCart(this.storage));

  readonly lines = this._lines.asReadonly();
  readonly count = computed(() => this._lines().reduce((sum, l) => sum + l.quantity, 0));
  readonly total = computed(() =>
    Math.round(this._lines().reduce((sum, l) => sum + l.price * l.quantity, 0) * 100) / 100,
  );
  readonly isEmpty = computed(() => this._lines().length === 0);

  constructor() {
    effect(() => {
      const lines = this._lines();
      try {
        this.storage?.setItem(CART_STORAGE_KEY, JSON.stringify(lines));
      } catch {
        // storage full / disabled — cart still works in memory
      }
    });
  }

  add(product: Product, quantity = 1): void {
    if (quantity <= 0) return;
    this._lines.update((lines) => {
      const existing = lines.find((l) => l.productId === product.id);
      if (existing) {
        return lines.map((l) =>
          l.productId === product.id ? { ...l, quantity: Math.min(MAX_QUANTITY, l.quantity + quantity) } : l,
        );
      }
      return [
        ...lines,
        {
          productId: product.id,
          slug: product.slug,
          name: product.name,
          price: product.price,
          imageUrl: product.imageUrl,
          weightGrams: product.weightGrams,
          quantity: Math.min(MAX_QUANTITY, quantity),
        },
      ];
    });
  }

  setQuantity(productId: string, quantity: number): void {
    if (quantity <= 0) {
      this.remove(productId);
      return;
    }
    this._lines.update((lines) =>
      lines.map((l) => (l.productId === productId ? { ...l, quantity: Math.min(MAX_QUANTITY, quantity) } : l)),
    );
  }

  remove(productId: string): void {
    this._lines.update((lines) => lines.filter((l) => l.productId !== productId));
  }

  clear(): void {
    this._lines.set([]);
  }
}
