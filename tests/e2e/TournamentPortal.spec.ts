import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_PORTAL_SQUAD_IDS,
  MOCK_TOURNAMENT_ID,
  MOCK_TOURNAMENT_LANE_ERRORS_ID,
  MOCK_TOURNAMENT_LANE_PATTERN_ID,
  MOCK_TOURNAMENT_PORTAL_LANES_ID,
  perProjectTournamentId,
} from './mock-api/mock-api-server';
import { fillDateTimeInput } from './fixtures/date-input-helpers';
import { useMockLock } from './mock-lock';

const STATUS = 'Tournaments.ManageTournamentStatus';
const LANE_PATTERN = 'Tournaments.SetLanePattern';
const OTHER = 'News.CreateArticle';
const CREATE_PATTERN = 'OilPatterns.Create';
const FINES = 'Fines.View';
const TOURNAMENT_PAGE = `/tournaments/${MOCK_TOURNAMENT_ID}`;
const PORTAL = `${TOURNAMENT_PAGE}/portal`;
const MISSING_PORTAL = '/tournaments/01JZZZZZZZZZZZZZZZZZZZZZZZ/portal';
const MOCK_API = 'http://localhost:5151';
// No fixture and no other spec: only the failure set below answers for it.
const FAILING_ID = '01JX00000000000000000000F1';

async function signIn(page: Page, permission: string): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permission}`);
}

const menu = (page: Page) => page.getByRole('navigation', { name: 'Tournament Portal' });
const isDrawer = (page: Page) => (page.viewportSize()?.width ?? 0) <= 900;

async function showMenu(page: Page): Promise<void> {
  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
}

async function expectNoAccess(page: Page, address: string): Promise<void> {
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  expect(new URL(page.url()).pathname).toBe(address);
}

for (const [size, viewport] of Object.entries({
  phone: { width: 390, height: 844 },
  tablet: { width: 820, height: 1180 },
  desktop: { width: 1280, height: 860 },
})) {
  test.describe(`Tournament Portal on a ${size}`, () => {
    test.use({ viewport });

    test('opens from the tournament page, moves between areas and goes back', async ({ page }) => {
      await signIn(page, `${STATUS},${LANE_PATTERN},${FINES}`);
      await gotoInteractive(page, TOURNAMENT_PAGE);

      await page.getByRole('link', { name: 'Open in Tournament Portal' }).click();
      await expect(page).toHaveURL(PORTAL);
      await expect(page.getByRole('heading', { name: 'Overview', level: 1 })).toBeVisible();

      await showMenu(page);
      await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Setup', 'Competition', 'Money', 'Wrap-up']);
      await menu(page).getByRole('link', { name: 'Fines' }).click();
      await expect(page).toHaveURL(`${PORTAL}/fines`);
      await expect(page.getByRole('heading', { name: 'Fines', level: 1 })).toBeVisible();

      await page.getByRole('link', { name: 'Back to tournament' }).click();
      await expect(page).toHaveURL(TOURNAMENT_PAGE);
    });

    test('never scrolls sideways', async ({ page }) => {
      await signIn(page, `${STATUS},Registrations.View`);
      const lanesTournament = perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, test.info().project.name);

      const sideways = () => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

      await page.goto(PORTAL);
      await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
      expect(await sideways()).toBe(0);

      // The heading draws before the lane boxes, and it is the boxes that could be too wide.
      await page.goto(`/tournaments/${lanesTournament}/portal/squads/${MOCK_PORTAL_SQUAD_IDS[0]}/lanes`);
      await expect(page.getByRole('list', { name: 'Lane pairs' })).toContainText('Jane Doe');
      expect(await sideways()).toBe(0);
    });
  });
}

test.describe('Tournament Portal access', () => {
  test('a signed-out person goes to login, which remembers the address', async ({ page }) => {
    await page.goto(PORTAL);

    await expect(page).toHaveURL(`/account/login?ReturnUrl=${encodeURIComponent(PORTAL)}`);
  });

  for (const address of [
    PORTAL,
    `${PORTAL}/fines`,
    `${PORTAL}/finals`,
    `${PORTAL}/lane-pattern`,
    `${PORTAL}/reports`,
    `${PORTAL}/nothing-here`,
    MISSING_PORTAL,
  ]) {
    test(`someone with no area is refused at ${address}`, async ({ page }) => {
      await signIn(page, OTHER);

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      expect(response?.headers()['cache-control']).toBe('no-store');
      expect(response?.headers()['x-robots-tag']).toBe('noindex, nofollow');
      await expectNoAccess(page, address);
      await expect(page.getByRole('link', { name: 'Go to Overview' })).toHaveCount(0);
      await expect(menu(page).getByRole('link')).toHaveCount(0);
    });
  }

  for (const address of [`${PORTAL}/nothing-here`, MISSING_PORTAL, `${MISSING_PORTAL}/fines`]) {
    test(`someone with an area is refused at ${address}`, async ({ page }) => {
      await signIn(page, STATUS);

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      await expectNoAccess(page, address);
    });
  }

  test('the refusal of a missing tournament keeps its title once its interactive parts have started', async ({ page }) => {
    await signIn(page, STATUS);

    await gotoInteractive(page, MISSING_PORTAL);

    await expect(page).toHaveTitle('No Access - BowlNEBA');
    await expect(page.getByRole('link', { name: 'Back to tournaments' }).first()).toBeVisible();
  });

  test('the refusal of an unknown area keeps the tournament and its way back', async ({ page }) => {
    await signIn(page, STATUS);
    await gotoInteractive(page, `${PORTAL}/nothing-here`);

    await expect(page).toHaveTitle('No Access - BowlNEBA');
    await page.getByRole('link', { name: 'Go to Overview' }).click();

    await expect(page).toHaveURL(PORTAL);
  });

  test('the tournament page offers no way in to someone with no area', async ({ page }) => {
    await signIn(page, 'Tournaments.EditTournament');
    await gotoInteractive(page, TOURNAMENT_PAGE);

    await expect(page.getByRole('link', { name: 'Edit details' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Open in Tournament Portal' })).toHaveCount(0);
  });
});

test('the skip link moves focus to the main content and stays on the page', async ({ page }) => {
  await signIn(page, STATUS);
  await gotoInteractive(page, PORTAL);

  await page.locator('a.skip-link').focus();
  await page.keyboard.press('Enter');

  await expect(page.locator('#main-content')).toBeFocused();
  await expect(page).toHaveURL(PORTAL);
});

test('the overview keeps its title once it is interactive', async ({ page }) => {
  await signIn(page, STATUS);
  await gotoInteractive(page, PORTAL);

  await expect(page).toHaveTitle('Tournament Overview - BowlNEBA');
});

test.describe('Tournament-level sample pages', () => {
  for (const [area, heading] of [
    ['finals', 'Finals'],
    ['reports', 'Reports'],
  ]) {
    test(`${heading} opens and says it is a sample`, async ({ page }) => {
      await signIn(page, STATUS);
      await gotoInteractive(page, `${PORTAL}/${area}`);

      await expect(page.getByRole('heading', { name: heading, level: 1 })).toBeVisible();
      await expect(page).toHaveTitle(`${heading} - BowlNEBA`);
      await expect(page.getByText('nothing here can be saved')).toBeVisible();
    });
  }

});

test.describe('Lane Pattern', () => {
  // The Oil Patterns spec fails the pattern list on purpose for a moment.
  useMockLock('oil-patterns');

  const addressFor = (projectName: string) =>
    `/tournaments/${perProjectTournamentId(MOCK_TOURNAMENT_LANE_PATTERN_ID, projectName)}/portal/lane-pattern`;

  async function open(page: Page, projectName: string): Promise<void> {
    // A retry starts where an earlier try left the tournament.
    const id = perProjectTournamentId(MOCK_TOURNAMENT_LANE_PATTERN_ID, projectName);
    await page.request.delete(`${MOCK_API}/tournaments/${id}/oil-pattern`);
    await signIn(page, LANE_PATTERN);
    await gotoInteractive(page, addressFor(projectName));
    await expect(page.getByRole('heading', { name: 'Lane Pattern', level: 1 })).toBeVisible();
  }

  // For tests that save nothing. They run beside the one that does, so they cannot share its tournament.
  const unchangedAddressFor = (projectName: string) =>
    `/tournaments/${perProjectTournamentId(MOCK_TOURNAMENT_LANE_ERRORS_ID, projectName)}/portal/lane-pattern`;

  async function openUnchanged(page: Page, projectName: string): Promise<void> {
    await signIn(page, LANE_PATTERN);
    await gotoInteractive(page, unchangedAddressFor(projectName));
    await expect(page.getByRole('heading', { name: 'Lane Pattern', level: 1 })).toBeVisible();
  }

  async function choosePattern(page: Page): Promise<void> {
    const search = page.locator('#pattern-search');
    await search.click();
    await page.getByRole('option', { name: 'Typhoon, 40 ft' }).click();
    await expect(page.locator('.pattern:not(.empty) h3')).toHaveText('Typhoon');
  }

  test('sets a pattern, changes when bowlers see it and removes it', async ({ page }, testInfo) => {
    await open(page, testInfo.project.name);
    await expect(page.getByText('Bowlers see Medium and Sport only.')).toBeVisible();

    await choosePattern(page);
    await page.getByRole('button', { name: 'Save pattern' }).click();
    await expect(page.getByText('Bowlers can see it.')).toBeVisible();

    await fillDateTimeInput(page, 'oil-pattern-reveal', '2099-01-15T18:00');
    await page.getByRole('button', { name: 'Save pattern' }).click();
    await expect(page.getByText('Hidden from bowlers')).toBeVisible();
    await expect(page.getByText('January 15, 2099, 6:00 PM')).toBeVisible();
    await expect(page.getByText('is set for this tournament.')).toBeVisible();

    // By address: a phone keeps the sidebar behind a menu.
    await gotoInteractive(page, addressFor(testInfo.project.name).replace('/lane-pattern', ''));
    await expect(page.locator('.overview-done')).toContainText('Hidden from bowlers until January 15, 2099, 6:00 PM.');
    await gotoInteractive(page, addressFor(testInfo.project.name));
    await expect(page.getByText('is set for this tournament.')).toBeVisible();

    await page.getByRole('button', { name: 'Remove pattern' }).first().click();
    await page.locator('button.confirm-action-modal-confirm').click();
    await expect(page.getByText('Bowlers see Medium and Sport only.')).toBeVisible();
  });

  test('asks for a pattern when none is chosen, and for a whole date', async ({ page }, testInfo) => {
    await openUnchanged(page, testInfo.project.name);
    const save = page.getByRole('button', { name: 'Save pattern' });

    await save.click();
    await expect(page.getByText('Choose a pattern first.')).toBeVisible();

    await choosePattern(page);
    const month = page.locator('#oil-pattern-reveal');
    await expect(month.locator('xpath=..')).toHaveAttribute('data-ready', 'true');
    await month.fill('01');
    await save.click();

    await expect(page.getByText('date and time, or clear it.')).toBeVisible();
    await expect(month).toHaveValue('01');
    await expect(page.getByText('No pattern chosen yet')).toBeVisible();
  });

  test('says when a save is refused, and stays on the page', async ({ page }, testInfo) => {
    const id = perProjectTournamentId(MOCK_TOURNAMENT_LANE_ERRORS_ID, testInfo.project.name);
    await page.request.post(`${MOCK_API}/__mock/fail?path=/tournaments/${id}/oil-pattern&status=409`);
    await openUnchanged(page, testInfo.project.name);

    await choosePattern(page);
    await page.getByRole('button', { name: 'Save pattern' }).click();

    await expect(page.getByText('Not Saved')).toBeVisible();
    await expect(page).toHaveURL(unchangedAddressFor(testInfo.project.name));
  });

  test('quick-adds a pattern and shows the Kegel warning', async ({ page }, testInfo) => {
    await signIn(page, `${LANE_PATTERN},${CREATE_PATTERN}`);
    await gotoInteractive(page, unchangedAddressFor(testInfo.project.name));

    await page.getByRole('button', { name: 'Add new' }).click();
    await page.locator('#new-pattern-name').fill('Unchecked Pattern');
    await page.locator('#new-pattern-length').fill('40');
    await page.locator('#new-pattern-volume').fill('25');
    await page.locator('#new-pattern-left').fill('3');
    await page.locator('#new-pattern-right').fill('3');
    await page.getByRole('button', { name: 'Add to library' }).click();

    await expect(page.getByText('Saved, but the Kegel ID was not checked.')).toBeVisible();
    await expect(page.locator('.pattern:not(.empty) h3')).toHaveText('Unchecked Pattern');
  });

  test('offers no Add new without the permission to add a pattern', async ({ page }, testInfo) => {
    await openUnchanged(page, testInfo.project.name);

    await expect(page.locator('#pattern-search')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Add new' })).toHaveCount(0);
  });

  test('asks before leaving with an unsaved choice', async ({ page }, testInfo) => {
    await openUnchanged(page, testInfo.project.name);
    await choosePattern(page);

    await page.getByRole('link', { name: 'Back to tournament' }).click();

    await expect(page.locator('.neba-modal-backdrop')).toContainText('Discard unsaved changes?');
    await expect(page).toHaveURL(unchangedAddressFor(testInfo.project.name));
  });

  test('is refused to someone who has another area only', async ({ page }) => {
    await signIn(page, STATUS);

    const response = await page.goto(`${PORTAL}/lane-pattern`);

    expect(response?.status()).toBe(403);
    await expectNoAccess(page, `${PORTAL}/lane-pattern`);
  });
});

test('a tournament that cannot be loaded offers another try, inside the portal', async ({ page }) => {
  await signIn(page, STATUS);
  await page.request.post(`${MOCK_API}/__mock/fail?path=/tournaments/${FAILING_ID}&status=409`);
  const address = `/tournaments/${FAILING_ID}/portal`;

  const response = await page.goto(address);

  expect(response?.status()).toBe(503);
  await expect(page.getByRole('heading', { name: 'We could not load this tournament' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Try again' })).toBeVisible();
  expect(new URL(page.url()).pathname).toBe(address);
});

test('asks search engines to leave the portal out, and not the tournament page', async ({ page }) => {
  await signIn(page, STATUS);
  const robots = page.locator('meta[name="robots"]');

  await page.goto(PORTAL);
  await expect(robots).toHaveAttribute('content', 'noindex, nofollow');

  await page.goto(TOURNAMENT_PAGE);
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await expect(robots).toHaveCount(0);
});

test.describe('Tournament Portal drawer', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('keyboard: opens, holds focus, and gives it back on Escape', async ({ page }) => {
    await signIn(page, STATUS);
    await gotoInteractive(page, PORTAL);
    const button = page.getByRole('button', { name: 'Open menu' });

    await button.focus();
    await page.keyboard.press('Enter');
    await expect(menu(page).getByRole('link', { name: 'Overview' })).toBeFocused();
    await expect(page.locator('main')).toHaveAttribute('inert', '');

    await page.keyboard.press('Escape');
    await expect(button).toBeFocused();
    await expect(page.locator('main')).not.toHaveAttribute('inert');
  });
});

test.describe('Lane Assignments', () => {
  const VIEW = 'Registrations.View';
  const [first, second, third] = MOCK_PORTAL_SQUAD_IDS;
  const portal = () =>
    `/tournaments/${perProjectTournamentId(MOCK_TOURNAMENT_PORTAL_LANES_ID, test.info().project.name)}/portal`;
  const lanes = (squadId: string) => `${portal()}/squads/${squadId}/lanes`;
  const pair = (page: Page, label: string) =>
    page.getByRole('list', { name: 'Lane pairs' }).locator('> li')
      .filter({ has: page.getByRole('heading', { name: `Lanes ${label}`, exact: true }) });

  test('the sidebar opens the current squad, and the squad stays in the address', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, portal());

    await showMenu(page);
    await menu(page).getByRole('link', { name: 'Lane Assignments' }).click();

    await expect(page).toHaveURL(lanes(first));
    await expect(page).toHaveTitle('Lane Assignments - BowlNEBA');
    await expect(pair(page, '5-6')).toContainText('Jane Doe');
  });

  test('wide screen: a squad link changes the squad, and Back returns to the one before', async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 860 });
    await signIn(page, VIEW);
    await gotoInteractive(page, lanes(first));
    await expect(pair(page, '5-6')).toContainText('Jane Doe');

    await page.getByRole('navigation', { name: 'Squads' }).getByRole('link', { name: 'Squad 2' }).click();
    await expect(page).toHaveURL(lanes(second));
    await expect(pair(page, '5-6')).toContainText('Empty');

    await page.goBack();
    await expect(page).toHaveURL(lanes(first));
    await expect(pair(page, '5-6')).toContainText('Jane Doe');
  });

  test('phone: the dropdown changes the squad, and nothing scrolls sideways', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await signIn(page, VIEW);
    await gotoInteractive(page, lanes(first));
    await expect(pair(page, '5-6')).toContainText('Jane Doe');
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBe(0);

    await page.getByLabel('Squad', { exact: true }).selectOption({ label: 'Squad 3, Sunday, 9:00 AM' });

    await expect(page).toHaveURL(lanes(third));
    await expect(page.getByText('Nobody is registered for this squad yet.')).toBeVisible();
  });

  test('finding a bowler lists each match and jumps to the lane', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, lanes(first));
    const find = page.getByRole('searchbox', { name: 'Find a bowler' });
    await expect(find).toBeVisible();

    await find.pressSequentially('smith');
    await expect(page.getByText('2 bowlers match.')).toBeVisible();
    await page.getByRole('button', { name: 'Pat Smith, 7-8 A' }).click();

    await expect(pair(page, '7-8')).toBeFocused();
    await expect(pair(page, '7-8')).toBeInViewport();
  });

  test('without the permission the page is refused and the sidebar leaves it out', async ({ page }) => {
    await signIn(page, LANE_PATTERN);

    const response = await page.goto(lanes(first));

    expect(response?.status()).toBe(403);
    await expectNoAccess(page, lanes(first));

    await gotoInteractive(page, lanes(first).replace(/\/portal\/.*$/, '/portal'));
    await showMenu(page);
    await expect(menu(page).getByRole('link', { name: 'Overview' })).toBeVisible();
    await expect(menu(page).getByRole('link', { name: 'Lane Assignments' })).toHaveCount(0);
  });
});
