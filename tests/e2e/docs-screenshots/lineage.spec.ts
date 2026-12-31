import { test, expect } from '@playwright/test';
import path from 'node:path';

import { gotoInteractive } from '../blazor';
import { mockWritableLineageTournament } from '../mock-api/mock-lineage';

/**
 * Generates the screenshots embedded in docs/help/lineage.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const dir = path.join('docs', 'help', 'images', 'lineage');
const MOCK_API = 'http://localhost:5151';

test.use({ viewport: { width: 1280, height: 900 } });

test('lineage help screenshots', async ({ page }) => {
  const id = mockWritableLineageTournament(test.info().project.name);
  await page.request.post(`${MOCK_API}/__mock/lineage/reset?id=${id}`);
  await page.request.post('/__test/login?permissions=Tournaments.ManageLineage,Tournaments.ViewArtifacts');

  await gotoInteractive(page, `/tournaments/${id}/portal/lineage`);
  await page.getByRole('textbox', { name: 'Lineage rate' }).fill('3.00');
  await page.getByRole('button', { name: 'Save amounts' }).click();
  await expect(page.getByText('The lineage amounts were saved.')).toBeVisible();
  await expect(page.getByText('The lineage amounts were saved.')).toBeHidden({ timeout: 15_000 });
  await page.screenshot({ path: path.join(dir, 'lineage.png'), fullPage: true });
  await page.locator('.ln-stack').screenshot({ path: path.join(dir, 'amounts.png') });

  await page.getByRole('button', { name: 'Make official', exact: true }).click();
  await expect(page.getByText('This statement includes projected games')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Make official anyway' })).toBeInViewport({ ratio: 1 });
  await page.waitForTimeout(600);
  await page.screenshot({ path: path.join(dir, 'warning.png'), animations: 'disabled' });
  await page.getByRole('button', { name: 'Make official anyway' }).click();

  const official = page.getByRole('region', { name: 'Official statement' });
  await expect(official).toBeVisible();
  await official.screenshot({ path: path.join(dir, 'official.png') });
});
