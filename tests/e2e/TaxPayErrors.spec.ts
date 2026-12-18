import { test, expect } from '@playwright/test';
import { countTable, openPay, payRow, resetPay, startEdit, writeCount } from './fixtures/tax-pay';
import { MOCK_PAY_ERRORS_YEAR, MOCK_PAY_FIRST } from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

const MOCK_API = 'http://localhost:5151';

// One year holds every refusal, and its entry count always answers 400. A 4xx, never a 5xx: a 5xx is retried past the
// expect timeout. Each test resets that year, so they run one at a time.
useMockLock('tax-pay-errors');

test.describe('Pay refusals', () => {
  test.beforeEach(async ({ page }) => {
    await resetPay(page, MOCK_PAY_ERRORS_YEAR);
    await openPay(page, MOCK_PAY_ERRORS_YEAR);
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$1,500.00');
  });

  test('a stale save shows the reload message, closes the editor and keeps the saved amount', async ({ page }) => {
    await startEdit(page, MOCK_PAY_FIRST);
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`, { exact: true }).fill('1800');
    // Another tab saves the row first, so the version in this page is old.
    await page.request.post(`${MOCK_API}/__mock/tax-pay/bump?year=${MOCK_PAY_ERRORS_YEAR}&name=${encodeURIComponent(MOCK_PAY_FIRST)}`);

    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();

    await expect(page.getByRole('alert').filter({
      hasText: 'This changed while you were working. The page was reloaded. Check it, then try again.',
    })).toBeVisible();
    await expect(page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`, { exact: true })).toHaveCount(0);
    await expect(payRow(page, MOCK_PAY_FIRST)).toContainText('$1,500.00');
  });

  test('a 4xx on the entry count fails the panel only', async ({ page }) => {
    await expect(page.getByRole('alert').filter({ hasText: 'The entry count did not load' })).toBeVisible();
    await expect(countTable(page)).toHaveCount(0);
    await expect(payRow(page, MOCK_PAY_FIRST)).toBeVisible();
    await expect(page.getByRole('button', { name: 'Mark pay complete' })).toHaveAttribute('aria-disabled', 'true');
    await expect(page.locator('.blockable-reason')).toContainText('The entry count did not load.');
  });

  test('a permission refusal says so and changes nothing', async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/tax-pay/forbid?year=${MOCK_PAY_ERRORS_YEAR}`);
    await startEdit(page, MOCK_PAY_FIRST);
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`, { exact: true }).fill('1800');

    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();

    await expect(page.getByRole('alert').filter({ hasText: 'You do not have permission to do this.' })).toBeVisible();
    await expect(page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`, { exact: true })).toHaveValue(/1800/);
  });

  test('an amount of zero is refused on the page and nothing is sent', async ({ page }) => {
    await startEdit(page, MOCK_PAY_FIRST);
    await page.getByLabel(`Amount for ${MOCK_PAY_FIRST}`, { exact: true }).fill('0');

    await payRow(page, MOCK_PAY_FIRST).getByRole('button', { name: 'Save' }).click();

    await expect(page.getByRole('alert').filter({ hasText: 'Enter an amount above $0.00.' })).toBeVisible();
    expect(await writeCount(page, MOCK_PAY_ERRORS_YEAR)).toBe(0);
  });
});
