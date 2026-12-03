import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { Product } from './models';
import { CUSTOMERS, ShopperApi, ShopperContext, TrafficSimulator, clampSettings, runShopperSession } from './traffic-simulator';
import { ZrnkoApi } from './zrnko-api';

const product = (id: string, inStock = true): Product => ({
  id,
  sku: id,
  slug: id,
  name: id,
  shortDescription: '',
  price: 10,
  categorySlug: 'kava',
  imageUrl: '',
  origin: '',
  roastLevel: '',
  tastingNotes: [],
  weightGrams: 250,
  inStock,
});

function fakeApi(products: Product[], createOrder?: ShopperApi['createOrder']): ShopperApi & { orders: unknown[][] } {
  const orders: unknown[][] = [];
  return {
    orders,
    categories: async () => [{ slug: 'kava' }],
    products: async () => products,
    product: async (slug) => products.find((p) => p.slug === slug)!,
    createOrder:
      createOrder ??
      (async (_customer, lines) => {
        orders.push(lines);
        return { id: 'o1', orderNumber: 'ZR-1' };
      }),
    order: async () => ({}),
    loyalty: async () => ({}),
  };
}

function context(api: ShopperApi, random: number, orderProbability: number): ShopperContext & { results: [boolean, string][] } {
  const results: [boolean, string][] = [];
  return {
    results,
    api,
    random: () => random,
    think: async () => undefined,
    orderProbability,
    onOrder: (ok, text) => results.push([ok, text]),
  };
}

describe('runShopperSession', () => {
  it('orders only products that are in stock', async () => {
    const api = fakeApi([product('out', false), product('in')]);
    // random 0.6 picks the second item; 0.6 < 1 so the shopper orders
    const ctx = context(api, 0.6, 1);

    await runShopperSession(ctx);

    expect(api.orders).toHaveLength(1);
    expect((api.orders[0] as { productId: string }[]).map((l) => l.productId)).toEqual(['in']);
    expect(ctx.results[0][0]).toBe(true);
  });

  it('does not order when the order probability is zero', async () => {
    const api = fakeApi([product('a')]);

    await runShopperSession(context(api, 0.1, 0));

    expect(api.orders).toHaveLength(0);
  });

  it('reports a failed order with the HTTP status instead of throwing', async () => {
    const api = fakeApi([product('a')], async () => {
      throw new HttpErrorResponse({ status: 503 });
    });
    const ctx = context(api, 0.1, 1);

    await runShopperSession(ctx);

    expect(ctx.results).toEqual([[false, expect.stringContaining('HTTP 503')]]);
  });
});

describe('clampSettings', () => {
  it('keeps shoppers and duration within limits', () => {
    expect(clampSettings({ shoppers: 500, durationMinutes: 0, orderProbability: 2 })).toEqual({
      shoppers: 50,
      durationMinutes: 1,
      orderProbability: 1,
    });
  });
});

describe('CUSTOMERS', () => {
  it('uses the same e-mail pattern as the traffic job', () => {
    expect(CUSTOMERS[0].email).toBe('jana.novakova@example.com');
  });
});

describe('TrafficSimulator', () => {
  it('runs shoppers until stopped and counts requests and orders', async () => {
    const p = product('a');
    const zrnko = {
      categories: () => of([{ slug: 'kava' }]),
      products: () => of([p]),
      product: () => of(p),
      createOrder: () => of({ id: 'o1', orderNumber: 'ZR-1' }),
      order: () => of({}),
      loyalty: () => of({}),
    };
    TestBed.configureTestingModule({ providers: [{ provide: ZrnkoApi, useValue: zrnko }] });
    const sim = TestBed.inject(TrafficSimulator);
    sim.thinkTime = [5, 5];
    sim.random = () => 0.1;

    const run = sim.start({ shoppers: 2, durationMinutes: 1, orderProbability: 1 });
    await new Promise((r) => setTimeout(r, 120));
    sim.stop();
    await run;

    expect(sim.running()).toBe(false);
    expect(sim.stats().sessions).toBeGreaterThan(0);
    expect(sim.stats().ordersPlaced).toBeGreaterThan(0);
    expect(sim.stats().requests).toBeGreaterThan(sim.stats().ordersPlaced);
  });

  it('counts failed requests when the gateway errors', async () => {
    const zrnko = { categories: () => throwError(() => new HttpErrorResponse({ status: 502 })) };
    TestBed.configureTestingModule({ providers: [{ provide: ZrnkoApi, useValue: zrnko }] });
    const sim = TestBed.inject(TrafficSimulator);
    sim.thinkTime = [0, 0];

    const run = sim.start({ shoppers: 1, durationMinutes: 1, orderProbability: 1 });
    await new Promise((r) => setTimeout(r, 20));
    sim.stop();
    await run;

    expect(sim.stats().failedRequests).toBeGreaterThan(0);
    expect(sim.events().some((e) => !e.ok && e.text.includes('502'))).toBe(true);
  });
});
