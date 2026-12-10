import { test, expect, type Page } from '@playwright/test';
import { useMockLock } from './mock-lock';
import { MOCK_TAX_CURRENT_NO_SSN_COUNT, MOCK_TAX_CURRENT_YEAR } from './mock-api/mock-api-server';

const MOCK_API = 'http://localhost:5151';
const COUNTS = '/bowlers/addresses/counts';

// These tests change the one set of counts the mock serves, so Home's lines are asserted here and nowhere else.
useMockLock('bowler-address-counts');

async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Bowlers.ViewAddresses');
}

async function setCounts(page: Page, unverified: number, notSent: number): Promise<void> {
  await page.request.post(`${MOCK_API}/__mock/bowler-addresses/counts?unverified=${unverified}&notSent=${notSent}`);
}

const unverifiedLine = (page: Page) => page.getByRole('link', { name: /bowler addresses are not verified/ });
const notSentLine = (page: Page) => page.getByRole('link', { name: /could not be sent to the software/ });

test.describe('Management Portal home: bowler addresses', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
  });

  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/bowler-addresses/counts/reset`);
    await page.request.post(`${MOCK_API}/__mock/reset?path=${COUNTS}`);
  });

  test('each line opens the list with its filter', async ({ page }) => {
    await setCounts(page, 3, 2);
    await page.goto('/management');
    await expect(unverifiedLine(page)).toContainText('3');

    await notSentLine(page).click();

    await expect(page).toHaveURL(/\/management\/bowlers\/addresses\?filter=notSent/);
    await expect(page.getByRole('combobox', { name: 'Show' })).toHaveValue('notSent');
  });

  test('a line with nothing waiting is left out', async ({ page }) => {
    await setCounts(page, 3, 0);
    await page.goto('/management');

    await expect(unverifiedLine(page)).toBeVisible();
    await expect(notSentLine(page)).toHaveCount(0);
  });

  test('says nothing is waiting when both counts are zero', async ({ page }) => {
    await setCounts(page, 0, 0);
    await page.goto('/management');

    await expect(page.getByRole('heading', { name: 'Nothing is waiting' })).toBeVisible();
  });

  test('a count that cannot be read can be asked for again', async ({ page }) => {
    // A 4xx: a 5xx is retried for longer than an expect waits.
    await page.request.post(`${MOCK_API}/__mock/fail?path=${COUNTS}&status=400`);
    await setCounts(page, 3, 0);
    await page.goto('/management');
    await expect(page.getByText('Could not check Addresses')).toBeVisible();

    await page.request.post(`${MOCK_API}/__mock/reset?path=${COUNTS}`);
    await page.getByRole('button', { name: 'Try again' }).click();

    await expect(unverifiedLine(page)).toBeVisible();
  });
});

test.describe('Management Portal home: invitations', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('links the unaccepted invitations to that list', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers');
    await page.goto('/management');

    await page.getByRole('link', { name: /invitation has not been accepted/ }).click();

    await expect(page).toHaveURL(/\/management\/users\?status=invited$/);
    await expect(page.locator('.neba-table tbody tr')).toHaveCount(1);
  });
});

test.describe('Management Portal home: 1099 earnings', () => {
  test('links the bowlers at or over the threshold with no SSN on file to that filter', async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tax.ViewReadiness');
    await page.goto('/management');
    const line = page.getByRole('link', { name: /at or over the 1099 threshold ha(s|ve) no SSN on file/ });
    await expect(line).toContainText(String(MOCK_TAX_CURRENT_NO_SSN_COUNT));

    await line.click();

    await expect.poll(() => Object.fromEntries(new URL(page.url()).searchParams))
      .toEqual({ year: String(MOCK_TAX_CURRENT_YEAR), filter: 'atOrOverNoSsn' });
    await expect(page.getByRole('combobox', { name: 'Show' })).toHaveValue('atOrOverNoSsn');
  });
});
