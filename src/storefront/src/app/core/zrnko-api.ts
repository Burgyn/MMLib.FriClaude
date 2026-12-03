import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { AppConfigService } from './app-config';
import {
  Category,
  ChaosSettings,
  CreateOrderRequest,
  LoyaltyAccount,
  Order,
  Product,
  ProductDetail,
} from './models';

/** Typed client for the Zrnko gateway (`/api/**`). */
@Injectable({ providedIn: 'root' })
export class ZrnkoApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(AppConfigService);

  categories(): Observable<Category[]> {
    return this.http.get<Category[]>(this.config.url('/api/catalog/categories'));
  }

  products(filter: { category?: string | null; search?: string | null } = {}): Observable<Product[]> {
    let params = new HttpParams();
    if (filter.category) params = params.set('category', filter.category);
    if (filter.search) params = params.set('search', filter.search);
    return this.http.get<Product[]>(this.config.url('/api/catalog/products'), { params });
  }

  product(slug: string): Observable<ProductDetail> {
    return this.http.get<ProductDetail>(this.config.url(`/api/catalog/products/${encodeURIComponent(slug)}`));
  }

  createOrder(request: CreateOrderRequest): Observable<Order> {
    return this.http.post<Order>(this.config.url('/api/orders'), request);
  }

  order(id: string): Observable<Order> {
    return this.http.get<Order>(this.config.url(`/api/orders/${encodeURIComponent(id)}`));
  }

  ordersByEmail(email: string): Observable<Order[]> {
    return this.http.get<Order[]>(this.config.url('/api/orders'), {
      params: new HttpParams().set('email', email),
    });
  }

  loyalty(email: string): Observable<LoyaltyAccount> {
    return this.http.get<LoyaltyAccount>(this.config.url(`/api/loyalty/${encodeURIComponent(email)}`));
  }

  chaos(key: string): Observable<ChaosSettings> {
    return this.http.get<ChaosSettings>(this.config.url('/api/warehouse/chaos'), {
      headers: new HttpHeaders({ 'X-Chaos-Key': key }),
    });
  }

  setChaos(key: string, settings: ChaosSettings): Observable<ChaosSettings | null> {
    return this.http.put<ChaosSettings | null>(this.config.url('/api/warehouse/chaos'), settings, {
      headers: new HttpHeaders({ 'X-Chaos-Key': key }),
    });
  }

  /** Invoice PDF links may come back relative to the gateway. */
  absoluteUrl(url: string): string {
    return this.config.url(url);
  }
}
