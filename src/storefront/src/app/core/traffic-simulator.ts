import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Address, Product } from './models';
import { ZrnkoApi } from './zrnko-api';

/**
 * Browser-side version of the `traffic` job (src/Zrnko.Jobs/Traffic): virtual shoppers browse the
 * catalog through the gateway and some of them place an order. Used from the hidden /ops/traffic page
 * so the talk does not depend on starting the Container Apps job.
 */

export interface TrafficSettings {
  shoppers: number;
  durationMinutes: number;
  /** Chance that a shopper ends the visit with an order (0..1). */
  orderProbability: number;
}

export interface TrafficStats {
  sessions: number;
  requests: number;
  failedRequests: number;
  ordersPlaced: number;
  ordersRejected: number;
  totalLatencyMs: number;
}

export interface TrafficEvent {
  at: number;
  ok: boolean;
  text: string;
}

export interface Customer {
  name: string;
  email: string;
  address: Address;
}

/** The slice of the gateway API a shopper needs (easy to fake in tests). */
export interface ShopperApi {
  categories(): Promise<{ slug: string }[]>;
  products(filter: { category?: string; search?: string }): Promise<Product[]>;
  product(slug: string): Promise<Product>;
  createOrder(customer: Customer, lines: { productId: string; quantity: number }[]): Promise<{ id: string; orderNumber: string }>;
  order(id: string): Promise<unknown>;
  loyalty(email: string): Promise<unknown>;
}

export interface ShopperContext {
  api: ShopperApi;
  random: () => number;
  think: () => Promise<void>;
  orderProbability: number;
  onOrder: (ok: boolean, text: string) => void;
}

const SEARCH_TERMS = ['čokoláda', 'etiópia', 'jazmín', 'mlynček', 'čaj', 'kolumbia', 'ovocie'];

const PEOPLE: [string, string][] = [
  ['Jana', 'Nováková'], ['Zuzana', 'Horváthová'], ['Mária', 'Kováčová'], ['Katarína', 'Vargová'],
  ['Lucia', 'Tóthová'], ['Petra', 'Baláková'], ['Veronika', 'Molnárová'], ['Simona', 'Šimková'],
  ['Peter', 'Novák'], ['Martin', 'Horváth'], ['Tomáš', 'Kováč'], ['Michal', 'Varga'],
  ['Jakub', 'Tóth'], ['Lukáš', 'Balák'], ['Marek', 'Molnár'], ['Juraj', 'Šimko'],
];

const CITIES: [string, string][] = [
  ['Žilina', '010 01'], ['Bratislava', '811 01'], ['Košice', '040 01'], ['Banská Bystrica', '974 01'],
  ['Martin', '036 01'], ['Trenčín', '911 01'], ['Nitra', '949 01'], ['Prešov', '080 01'],
];

const STREETS = ['Hlavná', 'Štúrova', 'Hurbanova', 'Komenského', 'Národná', 'Mierová', 'Kvetná', 'Moyzesova'];

/** Same e-mail pattern as the traffic job, so simulated customers collect loyalty points across runs. */
export const CUSTOMERS: Customer[] = PEOPLE.map(([first, last], i) => {
  const [city, zip] = CITIES[i % CITIES.length];
  const local = `${first}.${last}`.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
  return {
    name: `${first} ${last}`,
    email: `${local}@example.com`,
    address: { street: `${STREETS[(i * 5) % STREETS.length]} ${((i * 7) % 48) + 1}`, city, zip },
  };
});

export const LIMITS = {
  shoppers: { min: 1, max: 50 },
  durationMinutes: { min: 1, max: 60 },
};

export function clampSettings(s: TrafficSettings): TrafficSettings {
  const clamp = (v: number, min: number, max: number) => Math.min(max, Math.max(min, Math.round(v) || min));
  return {
    shoppers: clamp(s.shoppers, LIMITS.shoppers.min, LIMITS.shoppers.max),
    durationMinutes: clamp(s.durationMinutes, LIMITS.durationMinutes.min, LIMITS.durationMinutes.max),
    orderProbability: Math.min(1, Math.max(0, Number.isFinite(s.orderProbability) ? s.orderProbability : 0)),
  };
}

function pick<T>(items: readonly T[], count: number, random: () => number): T[] {
  const pool = [...items];
  const result: T[] = [];
  while (pool.length > 0 && result.length < count) {
    result.push(pool.splice(Math.floor(random() * pool.length), 1)[0]);
  }
  return result;
}

function between(min: number, max: number, random: () => number): number {
  return min + Math.floor(random() * (max - min + 1));
}

/** One visit: browse 1-2 categories, maybe search, maybe order what was viewed. Mirrors ShopperSession.cs. */
export async function runShopperSession(ctx: ShopperContext): Promise<void> {
  const { api, random, think } = ctx;
  const customer = CUSTOMERS[Math.floor(random() * CUSTOMERS.length)];
  const viewed: Product[] = [];

  const viewDetails = async (products: Product[]) => {
    for (const p of pick(products, between(1, 3, random), random)) {
      viewed.push(await api.product(p.slug));
      await think();
    }
  };

  const categories = await api.categories();
  await think();
  for (const category of pick(categories, between(1, 2, random), random)) {
    const products = await api.products({ category: category.slug });
    await think();
    await viewDetails(products);
  }

  if (random() < 0.2) {
    await viewDetails(await api.products({ search: SEARCH_TERMS[Math.floor(random() * SEARCH_TERMS.length)] }));
  }

  if (random() >= ctx.orderProbability) return;

  const unique = new Map(viewed.filter((p) => p.inStock).map((p) => [p.id, p]));
  const lines = pick([...unique.values()], between(1, 3, random), random).map((p) => ({
    productId: p.id,
    quantity: between(1, 2, random),
  }));
  if (lines.length === 0) return;

  let order: { id: string; orderNumber: string };
  try {
    order = await api.createOrder(customer, lines);
  } catch (e) {
    const status = e instanceof HttpErrorResponse ? e.status : 0;
    ctx.onOrder(false, `${customer.name}: objednávka zlyhala (HTTP ${status || '?'})`);
    return;
  }

  const pieces = lines.reduce((sum, l) => sum + l.quantity, 0);
  ctx.onOrder(true, `Objednávka ${order.orderNumber}: ${customer.name}, ${pieces} ks`);
  await think();
  await api.order(order.id);
  if (random() < 0.5) {
    await think();
    await api.loyalty(customer.email);
  }
}

const EMPTY_STATS: TrafficStats = {
  sessions: 0,
  requests: 0,
  failedRequests: 0,
  ordersPlaced: 0,
  ordersRejected: 0,
  totalLatencyMs: 0,
};

/** Runs N shoppers in parallel until the deadline or stop(). Root singleton, so it keeps going across pages. */
@Injectable({ providedIn: 'root' })
export class TrafficSimulator {
  private readonly zrnko = inject(ZrnkoApi);

  readonly running = signal(false);
  readonly settings = signal<TrafficSettings | null>(null);
  readonly endsAt = signal<number | null>(null);
  readonly stats = signal<TrafficStats>(EMPTY_STATS);
  readonly events = signal<TrafficEvent[]>([]);
  readonly avgLatencyMs = computed(() => {
    const s = this.stats();
    return s.requests === 0 ? 0 : Math.round(s.totalLatencyMs / s.requests);
  });

  /** Think time between clicks in ms; tests set it to 0. */
  thinkTime: [number, number] = [300, 2000];
  random: () => number = Math.random;

  private run = 0;
  private wakers = new Set<() => void>();
  private timer: ReturnType<typeof setTimeout> | null = null;

  async start(input: TrafficSettings): Promise<void> {
    if (this.running()) this.stop();
    const settings = clampSettings(input);
    const run = ++this.run;
    const endsAt = Date.now() + settings.durationMinutes * 60_000;

    this.settings.set(settings);
    this.endsAt.set(endsAt);
    this.stats.set({ ...EMPTY_STATS });
    this.events.set([]);
    this.running.set(true);
    this.log(true, `Obchod otvorený pre ${settings.shoppers} nakupujúcich na ${settings.durationMinutes} min.`);
    this.timer = setTimeout(() => this.stop(), endsAt - Date.now());

    const ctx: ShopperContext = {
      api: this.trackedApi(),
      random: () => this.random(),
      think: () => this.sleep(between(this.thinkTime[0], this.thinkTime[1], this.random)),
      orderProbability: settings.orderProbability,
      onOrder: (ok, text) => {
        this.bump(ok ? 'ordersPlaced' : 'ordersRejected');
        this.log(ok, text);
      },
    };

    const shopper = async () => {
      while (this.run === run && this.running()) {
        try {
          await runShopperSession(ctx);
        } catch (e) {
          if (this.run !== run) return;
          const status = e instanceof HttpErrorResponse ? e.status : 0;
          this.log(false, `Návšteva zlyhala (HTTP ${status || '?'})`);
          await this.sleep(1000);
        }
        if (this.run === run) this.bump('sessions');
      }
    };

    await Promise.all(Array.from({ length: settings.shoppers }, shopper));
  }

  stop(): void {
    if (!this.running()) return;
    this.run++;
    this.running.set(false);
    this.endsAt.set(null);
    if (this.timer) clearTimeout(this.timer);
    this.timer = null;
    const s = this.stats();
    this.log(true, `Obchod zatvorený: ${s.sessions} návštev, ${s.ordersPlaced} objednávok, ${s.ordersRejected} zlyhaných.`);
    for (const wake of this.wakers) wake();
    this.wakers.clear();
  }

  private sleep(ms: number): Promise<void> {
    if (ms <= 0) return Promise.resolve();
    return new Promise((resolve) => {
      const wake = () => {
        clearTimeout(id);
        this.wakers.delete(wake);
        resolve();
      };
      const id = setTimeout(wake, ms);
      this.wakers.add(wake);
    });
  }

  private bump(key: keyof TrafficStats, by = 1): void {
    this.stats.update((s) => ({ ...s, [key]: s[key] + by }));
  }

  private log(ok: boolean, text: string): void {
    this.events.update((list) => [{ at: Date.now(), ok, text }, ...list].slice(0, 12));
  }

  /** Wraps every gateway call so the page can show request count, failures and latency. */
  private trackedApi(): ShopperApi {
    const track = async <T>(call: () => Promise<T>): Promise<T> => {
      const started = performance.now();
      try {
        return await call();
      } catch (e) {
        this.bump('failedRequests');
        throw e;
      } finally {
        this.stats.update((s) => ({
          ...s,
          requests: s.requests + 1,
          totalLatencyMs: s.totalLatencyMs + (performance.now() - started),
        }));
      }
    };
    const api = this.zrnko;
    return {
      categories: () => track(() => firstValueFrom(api.categories())),
      products: (filter) => track(() => firstValueFrom(api.products(filter))),
      product: (slug) => track(() => firstValueFrom(api.product(slug))),
      createOrder: (c, lines) =>
        track(() =>
          firstValueFrom(api.createOrder({ customerEmail: c.email, customerName: c.name, address: c.address, lines })),
        ),
      order: (id) => track(() => firstValueFrom(api.order(id))),
      loyalty: (email) => track(() => firstValueFrom(api.loyalty(email))),
    };
  }
}
