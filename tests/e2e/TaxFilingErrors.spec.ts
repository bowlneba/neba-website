import { test, expect } from '@playwright/test';
import { enterCode, filingPage, panel, resetFiling, signInToFile, stage } from './fixtures/tax-filing';
import { MOCK_FILING_PROBLEM_YEAR, mockTaxEarnerName } from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

// Each test resets the one problem year, so they run one at a time.
useMockLock('tax-filing-errors');

test.describe('1099 Filing refusals', () => {
  test.beforeEach(async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_PROBLEM_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_PROBLEM_YEAR));
  });

  test('a 409 on Prepare shows the reason and keeps what was typed', async ({ page }) => {
    await stage(page, 'Prepare').click();
    const reason = page.getByLabel(/^Reason for filing/).filter({ visible: true });
    await reason.fill('Confirmed by phone.');

    await page.getByRole('button', { name: 'Prepare 1 return' }).click();
    await enterCode(page);

    await expect(page.getByRole('alert').filter({ hasText: 'Another filing action is in progress.' })).toBeVisible();
    await expect(reason).toHaveValue('Confirmed by phone.');
    await expect(panel(page)).toContainText(mockTaxEarnerName(7)!);
  });

  test('a File that runs out of credit says some may have been sent', async ({ page }) => {
    await page.getByRole('button', { name: 'File 2 returns' }).click();
    await page.getByRole('dialog').getByRole('textbox').fill('2');
    await page.getByRole('dialog').getByRole('button', { name: 'File 2 returns' }).click();
    await enterCode(page);

    await expect(page.getByRole('alert').filter({ hasText: 'Some may already have been sent.' }))
      .toBeVisible({ timeout: 15_000 });
    await expect(page.getByRole('button', { name: 'File 2 returns' })).toBeVisible();
  });

  test('a permission refusal says so and changes nothing', async ({ page }) => {
    await page.getByRole('button', { name: 'Discard all drafts' }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Discard all drafts' }).click();
    await enterCode(page);

    await expect(page.getByRole('alert').filter({ hasText: 'You do not have permission to do this.' })).toBeVisible();
    await expect(panel(page).locator('tbody tr')).toHaveCount(2);
  });
});
