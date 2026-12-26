import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_TOURNAMENT_PORTAL_LANES_ID,
  MOCK_TOURNAMENT_PORTAL_LANES_LIVE_ID,
  perProjectTournamentId,
} from './mock-api/mock-api-server';

// The mock answers every tournament with Women, Super Senior and Senior, separate, at 1 in 7.
const tournament = () => perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, test.info().project.name);
const address = () => `/tournaments/${tournament()}/portal/side-cuts`;

async function signIn(page: Page, permission: string): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permission}`);
}

test('combines two side cuts and saves them', async ({ page }) => {
  await signIn(page, 'Tournaments.SetSideCuts');
  await gotoInteractive(page, address());

  await page.getByRole('combobox', { name: 'Senior priority', exact: true }).selectOption('2');
  await page.getByRole('spinbutton', { name: 'Ratio for Super Senior and Senior' }).fill('6');
  await page.getByRole('spinbutton', { name: 'Ratio for Super Senior and Senior' }).blur();
  await expect(page.getByRole('complementary')).toContainText('Super Senior (combined)');
  await page.getByRole('button', { name: 'Save side cuts' }).click();

  await expect(page.getByText('The side cuts were saved.')).toBeVisible();
  const query = `method=PUT&path=${encodeURIComponent(`/tournaments/${tournament()}/side-cuts`)}`;
  const body = await (await page.request.get(`http://localhost:5151/__mock/last-request?${query}`)).json();
  expect(body.sideCuts.map((cut: { priority: number; ratio: number }) => [cut.priority, cut.ratio]))
    .toEqual([[1, 7], [2, 6], [2, 6]]);
});

test('refuses a ratio out of range and marks it', async ({ page }) => {
  await signIn(page, 'Tournaments.SetSideCuts');
  await gotoInteractive(page, address());
  const ratio = page.getByRole('spinbutton', { name: 'Women ratio' });

  await ratio.fill('101');
  await ratio.blur();
  await page.getByRole('button', { name: 'Save side cuts' }).click();

  await expect(page.getByText('The ratio for Women must be a number from 1 to 100.')).toBeVisible();
  await expect(ratio).toHaveAttribute('aria-invalid', 'true');
  await expect(ratio).toBeFocused();
});

test('keeps the change when the server refuses the save', async ({ page }) => {
  // Its own tournament: the failure would otherwise reach the other tests' saves.
  const id = perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_LIVE_ID, test.info().project.name);
  const path = encodeURIComponent(`/tournaments/${id}/side-cuts`);
  await signIn(page, 'Tournaments.SetSideCuts');
  await gotoInteractive(page, `/tournaments/${id}/portal/side-cuts`);
  await page.getByRole('checkbox', { name: 'Women' }).uncheck();
  // Set after the page has read the side cuts, which share the address. A 4xx is not retried.
  await page.request.post(`http://localhost:5151/__mock/fail?path=${path}&status=409`);

  try {
    await page.getByRole('button', { name: 'Save side cuts' }).click();

    await expect(page.getByText('Not Saved')).toBeVisible();
    await expect(page.getByRole('checkbox', { name: 'Women' })).not.toBeChecked();
  } finally {
    await page.request.post(`http://localhost:5151/__mock/reset?path=${path}`);
  }
});

test('keeps focus on a priority list when its row moves', async ({ page }) => {
  await signIn(page, 'Tournaments.SetSideCuts');
  await gotoInteractive(page, address());
  const senior = page.getByRole('combobox', { name: 'Senior priority', exact: true });

  await senior.focus();
  await senior.selectOption('1');

  await expect(page.locator('tbody tr').nth(1)).toContainText('Senior');
  await expect(senior).toBeFocused();
});

test('is refused without the permission, and the sidebar leaves it out', async ({ page }) => {
  await signIn(page, 'Registrations.View');

  await page.goto(address());

  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Side Cuts' })).toHaveCount(0);
});

test('fits the screen', async ({ page }) => {
  await signIn(page, 'Tournaments.SetSideCuts');
  await gotoInteractive(page, address());
  await expect(page.getByRole('button', { name: 'Save side cuts' })).toBeVisible();

  const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

  expect(overflow).toBeLessThanOrEqual(0);
});
