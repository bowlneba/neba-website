import { test, expect, type Page, type TestInfo } from '@playwright/test';

import { gotoInteractive } from './blazor';
import { MOCK_PAYOUTS_ID, perProjectAdvancementSeriesId } from './mock-api/mock-api-server';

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

  test('is closed to a user without Series.ManagePayouts', async ({ page }, testInfo) => {
    const seriesId = seriesIdFor(testInfo);
    await openPrizeFund(page, seriesId, TOURNAMENT_DIRECTOR);

    await expect(page.getByText("You don't have permission to manage this prize fund.")).toBeVisible();
  });
});
