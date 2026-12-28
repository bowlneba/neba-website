import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_PORTAL_SQUAD_IDS, MOCK_TOURNAMENT_PORTAL_LANES_ID, perProjectTournamentId } from './mock-api/mock-api-server';

const menu = (page: Page) => page.getByRole('navigation', { name: 'Tournament Portal' });
const isDrawer = (page: Page) => (page.viewportSize()?.width ?? 0) <= 900;
const isPhone = (page: Page) => (page.viewportSize()?.width ?? 0) <= 767;

async function signIn(page: Page, permission: string): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permission}`);
}

async function showMenu(page: Page): Promise<void> {
  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
}

function portal(): string {
  return `/tournaments/${perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, test.info().project.name)}/portal`;
}

const row = (page: Page, name: string) => page.locator('.neba-data-table tbody tr', { hasText: name });

test('opens from the sidebar', async ({ page }) => {
  await signIn(page, 'Scores.View');
  await gotoInteractive(page, portal());

  await showMenu(page);
  await menu(page).getByRole('link', { name: 'Scores' }).click();

  await expect(page.getByRole('heading', { name: 'Scores', level: 1 })).toBeVisible();
  await expect(page).toHaveTitle('Scores - BowlNEBA');
});

test('keeps the squad when moving from Lane Assignments', async ({ page }) => {
  await signIn(page, 'Scores.View,Registrations.View');
  await gotoInteractive(page, `${portal()}/squads/${MOCK_PORTAL_SQUAD_IDS[1]}/lanes`);

  await showMenu(page);
  await menu(page).getByRole('link', { name: 'Scores' }).click();

  await expect(page).toHaveURL(`${portal()}/squads/${MOCK_PORTAL_SQUAD_IDS[1]}/scores`);
  await expect(page.getByText('No scores yet for this squad.')).toBeVisible();
});

test('draws the cut line and lists who did not finish', async ({ page }) => {
  await signIn(page, 'Scores.View');
  await gotoInteractive(page, `${portal()}/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/scores`);

  const rows = page.locator('.neba-data-table tbody tr');
  await expect(rows.nth(3)).toHaveText('Cut 1071');
  await expect(rows.nth(6)).toHaveText('Did not finish');
  await expect(rows.nth(7)).toContainText('Drew Jensen');
});

test('says so when the scores cannot be read, and stays on the page', async ({ page }) => {
  // Squad 3, which no other test here reads, so a forced failure reaches nobody else.
  const id = perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, test.info().project.name);
  const path = encodeURIComponent(`/tournaments/${id}/squads/${MOCK_PORTAL_SQUAD_IDS[2]}/scores`);
  const address = `${portal()}/squads/${MOCK_PORTAL_SQUAD_IDS[2]}/scores`;
  await signIn(page, 'Scores.View');
  // A 4xx: a 5xx is retried for longer than the wait for the message.
  await page.request.post(`http://localhost:5151/__mock/fail?path=${path}&status=400`);

  try {
    await gotoInteractive(page, address);
    await expect(page.getByText('Unable to Load')).toBeVisible();
    await expect(page).toHaveURL(address);
  } finally {
    await page.request.post(`http://localhost:5151/__mock/reset?path=${path}`);
  }

  await page.getByRole('button', { name: 'Try again' }).click();

  await expect(page.getByText('No scores yet for this squad.')).toBeVisible();
});

test('refuses someone without the permission', async ({ page }) => {
  await signIn(page, 'Registrations.View');

  const response = await page.goto(`${portal()}/scores`);

  expect(response?.status()).toBe(403);
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  await expect(menu(page).getByRole('link', { name: 'Scores' })).toHaveCount(0);
});

test('opens a phone row to its games and total', async ({ page }) => {
  // Only the phone layout hides columns behind a tap, so there is nothing to open elsewhere.
  test.skip(!isPhone(page), 'Wider screens show every column.');
  await signIn(page, 'Scores.View');
  await gotoInteractive(page, `${portal()}/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/scores`);
  const total = row(page, 'Alex Carter').locator('td.total');
  await expect(total).toBeHidden();

  await row(page, 'Alex Carter').locator('td.name').click();

  await expect(total).toBeVisible();
  await expect(total).toContainText('1275');
  await expect(row(page, 'Alex Carter').locator('td.game').first()).toContainText('279');
});

test('opens the score sheet in a new tab', async ({ page }) => {
  await signIn(page, 'Scores.View');
  await gotoInteractive(page, `${portal()}/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/scores`);
  const link = page.getByRole('link', { name: /Print score sheet/ });
  await expect(link).toHaveAttribute('target', '_blank');

  // Headless Chromium downloads a PDF instead of showing it, so read the response itself.
  const response = await page.request.get((await link.getAttribute('href'))!);

  expect(response.status()).toBe(200);
  expect(response.headers()['content-type']).toBe('application/pdf');
  expect(response.headers()['content-disposition']).toMatch(/^inline/);
});
