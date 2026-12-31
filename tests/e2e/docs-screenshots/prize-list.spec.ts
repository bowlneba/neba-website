import { test, expect } from '@playwright/test';
import path from 'node:path';

import { gotoInteractive } from '../blazor';
import { mockSavingPrizeListTournament } from '../mock-api/mock-prize-list';

/**
 * Generates the screenshots embedded in docs/help/prize-list.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const dir = path.join('docs', 'help', 'images', 'prize-list');
const MOCK_API = 'http://localhost:5151';

test.use({ viewport: { width: 1200, height: 900 } });

test('prize list help screenshots', async ({ page }) => {
  const id = mockSavingPrizeListTournament(test.info().project.name);
  await page.request.post(`${MOCK_API}/__mock/prize-list/reset?id=${id}`);
  await page.request.post('/__test/login?permissions=Tournaments.ManagePrizeList,Tournaments.ViewArtifacts');

  await gotoInteractive(page, `/tournaments/${id}/portal/prize-list`);
  await expect(page.getByRole('group', { name: 'Place prizes' })).toBeVisible();
  await page.screenshot({ path: path.join(dir, 'prize-list.png') });
  await page.getByRole('group', { name: 'High side cut' }).screenshot({ path: path.join(dir, 'side-cut.png') });
  await page.getByRole('group', { name: 'Place prizes' }).screenshot({ path: path.join(dir, 'places.png') });

  await page.getByRole('button', { name: 'Remove ball 2' }).click();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('The prize list was saved.')).toBeVisible();
  await page.getByRole('button', { name: 'Make prize list' }).click();
  await expect(page.getByText('Both copies were saved.')).toBeVisible();
  await page.locator('.pl-copies').screenshot({ path: path.join(dir, 'copies.png') });
});
