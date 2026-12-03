import { expect, test } from '@playwright/test';

test.describe('Katalóg', () => {
  test('prehliadanie katalógu a otvorenie detailu produktu', async ({ page }) => {
    await page.goto('/');
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();

    await page.getByRole('navigation', { name: 'Hlavná navigácia' }).getByRole('link', { name: 'Obchod' }).click();
    await expect(page).toHaveURL(/\/obchod/);

    const cards = page.getByTestId('product-card');
    await expect(cards.first()).toBeVisible();
    expect(await cards.count()).toBeGreaterThan(0);

    const name = (await cards.first().getByRole('heading').textContent())?.trim() ?? '';
    await cards.first().click();

    await expect(page).toHaveURL(/\/produkt\//);
    await expect(page.getByTestId('product-name')).toHaveText(name);
    await expect(page.getByTestId('product-price')).toContainText('€');
  });

  test('vyhľadávanie filtruje ponuku', async ({ page }) => {
    await page.goto('/obchod');
    const cards = page.getByTestId('product-card');
    await expect(cards.first()).toBeVisible();
    const total = await cards.count();

    await page.getByTestId('search').fill('neexistujucakavaxyz');
    await expect(page.getByText('Nič sme nenašli.')).toBeVisible();

    await page.getByRole('button', { name: 'Zobraziť celú ponuku' }).click();
    await expect(cards).toHaveCount(total);
  });
});
