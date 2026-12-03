import { TestBed } from '@angular/core/testing';
import { CART_STORAGE, CART_STORAGE_KEY, CartStore, MAX_QUANTITY, readStoredCart } from './cart-store';
import { Product } from './models';

const product = (over: Partial<Product> = {}): Product => ({
  id: 'p1',
  sku: 'ZR-001',
  slug: 'etiopia-guji',
  name: 'Etiópia Guji',
  shortDescription: '',
  price: 12.9,
  categorySlug: 'zrnkova-kava',
  imageUrl: '',
  origin: 'Etiópia',
  roastLevel: 'svetlé',
  tastingNotes: [],
  weightGrams: 250,
  inStock: true,
  ...over,
});

class MemoryStorage implements Storage {
  private data = new Map<string, string>();
  get length() {
    return this.data.size;
  }
  clear() {
    this.data.clear();
  }
  getItem(key: string) {
    return this.data.get(key) ?? null;
  }
  key(i: number) {
    return [...this.data.keys()][i] ?? null;
  }
  removeItem(key: string) {
    this.data.delete(key);
  }
  setItem(key: string, value: string) {
    this.data.set(key, value);
  }
}

describe('CartStore', () => {
  let store: CartStore;
  let localStorage: MemoryStorage;

  const setup = () => {
    TestBed.configureTestingModule({ providers: [{ provide: CART_STORAGE, useValue: localStorage }] });
    return TestBed.inject(CartStore);
  };

  beforeEach(() => {
    localStorage = new MemoryStorage();
    store = setup();
  });

  it('starts empty', () => {
    expect(store.isEmpty()).toBe(true);
    expect(store.count()).toBe(0);
    expect(store.total()).toBe(0);
  });

  it('adds products and merges quantities of the same product', () => {
    store.add(product());
    store.add(product(), 2);
    store.add(product({ id: 'p2', price: 8.5 }));
    expect(store.lines().length).toBe(2);
    expect(store.count()).toBe(4);
    expect(store.total()).toBe(47.2);
  });

  it('caps quantity and removes a line when set to zero', () => {
    store.add(product(), 50);
    expect(store.lines()[0].quantity).toBe(MAX_QUANTITY);
    store.setQuantity('p1', 0);
    expect(store.isEmpty()).toBe(true);
  });

  it('persists to localStorage', () => {
    store.add(product(), 2);
    TestBed.tick();
    const saved = JSON.parse(localStorage.getItem(CART_STORAGE_KEY) ?? '[]');
    expect(saved).toEqual([expect.objectContaining({ productId: 'p1', quantity: 2 })]);
  });

  it('restores from localStorage and clears', () => {
    store.add(product(), 3);
    TestBed.tick();
    TestBed.resetTestingModule();
    const fresh = setup();
    expect(fresh.count()).toBe(3);
    fresh.clear();
    expect(fresh.isEmpty()).toBe(true);
  });

  it('ignores corrupted storage', () => {
    localStorage.setItem(CART_STORAGE_KEY, '{nope');
    expect(readStoredCart(localStorage)).toEqual([]);
    localStorage.setItem(CART_STORAGE_KEY, JSON.stringify([{ productId: 1 }, { productId: 'a', name: 'A', price: 1, quantity: 1 }]));
    expect(readStoredCart(localStorage).length).toBe(1);
  });
});
