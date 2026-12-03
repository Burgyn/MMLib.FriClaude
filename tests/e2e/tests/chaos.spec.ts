import { expect, test } from '@playwright/test';
import { api, fillCheckout, inStockProduct, resetCart, setChaos, uniqueEmail } from './helpers';

test.describe('Výpadok skladu', () => {
  test.afterEach(async () => {
    // Always leave the warehouse healthy, even when the test fails.
    const ctx = await api();
    await setChaos(ctx, 0, 0);
  });

  test('keď sklad neodpovedá, checkout zobrazí chybu 503', async ({ page }) => {
    const ctx = await api();
    const product = await inStockProduct(ctx);
    await setChaos(ctx, 0, 1);

    await resetCart(page);
    await fillCheckout(page, product, uniqueEmail('chaos'));
    await page.getByTestId('place-order').click();

    const error = page.getByTestId('checkout-error');
    await expect(error).toBeVisible({ timeout: 45_000 });
    await expect(error).toHaveAttribute('data-kind', 'warehouse-down');
    await expect(error).toContainText('Sklad momentálne neodpovedá');
    // The cart is kept so the customer can retry.
    await expect(page.getByTestId('nav-cart')).toContainText('1');
  });

  test('vypredaný produkt má odznak a nedá sa pridať do košíka', async ({ page }) => {
    const ctx = await api();
    const products = (await (await ctx.get('/api/catalog/products')).json()) as { slug: string; inStock: boolean }[];
    const soldOut = products.find((p) => !p.inStock);
    test.skip(!soldOut, 'V seed dátach nie je žiadny vypredaný produkt.');

    await page.goto(`/produkt/${soldOut!.slug}`);
    await expect(page.getByTestId('out-of-stock')).toBeVisible();
    await expect(page.getByTestId('add-to-cart')).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Momentálne vypredané' })).toBeDisabled();
  });
});
