import { test, expect, type Page, type TestInfo } from '@playwright/test';

import { gotoInteractive } from './blazor';
import {
  MOCK_FINALE_DONE_ID,
  MOCK_FINALE_RUN_ID,
  MOCK_NO_FINALE_ID,
  MOCK_PAYOUTS_ID,
  perProjectAdvancementSeriesId,
} from './mock-api/mock-api-server';

// The prize fund and payout screens. The three Playwright projects share one mock server and the writes change the
// fixture, so every test uses its project's copy of the Series id and resets it first. The file runs in serial.
test.describe.configure({ mode: 'serial' });

const MOCK_API = 'http://localhost:5151';
const PAYOUT_ADMIN = 'Series.EditSeries,Series.MakeStageOfficial,Series.ManagePayouts';
const TOURNAMENT_DIRECTOR = 'Series.MakeStageOfficial';

const seriesIdFor = (testInfo: TestInfo) => perProjectAdvancementSeriesId(MOCK_PAYOUTS_ID, testInfo.project.name);

async function resetSeries(page: Page, seriesId: string) {
  const response = await page.request.post(`${MOCK_API}/__mock/series-advancement/reset?seriesId=${seriesId}`);
  expect(response.status()).toBe(204);
}

async function openPrizeFund(page: Page, seriesId: string, permissions: string) {
  await page.request.post(`/__test/login?permissions=${permissions}`);
  await gotoInteractive(page, `/series/${seriesId}/prize-fund`);
}

const amount = (page: Page, position: string) => page.getByLabel(`Amount for ${position}`);
const save = (page: Page) => page.getByRole('button', { name: 'Save prize fund' });
const toast = (page: Page) => page.locator('.neba-toast');

test.describe('Series prize fund', () => {
  test.afterEach(async ({ page }, testInfo) => {
    await page.request.post(`${MOCK_API}/__mock/reset?path=/series/${seriesIdFor(testInfo)}/prize-fund`);
  });

  test('saves the amounts, which are still there after a reload', async ({ page }, testInfo) => {
    const seriesId = seriesIdFor(testInfo);
    await resetSeries(page, seriesId);
    await openPrizeFund(page, seriesId, PAYOUT_ADMIN);
    await expect(amount(page, '1st')).toHaveValue('1000');

    await amount(page, '3rd').fill('250.50');
    await save(page).click();

    await expect(toast(page)).toContainText('Prize fund saved.');
    await expect(page).toHaveURL(new RegExp(`/series/${seriesId}$`));
    await gotoInteractive(page, `/series/${seriesId}/prize-fund`);
    await expect(amount(page, '3rd')).toHaveValue('250.5');
  });

  test('is reached from the Series page', async ({ page }, testInfo) => {
    const seriesId = seriesIdFor(testInfo);
    await resetSeries(page, seriesId);
    await page.request.post(`/__test/login?permissions=${PAYOUT_ADMIN}`);
    await gotoInteractive(page, `/series/${seriesId}`);

    await page.getByRole('link', { name: 'Prize fund' }).click();

    await expect(page.getByRole('heading', { name: 'Prize fund' })).toBeVisible();
  });

  test('keeps the typed amounts on a conflict and asks before leaving', async ({ page }, testInfo) => {
    const seriesId = seriesIdFor(testInfo);
    await resetSeries(page, seriesId);
    await openPrizeFund(page, seriesId, PAYOUT_ADMIN);
    await page.request.post(
      `${MOCK_API}/__mock/fail?path=/series/${seriesId}/prize-fund&status=409&detail=This Series changed after you loaded it.`);
    // The load already happened; only the save meets the failure.
    await amount(page, '3rd').fill('75');

    await save(page).click();

    await expect(page.getByTestId('prize-fund-error')).toContainText('This Series changed after you loaded it.');
    await expect(amount(page, '3rd')).toHaveValue('75');

    await page.getByRole('button', { name: 'Back to the Series' }).click();
    await expect(page.getByText('You have unsaved changes.')).toBeVisible();
    await page.getByRole('button', { name: 'Stay' }).click();
    await expect(amount(page, '3rd')).toHaveValue('75');
  });

  test('marks a bad amount and saves nothing', async ({ page }, testInfo) => {
    const seriesId = seriesIdFor(testInfo);
    await resetSeries(page, seriesId);
    await openPrizeFund(page, seriesId, PAYOUT_ADMIN);

    await amount(page, '3rd').fill('abc');
    await save(page).click();

    await expect(page.getByText('Enter 0 to 99,999.99.')).toBeVisible();
    await expect(page).toHaveURL(new RegExp(`/series/${seriesId}/prize-fund$`));
  });

  test('is closed to a user without Series.ManagePayouts', async ({ page }, testInfo) => {
    const seriesId = seriesIdFor(testInfo);
    await openPrizeFund(page, seriesId, TOURNAMENT_DIRECTOR);

    await expect(page.getByText("You don't have permission to manage this prize fund.")).toBeVisible();
  });
});

test.describe('Series payouts at Mark official', () => {
  test('is refused for missing amounts, then saves a tie split', async ({ page }, testInfo) => {
    const seriesId = seriesIdFor(testInfo);
    await resetSeries(page, seriesId);
    await page.request.post(`/__test/login?permissions=${PAYOUT_ADMIN}`);
    await gotoInteractive(page, `/series/${seriesId}`);
    const placement = page.getByTestId('series-stage-card').nth(3);
    const confirm = page.locator('.confirm-action-modal-confirm:visible');

    await placement.getByTestId('stage-make-official').click();

    await expect(page.getByTestId('payout-missing')).toContainText('No amount is set for 3rd, 4th.');
    await expect(confirm).toBeDisabled();

    await page.getByRole('button', { name: 'Set it in the prize fund.' }).click();
    await amount(page, '3rd').fill('200');
    await amount(page, '4th').fill('150');
    await save(page).click();
    await expect(page).toHaveURL(new RegExp(`/series/${seriesId}$`));

    await page.getByTestId('series-stage-card').nth(3).getByTestId('stage-make-official').click();
    await page.getByLabel(/^Amount for 3rd,/).fill('175');
    await page.getByLabel(/^Amount for 4th,/).fill('175');
    await expect(page.getByTestId('payout-total')).toHaveText('$350');
    const placementId = await page.getByTestId('series-stage-card').nth(3).getAttribute('data-stage-id');
    await confirm.click();

    await expect(toast(page)).toContainText('Placement round marked official. 2 payouts saved.');
    await expect(page.getByTestId('series-stage-card').nth(3).getByTestId('stage-status')).toContainText('Official');

    // Only the two changed amounts are sent.
    const sent = await page.request.get(
      `${MOCK_API}/__mock/last-request?method=PUT&path=${encodeURIComponent(`/series/${seriesId}/stages/${placementId}/official`)}`);
    expect(await sent.text()).toMatch(/"position":3,"amount":175\}.*"position":4,"amount":175\}/);

    // Then one amount is corrected from the Placement card.
    await page.getByRole('button', { name: 'Edit payouts' }).click();
    await page.getByLabel(/^Amount for 3rd,/).fill('180');
    await page.getByTestId('edit-payouts-save').click();
    await expect(toast(page).filter({ hasText: 'Payouts saved.' })).toBeVisible();
    await expect(page.locator('.series-detail__sum')).toContainText('$355');
  });
});

test.describe('Series Finale', () => {
  const finaleIdFor = (testInfo: TestInfo) => perProjectAdvancementSeriesId(MOCK_FINALE_RUN_ID, testInfo.project.name);

  async function openFinale(page: Page, seriesId: string) {
    await resetSeries(page, seriesId);
    await page.request.post(`/__test/login?permissions=${PAYOUT_ADMIN},Series.ManageFinale`);
    await gotoInteractive(page, `/series/${seriesId}`);
    await expect(page.getByTestId('series-finale-panel')).toBeVisible();
  }

  // Picks the finalist at the given list index for a place, with the keyboard.
  async function pickByKeyboard(page: Page, place: string, index: number) {
    const select = page.getByLabel(`${place} place`);
    const value = await select.locator('option').nth(index).getAttribute('value');
    await select.focus();
    await select.selectOption(value as string);
    await expect(select).toHaveValue(value as string);
  }

  test('replaces a finalist, enters the order, marks the Finale official, then changes the official order', async ({ page }, testInfo) => {
    const seriesId = finaleIdFor(testInfo);
    await openFinale(page, seriesId);
    const panel = page.getByTestId('series-finale-panel');
    const confirm = page.locator('.confirm-action-modal-confirm:visible');

    await panel.getByRole('button', { name: /^Replace / }).first().click();
    await expect(page.getByTestId('replace-effect')).toBeVisible();
    await page.getByTestId('replace-save').click();
    await expect(toast(page)).toContainText('Finalist replaced.');
    await expect(panel).toContainText('Replacement');

    await page.getByTestId('finale-order').click();
    await pickByKeyboard(page, '1st', 2);
    await pickByKeyboard(page, '2nd', 1);
    await page.getByTestId('order-save').click();
    await expect(page.getByTestId('finale-status')).toHaveText('Order entered, not public');

    await page.getByTestId('finale-mark-official').click();
    await confirm.click();
    await expect(page.getByTestId('finale-status')).toHaveText('Official');

    // The list now runs in finishing order, so the second finalist listed is the one to move up.
    await page.getByTestId('finale-order').click();
    await pickByKeyboard(page, '1st', 2);
    await pickByKeyboard(page, '2nd', 1);
    await page.getByTestId('order-save').click();
    await expect(page.getByText('Change an official result?')).toBeVisible();
    await confirm.click();
    await expect(page.getByTestId('finale-status')).toHaveText('Order entered, not public');
  });
});

test.describe('Series standings for visitors', () => {
  async function visit(page: Page, baseId: string, testInfo: TestInfo) {
    const seriesId = perProjectAdvancementSeriesId(baseId, testInfo.project.name);
    await resetSeries(page, seriesId);
    await page.context().clearCookies();
    await gotoInteractive(page, `/series/${seriesId}`);
  }

  const group = (page: Page, key: string) => page.locator(`[data-testid="standings-group"][data-group="${key}"]`);

  test('with only the Placement Round Official, hides the finalists and names no Champion', async ({ page }, testInfo) => {
    await visit(page, MOCK_FINALE_RUN_ID, testInfo);

    await expect(page.getByTestId('series-standings')).toContainText('Total paid so far');
    await expect(page.getByTestId('series-champion')).toHaveCount(0);
    await expect(group(page, 'below').getByRole('table')).toBeVisible();
    await group(page, 'fin').getByRole('button').click();
    await expect(group(page, 'fin')).toContainText('In the Finale');
    await group(page, 'fin').getByRole('button').click();
    await expect(group(page, 'fin').getByRole('table')).toHaveCount(0);
  });

  test('with the Finale Official, names the Champion with the final standings', async ({ page }, testInfo) => {
    await visit(page, MOCK_FINALE_DONE_ID, testInfo);

    await expect(page.getByTestId('series-champion')).toContainText('Series Champion');
    await expect(page.getByTestId('series-champion')).toContainText('$1,000');
    await expect(page.getByTestId('series-standings')).toContainText('Final standings');
    await expect(group(page, 'fin').getByRole('row')).toHaveCount(3);
  });

  test('with no Finale, lists all positions under one group with a Champion', async ({ page }, testInfo) => {
    await visit(page, MOCK_NO_FINALE_ID, testInfo);

    await expect(page.getByTestId('series-champion')).toBeVisible();
    await expect(group(page, 'all')).toContainText('All positions');
    await expect(group(page, 'all').getByRole('table')).toBeVisible();
  });

  test('on a phone width, the page does not scroll sideways', async ({ page }, testInfo) => {
    await page.setViewportSize({ width: 360, height: 740 });
    await visit(page, MOCK_FINALE_DONE_ID, testInfo);
    // neba-data-table.js applies the phone layout a frame after the table renders.
    await expect(page.getByTestId('series-standings').locator('table').first()).toHaveAttribute('data-compact', 'expandable');

    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });
});

test.describe('Series prize fund for visitors', () => {
  const card = (page: Page) => page.getByTestId('series-prize-fund');

  async function openAs(page: Page, testInfo: TestInfo, baseId: string) {
    const seriesId = perProjectAdvancementSeriesId(baseId, testInfo.project.name);
    await resetSeries(page, seriesId);
    await gotoInteractive(page, `/series/${seriesId}`);
  }

  test('before anything is official, lists every amount with the subject-to-change note', async ({ page }, testInfo) => {
    await openAs(page, testInfo, MOCK_PAYOUTS_ID);

    await expect(card(page)).toContainText('Prize fund is subject to change until results are official.');
    await expect(card(page)).toContainText('$1,000');
    await expect(card(page)).toContainText('$600');
  });

  test('with only the Placement Round Official, lists the Finale amounts only', async ({ page }, testInfo) => {
    await openAs(page, testInfo, MOCK_FINALE_RUN_ID);

    await expect(card(page)).toContainText('$600');
    await expect(card(page)).not.toContainText('$200');
  });

  test('is gone once the Finale is Official', async ({ page }, testInfo) => {
    await openAs(page, testInfo, MOCK_FINALE_DONE_ID);

    await expect(page.getByTestId('series-champion')).toBeVisible();
    await expect(card(page)).toHaveCount(0);
  });
});

test.describe('Series Recompute with payouts', () => {
  test('lists what it clears before clearing it', async ({ page }, testInfo) => {
    const seriesId = perProjectAdvancementSeriesId(MOCK_FINALE_DONE_ID, testInfo.project.name);
    await resetSeries(page, seriesId);
    await page.request.post(`/__test/login?permissions=${PAYOUT_ADMIN}`);
    await gotoInteractive(page, `/series/${seriesId}`);

    await page.getByTestId('series-stage-card').nth(3).getByTestId('stage-recompute').click();

    await expect(page.getByText('4 saved payouts, $1,950 in all')).toBeVisible();
    await expect(page.getByText("The Finale's official mark and the Champion")).toBeVisible();
    await page.locator('.confirm-action-modal-confirm:visible').click();
    await expect(page.getByTestId('series-champion')).toHaveCount(0);
  });
});

test.describe('Series payout writes the server refuses', () => {
  const REFUSAL = 'Not allowed right now.';
  const confirm = (page: Page) => page.locator('.confirm-action-modal-confirm:visible');

  async function open(page: Page, seriesId: string) {
    await resetSeries(page, seriesId);
    await page.request.post(`/__test/login?permissions=${PAYOUT_ADMIN},Series.ManageFinale`);
    await gotoInteractive(page, `/series/${seriesId}`);
  }

  const failNext = (page: Page, path: string) =>
    page.request.post(`${MOCK_API}/__mock/fail?path=${path}&status=422&detail=${REFUSAL}`);
  const stopFailing = (page: Page, path: string) => page.request.post(`${MOCK_API}/__mock/reset?path=${path}`);

  test('keeps the replace, finishing order and Finale dialogs open with the message', async ({ page }, testInfo) => {
    const seriesId = perProjectAdvancementSeriesId(MOCK_FINALE_RUN_ID, testInfo.project.name);
    const replacements = `/series/${seriesId}/finale/replacements`;
    const order = `/series/${seriesId}/finale/finishing-order`;
    const official = `/series/${seriesId}/finale/official`;
    await open(page, seriesId);
    const panel = page.getByTestId('series-finale-panel');

    await failNext(page, replacements);
    await panel.getByRole('button', { name: /^Replace / }).first().click();
    await page.getByTestId('replace-save').click();
    await expect(page.getByText(REFUSAL)).toBeVisible();
    await expect(page.getByTestId('replace-save')).toBeVisible();
    await stopFailing(page, replacements);

    await open(page, seriesId);
    await failNext(page, order);
    await page.getByTestId('finale-order').click();
    for (const [place, index] of [['1st', 1], ['2nd', 2]] as const) {
      const select = page.getByLabel(`${place} place`);
      await select.selectOption((await select.locator('option').nth(index).getAttribute('value')) as string);
    }
    await page.getByTestId('order-save').click();
    await expect(page.getByText(REFUSAL)).toBeVisible();
    await stopFailing(page, order);

    await page.getByTestId('order-save').click();
    await expect(page.getByTestId('finale-status')).toHaveText('Order entered, not public');
    await failNext(page, official);
    await page.getByTestId('finale-mark-official').click();
    await confirm(page).click();
    await expect(page.getByText(REFUSAL)).toBeVisible();
    await expect(confirm(page)).toBeVisible();
    await stopFailing(page, official);
  });

  test('keeps the edit payouts dialog open with the message', async ({ page }, testInfo) => {
    const seriesId = perProjectAdvancementSeriesId(MOCK_FINALE_DONE_ID, testInfo.project.name);
    const payouts = `/series/${seriesId}/payouts`;
    await open(page, seriesId);
    await failNext(page, payouts);

    await page.getByRole('button', { name: 'Edit payouts' }).click();
    await page.getByLabel(/^Amount for 3rd,/).fill('180');
    await page.getByTestId('edit-payouts-save').click();

    await expect(page.getByText(REFUSAL)).toBeVisible();
    await expect(page.getByTestId('edit-payouts-save')).toBeVisible();
    await stopFailing(page, payouts);
  });
});
