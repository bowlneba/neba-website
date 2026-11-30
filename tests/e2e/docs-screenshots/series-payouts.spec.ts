import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';

import { gotoInteractive } from '../blazor';
import {
  MOCK_FINALE_DONE_ID,
  MOCK_FINALE_RUN_ID,
  MOCK_PAYOUTS_ID,
  perProjectAdvancementSeriesId,
} from '../mock-api/mock-api-server';

/**
 * Generates the screenshots embedded in docs/help/series-payouts.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 *
 * Each shot resets its Series first. The few that save a change do so against the mock server only.
 */

const outDir = path.join('docs', 'help', 'images', 'series-payouts');
const MOCK_API = 'http://localhost:5151';
const STAFF = 'Series.EditSeries,Series.MakeStageOfficial,Series.ManagePayouts,Series.ManageFinale';

const seriesId = (baseId: string) => perProjectAdvancementSeriesId(baseId, 'chrome');
const shot = (name: string) => path.join(outDir, `${name}.png`);
const confirm = (page: Page) => page.locator('.confirm-action-modal-confirm:visible');
const cancel = (page: Page) => page.locator('.confirm-action-modal-cancel:visible');

async function open(page: Page, baseId: string, suffix = '', permissions: string | null = STAFF) {
  const id = seriesId(baseId);
  const reset = await page.request.post(`${MOCK_API}/__mock/series-advancement/reset?seriesId=${id}`);
  expect(reset.status()).toBe(204);

  if (permissions) await page.request.post(`/__test/login?permissions=${permissions}`);
  await gotoInteractive(page, `/series/${id}${suffix}`);
}

test.describe.configure({ mode: 'serial' });

test.describe('series-payouts help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test('the Prize Fund page', async ({ page }) => {
    // Tall enough that the sticky Save bar sits below the rows.
    await page.setViewportSize({ width: 1200, height: 1300 });
    await open(page, MOCK_PAYOUTS_ID, '/prize-fund');
    await expect(page.getByLabel('Amount for 1st')).toBeVisible();
    await page.screenshot({ path: shot('prize-fund'), animations: 'disabled' });
  });

  test('the prize fund card visitors see', async ({ page }) => {
    await open(page, MOCK_PAYOUTS_ID, '/prize-fund');
    for (const [position, value] of [['3rd', '200'], ['4th', '150'], ['5th', '100'], ['6th', '100']]) {
      const input = page.getByLabel(`Amount for ${position}`);
      // The page offers four rows for this Series; the rest are added.
      if (!(await input.count())) await page.getByRole('button', { name: 'Add position' }).click();
      await input.fill(value);
    }
    await page.getByRole('button', { name: 'Save prize fund' }).click();
    const card = page.getByTestId('series-prize-fund');
    await expect(card).toContainText('5th to 6th');
    await page.mouse.move(0, 0);
    await card.screenshot({ path: shot('public-prize-fund'), animations: 'disabled' });
  });

  test('Mark the Placement round official, with amounts', async ({ page }) => {
    await page.setViewportSize({ width: 1200, height: 900 });
    // The fixture has no amounts below the cut yet, so set them first.
    await open(page, MOCK_PAYOUTS_ID, '/prize-fund');
    await page.getByLabel('Amount for 3rd').fill('200');
    await page.getByLabel('Amount for 4th').fill('150');
    await page.getByRole('button', { name: 'Save prize fund' }).click();
    await page.getByTestId('series-stage-card').nth(3).getByTestId('stage-make-official').click();
    await expect(page.getByTestId('payout-total')).toBeVisible();
    await page.screenshot({ path: shot('mark-placement'), animations: 'disabled' }); // animations: 'disabled' ends the fade-in
    await cancel(page).click();
  });

  test('the Finale panel and Replace', async ({ page }) => {
    await open(page, MOCK_FINALE_RUN_ID);
    const panel = page.getByTestId('series-finale-panel');
    await panel.screenshot({ path: shot('finale-panel') });
    await panel.getByRole('button', { name: /^Replace / }).first().click();
    await expect(page.getByTestId('replace-effect')).toBeVisible();
    await page.screenshot({ path: shot('replace'), animations: 'disabled' });
  });

  test('the finishing order and Mark Finale official', async ({ page }) => {
    await open(page, MOCK_FINALE_RUN_ID);
    await page.getByTestId('finale-order').click();
    for (const [place, index] of [['1st', 2], ['2nd', 1]] as const) {
      const select = page.getByLabel(`${place} place`);
      await select.selectOption((await select.locator('option').nth(index).getAttribute('value')) as string);
    }
    await expect(page.getByTestId('order-save')).toBeEnabled();
    await page.screenshot({ path: shot('finishing-order'), animations: 'disabled' });
    await page.getByTestId('order-save').click();
    await page.getByTestId('finale-mark-official').click();
    await expect(page.getByText('Mark the Finale official?')).toBeVisible();
    await page.screenshot({ path: shot('mark-finale'), animations: 'disabled' });
    await cancel(page).click();
  });

  test('final standings in the Placement card and Edit payouts', async ({ page }) => {
    await open(page, MOCK_FINALE_DONE_ID);
    const card = page.getByTestId('series-stage-card').nth(3);
    await card.screenshot({ path: shot('admin-standings') });
    await card.getByRole('button', { name: 'Edit payouts' }).click();
    await expect(page.getByTestId('edit-payouts-save')).toBeVisible();
    await page.screenshot({ path: shot('edit-payouts'), animations: 'disabled' });
  });

  test('the Recompute confirmation with payouts to clear', async ({ page }) => {
    await open(page, MOCK_FINALE_DONE_ID);
    await page.getByTestId('series-stage-card').nth(3).getByTestId('stage-recompute').click();
    await expect(confirm(page)).toBeVisible();
    await page.screenshot({ path: shot('recompute-confirm'), animations: 'disabled' });
    await cancel(page).click();
  });

  test('what visitors see', async ({ page }) => {
    await page.context().clearCookies();
    await open(page, MOCK_FINALE_DONE_ID, '', null);
    await expect(page.getByTestId('series-champion')).toBeVisible();
    await page.screenshot({ path: shot('public-final'), animations: 'disabled' });
  });

  test('the Series list with a Champion', async ({ page }) => {
    await gotoInteractive(page, '/series');
    await expect(page.locator('.series-champion-pill')).toBeVisible();
    await page.screenshot({ path: shot('public-series-list'), animations: 'disabled' });
  });

  test('changing an official finishing order', async ({ page }) => {
    await open(page, MOCK_FINALE_DONE_ID);
    await page.getByTestId('finale-order').click();
    for (const [place, index] of [['1st', 2], ['2nd', 1]] as const) {
      const select = page.getByLabel(`${place} place`);
      await select.selectOption((await select.locator('option').nth(index).getAttribute('value')) as string);
    }
    await page.getByTestId('order-save').click();
    await expect(page.getByText('Change an official result?')).toBeVisible();
    await page.screenshot({ path: shot('change-order-confirm'), animations: 'disabled' });
  });

  test('Mark official with amounts missing', async ({ page }) => {
    await open(page, MOCK_PAYOUTS_ID);
    await page.getByTestId('series-stage-card').nth(3).getByTestId('stage-make-official').click();
    await expect(page.getByTestId('payout-missing')).toBeVisible();
    await page.screenshot({ path: shot('mark-missing'), animations: 'disabled' });
    await cancel(page).click();
  });

  test('the gap warning and a refused save on the Prize Fund page', async ({ page }) => {
    await page.setViewportSize({ width: 1200, height: 1300 });
    await open(page, MOCK_PAYOUTS_ID, '/prize-fund');
    await page.getByLabel('Amount for 4th').fill('150');
    await expect(page.getByTestId('prize-fund-gaps')).toBeVisible();
    await page.screenshot({ path: shot('prize-fund-gap'), animations: 'disabled' });

    const failPath = `/series/${seriesId(MOCK_PAYOUTS_ID)}/prize-fund`;
    await page.request.post(
      `${MOCK_API}/__mock/fail?path=${failPath}&status=409&detail=This Series changed after you loaded it.`);
    await page.getByRole('button', { name: 'Save prize fund' }).click();
    await expect(page.getByTestId('prize-fund-error')).toBeVisible();
    await page.screenshot({ path: shot('prize-fund-conflict'), animations: 'disabled' });
    await page.request.post(`${MOCK_API}/__mock/reset?path=${failPath}`);
  });
});

