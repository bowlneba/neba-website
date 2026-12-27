import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_CENTER_CONFLICT, MOCK_CENTER_LANES, MOCK_CENTER_OPEN, perProjectCertificationNumber } from './mock-api/mock-api-server';

const MOCK_API = 'http://localhost:5151';

async function openLanes(page: Page, number: string): Promise<void> {
  await page.request.post('/__test/login?permissions=BowlingCenters.ViewCenters,BowlingCenters.EditLanes');
  await gotoInteractive(page, `/management/bowling-centers/${number}`);
  await page.getByRole('button', { name: 'Edit lanes' }).click();
  await expect(page.locator('#lane-end-0')).toBeVisible();
}

test('a gap is saved and shown', async ({ page }, testInfo) => {
  const number = perProjectCertificationNumber(MOCK_CENTER_LANES, testInfo.project.name);
  await page.request.post(`${MOCK_API}/__mock/addresses/reset?id=${number}`);
  await openLanes(page, number);

  await page.locator('#lane-end-0').fill('10');
  await page.getByRole('button', { name: 'Add range' }).click();
  await page.locator('#lane-start-1').fill('15');
  await page.locator('#lane-end-1').fill('24');
  await expect(page.locator('.lane-now')).toContainText('20 lanes (10 pairs)');
  await page.getByRole('button', { name: 'Save', exact: true }).click();

  await expect(page.locator('.record-lane-total')).toHaveText('20 lanes, 10 pairs');
  await expect(page.locator('.record-lanes tbody tr')).toHaveCount(2);
});

test('a refused save reloads the lanes and says so', async ({ page }) => {
  await openLanes(page, MOCK_CENTER_CONFLICT);
  await page.locator('#lane-end-0').fill('22');

  await page.getByRole('button', { name: 'Save', exact: true }).click();

  await expect(page.getByText('Someone else saved this center first.')).toBeVisible();
  await expect(page.locator('#lane-end-0')).toHaveValue('24');
});

test('a blank lane number is named and nothing is saved', async ({ page }) => {
  await openLanes(page, MOCK_CENTER_OPEN);
  await page.locator('#lane-end-0').fill('');

  await page.getByRole('button', { name: 'Save', exact: true }).click();

  await expect(page.getByText('Range 1: enter both lane numbers.')).toBeVisible();
  await expect(page.locator('#lane-end-0')).toBeVisible();
});

test('a viewer has no edit button', async ({ page }) => {
  await page.request.post('/__test/login?permissions=BowlingCenters.ViewCenters');
  await gotoInteractive(page, `/management/bowling-centers/${MOCK_CENTER_OPEN}`);

  await expect(page.locator('.record-lane-total')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Edit lanes' })).toHaveCount(0);
});

test('leaving with unsaved lanes asks first', async ({ page }) => {
  await openLanes(page, MOCK_CENTER_OPEN);
  await page.locator('#lane-end-0').fill('22');

  await page.getByRole('link', { name: 'Back to Bowling Centers' }).click();

  await expect(page.getByText('You have unsaved changes.')).toBeVisible();
  await page.locator('.confirm-action-modal-cancel').click();
  await expect(page.locator('#lane-end-0')).toHaveValue('22');
});
