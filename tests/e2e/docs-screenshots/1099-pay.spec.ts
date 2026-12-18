import path from 'node:path';
import { test, expect } from '@playwright/test';
import { countTable, openPay, payRow, resetPay } from '../fixtures/tax-pay';
import {
  MOCK_PAY_FIRST, MOCK_PAY_FOLLOW_UP_YEAR, MOCK_PAY_WARNINGS_YEAR, MOCK_PAY_YEAR,
} from '../mock-api/mock-tax-pay';

/** Generates the screenshots embedded in docs/help/1099-pay.md (ADR-0007). Saves nothing. */

const outDir = path.join('docs', 'help', 'images', '1099-pay');
const shot = (name: string) => path.join(outDir, `${name}.png`);

test.describe('1099-pay help screenshots', () => {
  // Wide enough for the side panel to sit beside the list.
  test.use({ viewport: { width: 1440, height: 900 } });

  test('pay page', async ({ page }) => {
    await resetPay(page, MOCK_PAY_YEAR);
    await openPay(page, MOCK_PAY_YEAR);
    await expect(payRow(page, MOCK_PAY_FIRST)).toBeVisible();
    await expect(countTable(page)).toBeVisible();
    await page.screenshot({ path: shot('pay') });
  });

  test('start from last year', async ({ page }) => {
    await resetPay(page, MOCK_PAY_FOLLOW_UP_YEAR);
    await openPay(page, MOCK_PAY_FOLLOW_UP_YEAR);
    await page.getByRole('button', { name: 'Start from last year' }).click();
    await expect(page.getByText('Not saved yet').first()).toBeVisible();
    await page.screenshot({ path: shot('start-from-last-year') });
  });

  test('count changed and warnings', async ({ page }) => {
    await resetPay(page, MOCK_PAY_WARNINGS_YEAR);
    await openPay(page, MOCK_PAY_WARNINGS_YEAR);
    await expect(page.getByText('Entered with').first()).toBeVisible();
    await page.screenshot({ path: shot('count-changed') });
    await page.getByRole('button', { name: 'Mark pay complete' }).click();
    await expect(page.getByRole('dialog')).toBeVisible();
    // The box fades in; without this the picture can catch it before it shows.
    await page.screenshot({ path: shot('complete-warning'), animations: 'disabled' });
  });
});
