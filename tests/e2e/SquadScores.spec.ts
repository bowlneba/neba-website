import { test, expect, Page } from '@playwright/test';

import { MOCK_TOURNAMENT_SCORES_FINISHED_ID, MOCK_TOURNAMENT_SCORES_ID } from './mock-api/mock-api-server';

const section = (page: Page) => page.locator('.scores');
const squad = (page: Page, label: string) => section(page).getByRole('button', { name: label });
const view = (page: Page, name: string) => page.getByRole('group', { name: 'Show' }).getByRole('button', { name });

// Pictures and fonts above the list move it as they arrive, and a click can miss.
async function settle(page: Page) {
  await expect(section(page)).toBeVisible();
  await expect.poll(() => page.evaluate(() => [...document.images].every((image) => image.complete))).toBe(true);
  await page.evaluate(() => document.fonts.ready);
}

test.describe('Squad scores on a tournament page', () => {
  test('keeps the picked squad in the address, without the page jumping', async ({ page }) => {
    // Start on the shorter list, so a jump cannot come from the page getting shorter.
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_SCORES_FINISHED_ID}?squad=01JX0000000000000000000822`);
    await expect(squad(page, 'Sat 1 PM')).toHaveAttribute('aria-pressed', 'true');

    await settle(page);
    // Instant, and mid-screen: the site scrolls smoothly, and its sticky header would hide a button at the top.
    const button = squad(page, 'Sat 9 AM');
    await button.evaluate((element) => element.scrollIntoView({ block: 'center', behavior: 'instant' }));
    expect(await page.evaluate(() => window.scrollY)).toBeGreaterThan(0);
    const top = async () => Math.round((await button.boundingBox())!.y);
    const before = await top();
    await button.click();

    await expect(page).toHaveURL(/squad=01JX0000000000000000000821/);
    await expect(section(page).locator('.scores__summary')).toContainText('7 entries, 2 spots. 3 advance');
    // The picker stays where the finger left it.
    expect(await top()).toBe(before);

    await page.reload();

    await expect(squad(page, 'Sat 9 AM')).toHaveAttribute('aria-pressed', 'true');
  });

  test('opens a row on a phone to show the games', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_SCORES_FINISHED_ID}?squad=01JX0000000000000000000821`);
    const row = section(page).locator('.scores__rows li').filter({ hasText: 'Alex Carter' });
    await expect(row.locator('dl')).toBeHidden();
    await settle(page);

    await row.locator('summary').click();

    await expect(row.locator('dl')).toBeVisible();
    await expect(row.locator('dd')).toHaveText([/279/, /300/, /248/, /215/, /233/, /1275/]);
    await expect(section(page).locator('table')).toBeHidden();
  });

  test('closes an open row when another squad is picked', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_SCORES_FINISHED_ID}?squad=01JX0000000000000000000821`);
    await settle(page);
    await section(page).locator('.scores__rows summary').first().click();
    await expect(section(page).locator('.scores__rows details[open]')).toHaveCount(1);

    await squad(page, 'Sat 1 PM').click();

    await expect(page).toHaveURL(/squad=01JX0000000000000000000822/);
    await expect(section(page).locator('.scores__rows details[open]')).toHaveCount(0);
    // A keyboard user carries on from the squad picked, not from the top. Safari never focuses a clicked button.
    await expect(page.locator('h1')).not.toBeFocused();
  });

  test('opens a finished tournament on the top ten results, with the scores one tap away', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_SCORES_FINISHED_ID}`);
    await expect(view(page, 'Results')).toHaveAttribute('aria-pressed', 'true');
    await expect(section(page)).toBeHidden();
    const rows = page.locator('.tournament-detail__results tbody tr');
    await expect(rows).toHaveCount(10);

    await page.getByRole('button', { name: 'Show all results' }).click();
    await expect(rows).toHaveCount(12);

    await view(page, 'Squad scores').click();

    await expect(section(page)).toBeVisible();
    await expect(rows.first()).toBeHidden();
  });

  test('keeps a lane search while the scores are showing', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_SCORES_ID}`);
    const search = page.locator('#lane-assignments').getByLabel('Find a bowler');
    await expect(view(page, 'Lane assignments')).toHaveAttribute('aria-pressed', 'true');
    await expect(section(page)).toBeHidden();

    await expect(search).toBeVisible();
    await search.pressSequentially('smith');
    await expect(page.locator('.lane-squad__name')).toHaveText(['John Smith']);

    await view(page, 'Squad scores').click();
    await expect(section(page)).toBeVisible();
    await expect(search).toBeHidden();

    // Picking a squad changes the address. The page must keep what it holds.
    await squad(page, 'Sat 1 PM').click();
    await expect(page).toHaveURL(/squad=01JX0000000000000000000822/);

    await view(page, 'Lane assignments').click();

    await expect(search).toHaveValue('smith');
    await expect(page.locator('.lane-squad__name')).toHaveText(['John Smith']);
  });

  for (const scheme of ['light', 'dark'] as const) {
    test(`reads in ${scheme} with no sideways scroll`, async ({ page }) => {
      await page.goto(`/tournaments/${MOCK_TOURNAMENT_SCORES_FINISHED_ID}?squad=01JX0000000000000000000821`);
      await expect(squad(page, 'Sat 9 AM')).toBeVisible();
      await page.evaluate((dark) => document.documentElement.classList.toggle('dark', dark), scheme === 'dark');

      const highColor = await section(page).evaluate((element) => getComputedStyle(element).getPropertyValue('--scores-high').trim());

      expect(highColor.toLowerCase()).toBe(scheme === 'dark' ? '#1d4a36' : '#c9e8d8');
      const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
      expect(overflow).toBeLessThanOrEqual(0);
    });
  }
});
