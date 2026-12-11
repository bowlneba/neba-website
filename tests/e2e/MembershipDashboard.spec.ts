import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_MEMBERSHIP_CURRENT_YEAR, MOCK_MEMBERSHIP_NEW_MEMBERS, MOCK_MEMBERSHIP_NOT_RENEWED, MOCK_MEMBERSHIP_PRIOR_YEAR,
  MOCK_MEMBERSHIP_PRIOR_YEAR_TOTAL, MOCK_MEMBERSHIP_TOTAL, MOCK_MEMBERSHIP_TOTAL_WITHOUT_RENEWAL, mockNonRenewalName,
} from './mock-api/mock-api-server';

// Wording, plurals and empty states are checked in bUnit. Nothing here changes mock state: every year's data is fixed.
const DASHBOARD = '/management/membership';
const count = (value: number) => value.toLocaleString('en-US');

async function signIn(page: Page, permission = 'Memberships.View'): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permission}`);
}

const yearPicker = (page: Page) => page.getByRole('combobox', { name: 'Membership year' });
const members = (page: Page) => page.getByRole('region', { name: 'Members' });
const total = (page: Page) => members(page).locator('.figure b');
const chart = (page: Page) => members(page).locator('.apexcharts-canvas');

test.describe('Membership dashboard', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
  });

  test('opens on the current year with the total, graph and states, and leaves the address alone', async ({ page }) => {
    await gotoInteractive(page, DASHBOARD);

    await expect(total(page)).toHaveText(count(MOCK_MEMBERSHIP_TOTAL));
    await expect(yearPicker(page)).toHaveValue(String(MOCK_MEMBERSHIP_CURRENT_YEAR));
    await expect(chart(page)).toBeVisible();
    await expect(chart(page).locator('.apexcharts-series path.apexcharts-line')).toHaveCount(2);
    await expect(members(page).getByRole('heading', { name: 'Where members live' })).toBeVisible();
    expect(new URL(page.url()).search).toBe('');
  });

  test('unticking a type changes the address and the total', async ({ page }) => {
    await gotoInteractive(page, DASHBOARD);
    await expect(total(page)).toHaveText(count(MOCK_MEMBERSHIP_TOTAL));

    await members(page).getByRole('checkbox', { name: 'Renewal' }).uncheck();

    await expect(total(page)).toHaveText(count(MOCK_MEMBERSHIP_TOTAL_WITHOUT_RENEWAL));
    await expect(page).toHaveURL(`${DASHBOARD}?year=${MOCK_MEMBERSHIP_CURRENT_YEAR}&excludeType=RENEWAL`);
    await expect(members(page).getByRole('checkbox', { name: 'Renewal' })).not.toBeChecked();
  });

  test('picking the earlier year shows its total, and the table opens', async ({ page }) => {
    await gotoInteractive(page, DASHBOARD);
    await expect(total(page)).toHaveText(count(MOCK_MEMBERSHIP_TOTAL));

    await yearPicker(page).selectOption(String(MOCK_MEMBERSHIP_PRIOR_YEAR));

    await expect(total(page)).toHaveText(count(MOCK_MEMBERSHIP_PRIOR_YEAR_TOTAL));
    await expect(page).toHaveURL(`${DASHBOARD}?year=${MOCK_MEMBERSHIP_PRIOR_YEAR}`);
    await members(page).getByText('Show as table').click();
    await expect(members(page).getByRole('table').getByRole('row')).toHaveCount(15);
  });

  test('shows who has not renewed and the first season, and All N reaches the paged list', async ({ page }) => {
    await gotoInteractive(page, DASHBOARD);
    const notRenewed = page.getByRole('region', { name: 'Not renewed yet' });
    await expect(notRenewed.getByRole('listitem')).toHaveCount(5);
    await expect(page.getByRole('region', { name: 'First season' })).toContainText(String(MOCK_MEMBERSHIP_NEW_MEMBERS));

    await notRenewed.getByRole('link', { name: `All ${MOCK_MEMBERSHIP_NOT_RENEWED} not renewed` }).click();

    await expect(page).toHaveURL(`${DASHBOARD}/not-renewed?year=${MOCK_MEMBERSHIP_CURRENT_YEAR}`);
    const rows = page.getByRole('region', { name: 'Not renewed' }).locator('tbody tr');
    await expect(rows).toHaveCount(25);
    await page.getByRole('navigation', { name: 'Not renewed pages' }).getByRole('link', { name: 'Next' }).click();
    await expect(page).toHaveURL(`${DASHBOARD}/not-renewed?year=${MOCK_MEMBERSHIP_CURRENT_YEAR}&page=2`);
    await expect(rows).toHaveCount(MOCK_MEMBERSHIP_NOT_RENEWED - 25);
    await expect(rows.first()).toContainText(mockNonRenewalName(25));
  });

  test('has no sideways scroll at phone width, even after the window narrows', async ({ page }) => {
    await page.setViewportSize({ width: 1200, height: 800 });
    await gotoInteractive(page, DASHBOARD);
    await expect(chart(page)).toBeVisible();
    await members(page).getByText('Show as table').click();

    await page.setViewportSize({ width: 390, height: 844 });

    // Polled: the chart redraws a moment after the resize.
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth))
      .toBeLessThanOrEqual(0);
  });
});

test('Membership is refused without the permission', async ({ page }) => {
  await signIn(page, 'Bowlers.ViewAddresses');

  const response = await page.goto(DASHBOARD);

  expect(response?.status()).toBe(403);
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
});
