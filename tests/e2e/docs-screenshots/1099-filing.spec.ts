import path from 'node:path';
import { test, expect } from '@playwright/test';
import {
  MOCK_FILING_FOLLOW_UP_YEAR, MOCK_FILING_NEC_YEAR, MOCK_FILING_PROBLEM_YEAR, MOCK_FILING_YEAR,
} from '../mock-api/mock-tax-filing';
import { filingPage, panel, resetFiling, signInToFile, stage } from '../fixtures/tax-filing';

/** Generates the screenshots embedded in docs/help/1099-filing.md (ADR-0007). */

const outDir = path.join('docs', 'help', 'images', '1099-filing');
const shot = (name: string) => path.join(outDir, `${name}.png`);

test.describe('1099-filing help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('prepare', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_YEAR));
    await expect(panel(page).getByRole('button', { name: /^Prepare \d+ return/ })).toBeVisible();
    await page.screenshot({ path: shot('prepare') });
  });

  test('drafts and follow up', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_FOLLOW_UP_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_FOLLOW_UP_YEAR));
    await stage(page, 'Check and file').click();
    await expect(panel(page).getByRole('table')).toBeVisible();
    await page.screenshot({ path: shot('drafts') });
    await stage(page, 'Follow up').click();
    await expect(panel(page).getByRole('heading', { name: /^Sent/ })).toBeVisible();
    await page.screenshot({ path: shot('follow-up') });
  });

  test('1099-NEC', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_NEC_YEAR, 'nec');
    await signInToFile(page, info, filingPage(MOCK_FILING_NEC_YEAR, '1099-nec'));
    await expect(panel(page).getByRole('button', { name: 'Prepare 2 returns' })).toBeVisible();
    await page.screenshot({ path: shot('nec') });
  });

  test('file confirmation', async ({ page }, info) => {
    await resetFiling(page, info, MOCK_FILING_PROBLEM_YEAR);
    await signInToFile(page, info, filingPage(MOCK_FILING_PROBLEM_YEAR));
    await stage(page, 'Check and file').click();
    await panel(page).getByRole('button', { name: 'File 2 returns' }).click();
    await expect(page.getByRole('dialog').getByRole('textbox')).toBeVisible();
    // The box fades in; without this the picture can catch it before it shows.
    await page.screenshot({ path: shot('confirm'), animations: 'disabled' });
  });
});
