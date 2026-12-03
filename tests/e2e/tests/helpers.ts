import { APIRequestContext, Page, expect, request } from '@playwright/test';

export const CHAOS_KEY = process.env.CHAOS_KEY ?? 'local-chaos';

export interface ApiProduct {
  id: string;
  slug: string;
  name: string;
  price: number;
  inStock: boolean;
}

/** API context pointed at the gateway (or the storefront dev server, which proxies /api). */
export async function api(): Promise<APIRequestContext> {
  const baseURL = process.env.API_URL ?? process.env.BASE_URL ?? 'http://localhost:4200';
  return request.newContext({ baseURL });
}

export function uniqueEmail(prefix = 'e2e'): string {
  return `${prefix}+${Date.now()}${Math.floor(Math.random() * 1000)}@zrnko.test`;
}

export async function inStockProduct(ctx: APIRequestContext): Promise<ApiProduct> {
  const response = await ctx.get('/api/catalog/products');
  expect(response.ok(), 'catalog must be reachable').toBeTruthy();
  const products = (await response.json()) as ApiProduct[];
  const product = products.find((p) => p.inStock);
  expect(product, 'at least one product must be in stock').toBeTruthy();
  return product!;
}

export async function setChaos(ctx: APIRequestContext, latencyMs: number, failureRate: number): Promise<void> {
  const response = await ctx.put('/api/warehouse/chaos', {
    headers: { 'X-Chaos-Key': CHAOS_KEY },
    data: { latencyMs, failureRate },
  });
  expect(response.ok(), `chaos PUT returned ${response.status()}`).toBeTruthy();
}

/** Adds the product to the cart from its detail page and fills the checkout form (does not submit). */
export async function fillCheckout(page: Page, product: ApiProduct, email: string): Promise<void> {
  await page.goto(`/produkt/${product.slug}`);
  await page.getByTestId('add-to-cart').click();
  await expect(page.getByTestId('nav-cart')).toContainText('1');
  await page.goto('/kosik');
  await expect(page.getByTestId('cart-line')).toHaveCount(1);
  await page.getByTestId('go-checkout').click();

  await page.getByTestId('name').fill('Jana Testovacia');
  await page.getByTestId('email').fill(email);
  await page.getByTestId('street').fill('Univerzitná 8215/1');
  await page.getByTestId('city').fill('Žilina');
  await page.getByTestId('zip').fill('010 26');
}

/** Clears the persisted cart so tests are independent. */
export async function resetCart(page: Page): Promise<void> {
  await page.goto('/');
  await page.evaluate(() => localStorage.removeItem('zrnko.cart.v1'));
}
