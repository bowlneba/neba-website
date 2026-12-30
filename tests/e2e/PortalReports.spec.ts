import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_REPORTS_TOURNAMENT_ID, mockSavingReportsTournament } from './mock-api/mock-reports';

const PERMISSION = 'Tournaments.PrintFinalsReports';
const PORTAL = `/tournaments/${MOCK_REPORTS_TOURNAMENT_ID}/portal`;
const PAGE = `${PORTAL}/reports`;

const menu = (page: Page) => page.getByRole('navigation', { name: 'Tournament Portal' });
const isDrawer = (page: Page) => (page.viewportSize()?.width ?? 0) <= 900;
const row = (page: Page, name: string) => page.locator('.reports-table tbody tr', { hasText: name });

async function signIn(page: Page, permission: string): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permission}`);
}

test('opens from the sidebar', async ({ page }) => {
  await signIn(page, PERMISSION);
  await gotoInteractive(page, PORTAL);

  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
  await menu(page).getByRole('link', { name: 'Reports' }).click();

  await expect(page.getByRole('heading', { name: 'Reports', level: 1 })).toBeVisible();
  await expect(page).toHaveTitle('Reports - BowlNEBA');
  await expect(row(page, 'Cut Sheet')).toContainText('Saved Oct 12, 2025 5:12 PM');
  await expect(row(page, 'Match Play Bracket')).toContainText('Before roll call');
  await expect(row(page, 'Match Play Bracket')).toContainText('Saved once match play comes over.');
});

test('prints a report in a new tab', async ({ page }) => {
  await signIn(page, PERMISSION);
  await gotoInteractive(page, PAGE);

  const print = row(page, 'Cut Sheet').getByRole('link', { name: /Print Cut Sheet, opens in a new tab/ });
  await expect(print).toHaveAttribute('target', '_blank');

  const answer = await page.request.get((await print.getAttribute('href'))!);
  expect(answer.status()).toBe(200);
  expect(answer.headers()['content-type']).toContain('application/pdf');
});

test('chooses the round of recap sheets to print', async ({ page }) => {
  await signIn(page, PERMISSION);
  await gotoInteractive(page, PAGE);
  const recap = row(page, 'Finals Recap Sheet');

  await recap.getByRole('combobox', { name: 'Round' }).selectOption({ label: 'Round of 8' });
  await expect(recap.getByRole('status')).toHaveText('4 sheets, 4 not yet determined');
  await expect(recap.getByRole('link', { name: /Round of 8/ })).toHaveAttribute('href', /round=8$/);

  await recap.getByRole('checkbox', { name: 'Include sheets not yet determined' }).uncheck();
  await expect(recap.getByRole('link')).toHaveCount(0);
  await expect(recap).toContainText('No sheet in this round is determined yet.');
});

test('saves a public copy', async ({ page }) => {
  const id = mockSavingReportsTournament(test.info().project.name);
  await page.request.post(`http://localhost:5151/__mock/reports/reset?id=${id}`);
  await signIn(page, PERMISSION);
  await gotoInteractive(page, `/tournaments/${id}/portal/reports`);

  await page.getByRole('button', { name: 'Save public copy of Match Play Bracket' }).click();

  await expect(page.getByText('Match Play Bracket saved.')).toBeVisible();
  await expect(row(page, 'Match Play Bracket')).toContainText('Saved Oct 13, 2025 10:30 AM');
  await expect(page.getByRole('button', { name: 'Remake Match Play Bracket' })).toBeFocused();
});

test('gives no link and no page to someone without the permission', async ({ page }) => {
  await signIn(page, 'Scores.View');
  await gotoInteractive(page, PORTAL);

  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
  await expect(menu(page).getByRole('link', { name: 'Scores' })).toBeVisible();
  await expect(menu(page).getByRole('link', { name: 'Reports' })).toHaveCount(0);

  await page.goto(PAGE);
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
});

for (const [size, width] of Object.entries({ phone: 390, desktop: 1280 })) {
  test(`fits the screen on a ${size}`, async ({ page }) => {
    await page.setViewportSize({ width, height: 860 });
    await signIn(page, PERMISSION);
    await gotoInteractive(page, PAGE);
    await expect(row(page, 'Cut Sheet')).toBeVisible();

    const sideways = await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(sideways).toBe(0);
  });
}
