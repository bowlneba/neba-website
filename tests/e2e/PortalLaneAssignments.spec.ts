import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_PORTAL_SQUAD_IDS,
  MOCK_TOURNAMENT_PORTAL_LANES_ID,
  MOCK_TOURNAMENT_PORTAL_LANES_LIVE_ID,
  perProjectTournamentId,
} from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

async function signIn(page: Page, permission: string): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permission}`);
}

useMockLock('portal-lanes');

test('shows a lane move with no reload and tags the bowler', async ({ page }) => {
  const id = perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_LIVE_ID, test.info().project.name);
  const changeLanes = (action: 'move' | 'reset') =>
    page.request.post(`http://localhost:5151/__mock/lanes?id=${id}&action=${action}`);
  const status = page.locator('.live-status [role="status"]');
  const pair = (label: string) =>
    page.getByRole('list', { name: 'Lane pairs' }).locator('> li')
      .filter({ has: page.getByRole('heading', { name: `Lanes ${label}`, exact: true }) });

  await changeLanes('reset');
  await signIn(page, 'Registrations.View');
  await gotoInteractive(page, `/tournaments/${id}/portal/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/lanes`);
  await expect(pair('5-6')).toContainText('Jane Doe');
  // The reset can reach the page as a change, whose note lasts six seconds.
  await expect(status).toHaveText('Live: changes show here as they happen.', { timeout: 10_000 });

  await changeLanes('move');

  await expect(status).toHaveText('Updated: lanes 5-6 and 9-10');
  await expect(pair('9-10')).toContainText('Jane Doe');
  await expect(pair('9-10')).toContainText('Moved');
  await expect(pair('5-6')).not.toContainText('Jane Doe');
});

test('says so when the squad cannot be read, and reads it on Try again', async ({ page }) => {
  const id = perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_LIVE_ID, test.info().project.name);
  const path = encodeURIComponent(`/tournaments/${id}/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/registrations`);
  await signIn(page, 'Registrations.View');
  // A 4xx: a 5xx is retried for longer than the wait for the message.
  await page.request.post(`http://localhost:5151/__mock/fail?path=${path}&status=400`);

  try {
    await gotoInteractive(page, `/tournaments/${id}/portal/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/lanes`);
    await expect(page.getByText('Unable to Load')).toBeVisible();
  } finally {
    await page.request.post(`http://localhost:5151/__mock/reset?path=${path}`);
  }

  await page.getByRole('button', { name: 'Try again' }).click();

  await expect(page.getByRole('list', { name: 'Lane pairs' })).toContainText('John Smith');
});

for (const scheme of ['light', 'dark'] as const) {
  test(`counts each side cut and colors its bowlers in ${scheme} mode`, async ({ page }) => {
    const id = perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, test.info().project.name);
    await signIn(page, 'Registrations.View');
    await gotoInteractive(page, `/tournaments/${id}/portal/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/lanes`);
    // The site has no theme switch yet: its dark styles hang off this class, as in the mockups.
    await page.evaluate((dark) => document.documentElement.classList.toggle('dark', dark), scheme === 'dark');

    const counts = page.locator('.counts > div');
    await expect(counts.filter({ hasText: 'Women' })).toHaveText(/Women\s*1/);
    await expect(counts.filter({ hasText: 'Super Senior' })).toHaveText(/Super Senior\s*0/);
    await expect(counts.filter({ hasText: 'Side cut unknown' })).toHaveText(/Side cut unknown\s*1/);

    const row = page.locator('li.row', { hasText: 'Jane Doe' });
    await expect(row).toContainText('Women');
    // Light fills the row with the side cut's color; dark tints it and adds a bar.
    if (scheme === 'light') {
      await expect(row).toHaveCSS('background-color', 'rgb(249, 166, 216)');
    } else {
      await expect(row).toHaveCSS('box-shadow', /rgb\(249, 166, 216\)/);
    }
  });
}
