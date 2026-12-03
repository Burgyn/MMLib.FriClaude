import { expect, test } from '@playwright/test';
import { api, fillCheckout, inStockProduct, resetCart, uniqueEmail } from './helpers';

test.describe('Objednávka', () => {
  test.beforeEach(async ({ page }) => resetCart(page));

  test('pridanie do košíka a checkout končí potvrdením s číslom objednávky', async ({ page }) => {
    const ctx = await api();
    const product = await inStockProduct(ctx);

    await fillCheckout(page, product, uniqueEmail('checkout'));
    await page.getByTestId('place-order').click();

    await expect(page).toHaveURL(/\/objednavka\//, { timeout: 30_000 });
    await expect(page.getByTestId('order-number')).toHaveText(/\S+/);
    await expect(page.getByTestId('order-total')).toContainText('€');
    await expect(page.getByTestId('nav-cart')).toContainText('0');

    // Invoice is produced asynchronously (OrderPlaced → invoicing); the page polls until it appears.
    await expect(page.getByTestId('invoice-link')).toBeVisible({ timeout: 40_000 });
    await expect(page.getByTestId('invoice-link')).toHaveText(/Stiahnuť faktúru \(PDF\)/);
  });

  test('vernostné body sa po objednávke zobrazia v Mojom účte', async ({ page }) => {
    const ctx = await api();
    const product = await inStockProduct(ctx);
    const email = uniqueEmail('loyalty');

    await fillCheckout(page, product, email);
    await page.getByTestId('place-order').click();
    await expect(page.getByTestId('order-number')).toBeVisible({ timeout: 30_000 });
    const orderNumber = (await page.getByTestId('order-number').textContent())!.trim();

    await page.goto('/ucet');
    await page.getByTestId('account-email').fill(email);

    // Loyalty is eventually consistent (Service Bus) — retry the lookup until points land.
    await expect(async () => {
      await page.getByTestId('account-submit').click();
      await expect(page.getByTestId('loyalty-history')).toContainText(orderNumber, { timeout: 2_000 });
      await expect(page.getByTestId('account-points')).toHaveText(/^[1-9]\d*$/, { timeout: 2_000 });
    }).toPass({ timeout: 45_000, intervals: [1_000, 2_000, 3_000] });

    await expect(page.getByTestId('account-tier')).toHaveText(/zrnko/i);
    await expect(page.getByTestId('loyalty-history')).toContainText(orderNumber);
    await expect(page.getByTestId('account-order').filter({ hasText: orderNumber })).toBeVisible();
  });
});
