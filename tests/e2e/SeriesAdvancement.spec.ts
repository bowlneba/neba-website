import { test, expect, type Locator, type Page, type TestInfo } from '@playwright/test';

import {
  MOCK_ADVANCEMENT_CANCELLED_ID,
  MOCK_ADVANCEMENT_COMPLETE_ID,
  MOCK_ADVANCEMENT_MID_SEASON_ID,
  MOCK_ADVANCEMENT_OVERRIDES_ID,
  MOCK_ADVANCEMENT_PENDING_ID,
  MOCK_ADVANCEMENT_REVIEW_ID,
  MOCK_ADVANCEMENT_FINALE_ID,
  MOCK_ADVANCEMENT_SQUAD_ID,
  MOCK_POINTS_LIST_ID,
  perProjectAdvancementSeriesId,
} from './mock-api/mock-api-server';

// The advancement part of /series/{id}: the season rail, Recompute, Pick squad, the Qualifying overrides and
// the cancelled-Stage removal. The three Playwright projects share one mock server and the writes change the
// fixture, so every test uses its project's copy of a Series id (perProjectAdvancementSeriesId) and resets it
// first. Tests in a file run in parallel, so each describe below owns one fixture and runs in serial.

const MOCK_API = 'http://localhost:5151';

// Personas are permission sets (POST /__test/login). Webmaster holds the same two permissions as Admin, so the
// page cannot tell them apart and one Admin persona covers both.
const MANAGER = 'Series.EditSeries,Series.MakeStageOfficial';
const EDITOR_ONLY = 'Series.EditSeries';
const ADMIN = 'Series.EditSeries,Series.ManageAdvancement,Series.MakeStageOfficial';
const TOURNAMENT_DIRECTOR = 'Series.MakeStageOfficial';

const seriesIdFor = (baseId: string, testInfo: TestInfo) => perProjectAdvancementSeriesId(baseId, testInfo.project.name);

async function resetSeries(page: Page, seriesId: string) {
  const response = await page.request.post(`${MOCK_API}/__mock/series-advancement/reset?seriesId=${seriesId}`);
  expect(response.status()).toBe(204);
}

async function openSeries(page: Page, seriesId: string, permissions: string | null) {
  if (permissions) {
    await page.request.post(`/__test/login?permissions=${permissions}`);
  }

  await page.goto(`/series/${seriesId}`);
  await page.waitForSelector('[data-testid="series-stage-card"]');
}

const cards = (page: Page) => page.getByTestId('series-stage-card');
const card = (page: Page, order: number) => cards(page).nth(order - 1);
const status = (page: Page, order: number) => card(page, order).getByTestId('stage-status');

async function expand(page: Page, order: number) {
  const toggle = card(page, order).locator('.series-expander');
  // A Computed or decided Placement card is already open.
  if ((await toggle.getAttribute('aria-expanded')) !== 'true') await toggle.click();
  await expect(toggle).toHaveAttribute('aria-expanded', 'true');
  return card(page, order).getByTestId('stage-output');
}

async function lastRequest(page: Page, method: string, path: string) {
  const response = await page.request.get(`${MOCK_API}/__mock/last-request?method=${method}&path=${encodeURIComponent(path)}`);
  expect(response.status()).toBe(200);
  return (await response.json()) as Record<string, any>;
}

const toast = (page: Page) => page.locator('.neba-toast');
const visibleConfirm = (page: Page) => page.locator('.confirm-action-modal-confirm:visible');
const visibleCancel = (page: Page) => page.locator('.confirm-action-modal-cancel:visible');

// The panel is clipped or covered when the element at an option's centre is not the option (or inside it).
async function isUnclipped(locator: Locator): Promise<boolean> {
  return locator.evaluate((element) => {
    const box = element.getBoundingClientRect();
    const hit = document.elementFromPoint(box.x + box.width / 2, box.y + box.height / 2);
    return hit !== null && element.contains(hit) && box.bottom <= window.innerHeight && box.top >= 0;
  });
}

async function openAddBowler(page: Page, order: number) {
  await expand(page, order);
  await card(page, order).getByTestId('stage-add-bowler').click();
  const modal = page.getByTestId('stage-override-modal');
  await expect(modal).toBeVisible();
  await dialogHasFocus(page);
  return modal;
}

// The modal takes focus through a JS call after it opens, and Escape works only from inside it.
async function dialogHasFocus(page: Page) {
  await expect(page.locator('[role="dialog"]:focus-within').first()).toBeVisible();
}

// NebaAutocomplete now survives a close during its script import. A search that returns options still proves the
// script ran, so wait for one first to keep these tests from racing the import.
async function waitForAutocomplete(page: Page) {
  await page.locator('#override-bowler').fill('a');
  await expect(page.locator('.neba-autocomplete-option').first()).toBeVisible();
  await page.locator('#override-bowler').fill('');
}

async function pickBowler(page: Page, search: string, fullName: string) {
  await page.locator('#override-bowler').fill(search);
  await page.locator('.neba-autocomplete-option', { hasText: fullName }).click();
}

test.describe('Series advancement: all Stages Pending, and who sees it', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.describe.configure({ mode: 'serial' });

  test.beforeEach(async ({ page }, testInfo) => {
    await resetSeries(page, seriesIdFor(MOCK_ADVANCEMENT_PENDING_ID, testInfo));
  });

  test('an anonymous visitor sees the public page and no season progress', async ({ page }, testInfo) => {
    await page.goto(`/series/${seriesIdFor(MOCK_ADVANCEMENT_PENDING_ID, testInfo)}`);
    await page.waitForSelector('.series-stage-list');

    await expect(page.getByTestId('series-progress')).toHaveCount(0);
    await expect(page.getByTestId('series-progress-failed')).toHaveCount(0);
    await expect(page.getByTestId('stage-recompute')).toHaveCount(0);
    await expect(page.getByTestId('stage-pick-squad')).toHaveCount(0);
    await expect(page.getByRole('link', { name: 'Edit', exact: true })).toHaveCount(0);
    await expect(page.getByTestId('series-stage-results')).toHaveCount(0);
  });

  test('a signed-in user without Series.EditSeries sees the public page only', async ({ page }, testInfo) => {
    await page.request.post('/__test/login?permissions=Series.CreateSeries');
    await page.goto(`/series/${seriesIdFor(MOCK_ADVANCEMENT_PENDING_ID, testInfo)}`);
    await page.waitForSelector('.series-stage-list');

    await expect(page.getByTestId('series-progress')).toHaveCount(0);
    await expect(page.getByTestId('stage-recompute')).toHaveCount(0);
  });

  test('a Manager sees the rail with every Stage Pending', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_PENDING_ID, testInfo), MANAGER);

    await expect(page.getByTestId('series-progress')).toBeVisible();
    await expect(page.locator('.series-stage-list')).toHaveCount(0);
    await expect(cards(page)).toHaveCount(4);
    await expect(page.getByTestId('series-strip').locator('.series-strip__seg')).toHaveCount(5); // four tournaments and the point list
    await expect(page.getByTestId('series-points-list-card')).toBeVisible();
    await expect(page.getByTestId('series-progress-line')).toContainText('0 of 5 steps computed or official (0 official).');

    for (let order = 1; order <= 4; order++) {
      await expect(status(page, order)).toHaveText('Pending');
      await expect(card(page, order).getByTestId('stage-headline')).toHaveCount(0);
    }
  });

  test('a Manager expands a Pending Stage and sees why it has no output', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_PENDING_ID, testInfo), MANAGER);

    const panel = await expand(page, 1);
    await expect(panel.getByTestId('stage-output-pending')).toContainText('Not computed yet');

    await card(page, 1).locator('.series-expander').click();
    await expect(card(page, 1).locator('.series-expander')).toHaveAttribute('aria-expanded', 'false');
    await expect(card(page, 1).getByTestId('stage-output')).toHaveCount(0);
  });

  test('a Manager sees Recompute on every Stage and Pick squad on the Survivor Stage only', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_PENDING_ID, testInfo), MANAGER);

    await expect(page.getByTestId('stage-recompute')).toHaveCount(4);
    await expect(page.getByTestId('stage-pick-squad')).toHaveCount(1);
    await expect(card(page, 3).getByTestId('stage-pick-squad')).toBeVisible();
    await expect(page.getByTestId('stage-add-bowler')).toHaveCount(0);
  });
});

test.describe('Series advancement: season under way (mid-season)', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.describe.configure({ mode: 'serial' });

  test.beforeEach(async ({ page }, testInfo) => {
    await resetSeries(page, seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo));
  });

  // A test that forces a failure records the path here, so the next test starts clean.
  let forcedFailurePath: string | null = null;

  test.afterEach(async ({ page }) => {
    if (forcedFailurePath) {
      await page.request.post(`${MOCK_API}/__mock/reset`, { params: { path: forcedFailurePath } });
      forcedFailurePath = null;
    }
  });

  test('the rail shows a Computed Stale Stage, a Survivor that needs a squad and Pending Stages', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo), MANAGER);

    await expect(status(page, 1)).toHaveText('Computed');
    await expect(card(page, 1).getByTestId('stage-headline')).toHaveText('4 of 4 slots filled');
    await expect(card(page, 1).getByTestId('stage-flag-stale')).toHaveText('Stale');
    await expect(card(page, 1).getByTestId('stage-flag-due')).toHaveCount(0);
    await expect(page.getByTestId('stage-make-official')).toHaveCount(0); // a stale Stage is not ready

    await expect(status(page, 2)).toHaveText('Pending');
    // The point list waits for every Qualifying tournament.
    await expect(page.getByTestId('points-list-status')).toHaveText('Pending');

    await expect(status(page, 3)).toHaveText('Pending');
    await expect(card(page, 3).getByTestId('stage-flag-needs-squad')).toHaveText('Needs squad');
    await expect(status(page, 4)).toHaveText('Pending');
    await expect(page.getByTestId('series-progress-line')).toContainText('1 of 5 steps computed or official (0 official).');
  });

  test('expanding a Computed Qualifying Stage shows its slots, entries and the stale note', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo), MANAGER);

    const panel = await expand(page, 1);
    await expect(panel.getByTestId('stage-stale-note')).toContainText('An earlier tournament changed');
    await expect(panel.getByTestId('stage-slots')).toContainText('4 slots, none vacant.');
    await expect(panel.getByTestId('stage-entries').locator('tbody tr')).toHaveCount(4);
    await expect(panel.getByTestId('stage-entries').locator('tbody tr').first()).toContainText('1st');
    await expect(panel.getByTestId('stage-entries').locator('tbody tr').first()).toContainText('Qualifier');
  });

  test('a Manager sees no Add bowler, Clear slot or Actions column on a Computed Qualifying Stage', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo), MANAGER);

    const panel = await expand(page, 1);
    await expect(panel.getByTestId('stage-entries')).toBeVisible();
    await expect(page.getByTestId('stage-add-bowler')).toHaveCount(0);
    await expect(page.getByTestId('entry-clear')).toHaveCount(0);
    await expect(panel.getByRole('columnheader', { name: 'Actions' })).toHaveCount(0);
  });

  test('an Admin sees Add bowler and a Clear slot control on each slot entry', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo), ADMIN);

    const panel = await expand(page, 1);
    await expect(card(page, 1).getByTestId('stage-add-bowler')).toBeVisible();
    await expect(panel.getByTestId('entry-clear')).toHaveCount(4);
    await expect(panel.getByRole('columnheader', { name: 'Actions' })).toBeVisible();
    // A Pending Stage takes no override.
    await expand(page, 2);
    await expect(card(page, 2).getByTestId('stage-add-bowler')).toHaveCount(0);
  });

  test('Recompute from a Stage with no Official Stage after it runs without a confirmation', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo);
    await openSeries(page, id, MANAGER);
    const stageId = (await card(page, 1).getAttribute('data-stage-id')) as string;
    await expect(card(page, 1).getByTestId('stage-flag-stale')).toBeVisible();

    await card(page, 1).getByTestId('stage-recompute').click();

    await expect(toast(page)).toContainText('Recomputed');
    await expect(card(page, 1).getByTestId('stage-flag-stale')).toHaveCount(0);
    await expect(page.locator('.confirm-action-modal-confirm:visible')).toHaveCount(0);

    const sent = await lastRequest(page, 'POST', `/series/${id}/stages/${stageId}/recomputations`);
    expect(sent.recomputation.confirmResetOfficial).toBe(false);
    expect(sent.recomputation.version).toBe(7);
  });

  test('Add bowler picks from the autocomplete, needs a reason and marks the entry as added by admin', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo);
    await openSeries(page, id, ADMIN);
    const stageId = (await card(page, 1).getAttribute('data-stage-id')) as string;

    const modal = await openAddBowler(page, 1);
    const save = page.getByTestId('stage-override-save');
    await expect(save).toBeDisabled();
    // The first field takes focus once the bowlers have loaded.
    await expect(page.locator('#override-bowler')).toBeFocused();

    // A bowler already in the field is not offered.
    await page.locator('#override-bowler').fill('Marcus');
    await expect(page.locator('.neba-autocomplete-empty')).toBeVisible();

    await page.locator('#override-bowler').fill('Nate');
    const option = page.locator('.neba-autocomplete-option', { hasText: 'Nate Lombardi' });
    await expect(option).toBeVisible();
    // The panel opens inside the modal and nothing clips or covers it.
    await expect(modal.locator('.neba-autocomplete-panel')).toBeVisible();
    expect(await isUnclipped(option)).toBe(true);
    await option.click();

    await expect(save).toBeDisabled(); // no reason yet
    await page.locator('#override-reason').fill('  Confirmed by the tournament director.  ');
    await expect(page.getByTestId('stage-override-count')).toHaveText('41 / 500');
    await expect(save).toBeEnabled();
    await save.click();

    await expect(page.getByTestId('stage-override-modal')).toHaveCount(0);
    await expect(toast(page)).toContainText('Bowler Added');

    const entries = card(page, 1).getByTestId('stage-entries');
    await expect(entries.locator('tbody tr')).toHaveCount(5);
    await expect(entries.locator('tbody tr', { hasText: 'Nate Lombardi' })).toContainText('Added by admin');
    await expect(card(page, 1).getByTestId('stage-overrides').locator('tbody tr')).toHaveCount(1);
    await expect(card(page, 1).getByTestId('stage-overrides')).toContainText('Confirmed by the tournament director.');

    const sent = await lastRequest(page, 'POST', `/series/${id}/stages/${stageId}/overrides`);
    expect(sent.stageOverride.kind).toBe(1);
    expect(sent.stageOverride.reason).toBe('Confirmed by the tournament director.');
    expect(sent.stageOverride.version).toBe(7);
    expect(sent.stageOverride.bowlerId).toBeTruthy();
  });

  test('Clear slot names the bowler, takes a reason and leaves a vacant slot', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo);
    await openSeries(page, id, ADMIN);
    const stageId = (await card(page, 1).getAttribute('data-stage-id')) as string;

    const panel = await expand(page, 1);
    const clear = panel.getByTestId('entry-clear').first();
    const bowlerId = (await clear.getAttribute('data-bowler-id')) as string;
    await clear.click();

    const modal = page.getByTestId('stage-override-modal');
    await expect(modal).toHaveAttribute('data-kind', 'Clear');
    await expect(modal.getByTestId('stage-override-bowler-fixed')).toContainText('1st place');
    await page.locator('#override-reason').fill('Membership lapsed before the event.');
    await page.getByTestId('stage-override-save').click();

    await expect(page.getByTestId('stage-override-modal')).toHaveCount(0);
    await expect(toast(page)).toContainText('Slot Cleared');
    await expect(panel.getByTestId('stage-entries').locator('tbody tr')).toHaveCount(3);
    await expect(panel.getByTestId('stage-slots')).toContainText('1 vacant slot');
    await expect(panel.getByTestId('stage-overrides').locator('tbody tr')).toContainText('Clear slot');

    const sent = await lastRequest(page, 'POST', `/series/${id}/stages/${stageId}/overrides`);
    expect(sent.stageOverride.kind).toBe(2);
    expect(sent.stageOverride.bowlerId).toBe(bowlerId);
  });

  test('the reason box shows a live count and blocks text over the limit', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo), ADMIN);
    await openAddBowler(page, 1);
    await pickBowler(page, 'Nate', 'Nate Lombardi');

    const reason = page.locator('#override-reason');
    const count = page.getByTestId('stage-override-count');
    const save = page.getByTestId('stage-override-save');

    await reason.fill('Five!');
    await expect(count).toHaveText('5 / 500');
    await expect(save).toBeEnabled();

    await reason.fill('x'.repeat(510));
    await expect(count).toHaveText('510 / 500');
    await expect(count).toHaveClass(/stage-override__count--over/);
    await expect(save).toBeDisabled();

    await reason.fill('x'.repeat(500));
    await expect(count).toHaveText('500 / 500');
    await expect(count).not.toHaveClass(/stage-override__count--over/);
    await expect(save).toBeEnabled();

    await reason.fill('   ');
    await expect(save).toBeDisabled();
  });

  test('Escape closes an untouched dialog and asks before it drops typed text', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo), ADMIN);
    await openAddBowler(page, 1);
    await waitForAutocomplete(page);

    await page.locator('#override-bowler').press('Escape');
    await expect(page.getByTestId('stage-override-modal')).toHaveCount(0);

    await card(page, 1).getByTestId('stage-add-bowler').click();
    await expect(page.getByTestId('stage-override-modal')).toBeVisible();
    await dialogHasFocus(page);
    await waitForAutocomplete(page);
    await page.locator('#override-reason').fill('Half typed');
    await page.keyboard.press('Escape');

    await expect(page.getByText('Discard changes?')).toBeVisible();
    await visibleCancel(page).click(); // Keep editing
    await expect(page.getByText('Discard changes?')).toHaveCount(0);
    await expect(page.locator('#override-reason')).toHaveValue('Half typed');

    await page.locator('#override-reason').press('Escape');
    await expect(page.getByText('Discard changes?')).toBeVisible();
    await visibleConfirm(page).click(); // Discard
    await expect(page.getByTestId('stage-override-modal')).toHaveCount(0);
  });

  test('a 422 from the server stays in the dialog with its message', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo);
    await openSeries(page, id, ADMIN);
    const stageId = (await card(page, 1).getAttribute('data-stage-id')) as string;
    forcedFailurePath = `/series/${id}/stages/${stageId}/overrides`;
    await page.request.post(`${MOCK_API}/__mock/fail`, {
      params: { path: forcedFailurePath, status: '422', detail: 'A reason is required.' },
    });

    await openAddBowler(page, 1);
    await pickBowler(page, 'Nate', 'Nate Lombardi');
    await page.locator('#override-reason').fill('Confirmed by the director.');
    await page.getByTestId('stage-override-save').click();

    await expect(page.getByTestId('stage-override-error')).toContainText('A reason is required.');
    await expect(page.getByTestId('stage-override-modal')).toBeVisible();
    await expect(toast(page)).toHaveCount(0);
    // The fixture did not change.
    await page.getByTestId('stage-override-cancel').click();
    await visibleConfirm(page).click();
    await expect(card(page, 1).getByTestId('stage-entries').locator('tbody tr')).toHaveCount(4);
  });

  test('a stale Series version gives the Series Changed toast and reloads the Stage', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_MID_SEASON_ID, testInfo);
    await openSeries(page, id, MANAGER);
    const stageId = (await card(page, 1).getAttribute('data-stage-id')) as string;
    await expect(card(page, 1).getByTestId('stage-flag-stale')).toBeVisible();

    // Another admin recomputes first: the version moves on and the stale flag clears.
    const other = await page.request.post(`${MOCK_API}/series/${id}/stages/${stageId}/recomputations`, {
      data: { recomputation: { version: 7, confirmResetOfficial: false } },
    });
    expect(other.status()).toBe(204);

    await card(page, 1).getByTestId('stage-recompute').click();

    await expect(toast(page)).toContainText('Series Changed');
    await expect(toast(page)).toContainText('The Series changed since you loaded it');
    await expect(card(page, 1).getByTestId('stage-flag-stale')).toHaveCount(0);
  });
});

test.describe('Series advancement: complete season', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.describe.configure({ mode: 'serial' });

  test.beforeEach(async ({ page }, testInfo) => {
    await resetSeries(page, seriesIdFor(MOCK_ADVANCEMENT_COMPLETE_ID, testInfo));
  });

  test('an anonymous visitor sees who advanced from the Official Stages, with no status or controls', async ({ page }, testInfo) => {
    await page.goto(`/series/${seriesIdFor(MOCK_ADVANCEMENT_COMPLETE_ID, testInfo)}`);
    await page.waitForSelector('[data-testid="series-stage-results"]');

    const stages = page.getByTestId('series-stage');
    await expect(stages.first()).toContainText('Qualifying · 1st tournament');
    await expect(stages.first().locator('tbody tr').first()).toBeVisible();
    await expect(page.getByTestId('stage-status')).toHaveCount(0);
    await expect(page.locator('.series-act')).toHaveCount(0);
    await expect(stages.filter({ hasText: 'Official' })).toHaveCount(0);
    await expect(stages.filter({ hasText: 'Computed' })).toHaveCount(0);

    // The expander collapses and reopens a Stage's results.
    const toggle = stages.first().getByTestId('series-stage-toggle');
    await toggle.click();
    await expect(stages.first().getByTestId('series-stage-results')).toHaveCount(0);
    await toggle.click();
    await expect(stages.first().getByTestId('series-stage-results')).toBeVisible();
  });

  test('the rail shows Official Stages, the point list and a Computed Placement Stage', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_COMPLETE_ID, testInfo), MANAGER);

    await expect(status(page, 1)).toHaveText('Official');
    await expect(status(page, 2)).toHaveText('Official');
    await expect(status(page, 3)).toHaveText('Official');
    await expect(status(page, 4)).toHaveText('Computed');
    const pointsList = page.getByTestId('series-points-list-card');
    await expect(pointsList).toContainText('Points as of 4/18/2026');
    await expect(pointsList.getByTestId('points-list-status')).toHaveText('Official');
    await expect(card(page, 2).getByTestId('stage-headline')).toHaveText('3 of 4 slots filled');
    await expect(card(page, 3).getByTestId('stage-headline')).toHaveText('4 advance');
    await expect(card(page, 4).getByTestId('stage-headline')).toHaveText('4 ranked');
    await expect(page.getByTestId('series-progress-line')).toContainText(
      '5 of 5 steps computed or official (4 official).'
    );
  });

  test('expanding the last Qualifying, Survivor and Placement Stages shows each output', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_COMPLETE_ID, testInfo), MANAGER);

    const qualifying = await expand(page, 2);
    await expect(qualifying.getByTestId('stage-entries').locator('tbody tr')).toHaveCount(3);

    const pointsList = page.getByTestId('series-points-list-card');
    await pointsList.locator('.series-expander').click();
    await expect(pointsList.getByTestId('points-list-entries').locator('tbody tr')).toContainText('520');
    await expect(qualifying.getByTestId('stage-slots')).toContainText('1 vacant slot');

    const survivor = await expand(page, 3);
    await expect(survivor.getByTestId('stage-survivor-summary')).toContainText('4 advance of 8 in the field');
    await expect(survivor.getByTestId('stage-outcomes').locator('tbody tr')).toHaveCount(8);
    await expect(survivor.getByTestId('stage-outcomes')).toContainText('No full block');

    const placement = await expand(page, 4);
    await expect(placement.getByTestId('stage-placement-summary')).toContainText('4 bowlers ranked.');
    await expect(placement.getByTestId('stage-positions').locator('tbody tr')).toHaveCount(4);
    await expect(placement.getByRole('columnheader', { name: 'Finalist' })).toBeVisible();
  });

  test('Recompute from a Stage with Official Stages after it lists them and Cancel changes nothing', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_COMPLETE_ID, testInfo), MANAGER);

    await card(page, 1).getByTestId('stage-recompute').click();

    await expect(page.getByText('Recompute from the 1st tournament?')).toBeVisible();
    await expect(page.getByText('The point list and the 1st, 2nd and 3rd tournaments are official. Recomputing resets them to Computed.')).toBeVisible();
    await visibleCancel(page).click();

    await expect(page.getByText('Recompute from the 1st tournament?')).toHaveCount(0);
    await expect(status(page, 1)).toHaveText('Official');
    await expect(status(page, 2)).toHaveText('Official');
    await expect(status(page, 3)).toHaveText('Official');
    await expect(toast(page)).toHaveCount(0);
  });

  test('confirming Recompute resets the Official Stages and the page reloads showing Computed', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_COMPLETE_ID, testInfo);
    await openSeries(page, id, MANAGER);
    const stageId = (await card(page, 1).getAttribute('data-stage-id')) as string;

    await card(page, 1).getByTestId('stage-recompute').click();
    await expect(page.getByText('Recompute from the 1st tournament?')).toBeVisible();
    await visibleConfirm(page).click();

    await expect(toast(page)).toContainText('Recomputed');
    await expect(page.getByText('Recompute from the 1st tournament?')).toHaveCount(0);
    await expect(status(page, 1)).toHaveText('Computed');
    await expect(status(page, 2)).toHaveText('Computed');
    await expect(status(page, 3)).toHaveText('Computed');
    await expect(page.getByTestId('points-list-status')).toHaveText('Computed');
    await expect(page.getByTestId('series-progress-line')).toContainText('(0 official)');

    const sent = await lastRequest(page, 'POST', `/series/${id}/stages/${stageId}/recomputations`);
    expect(sent.recomputation.confirmResetOfficial).toBe(true);
    expect(sent.recomputation.version).toBe(31);
  });

  test('Recompute from the Placement Stage, with no Official Stage after it, needs no confirmation', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_COMPLETE_ID, testInfo), MANAGER);

    await card(page, 4).getByTestId('stage-recompute').click();

    await expect(toast(page)).toContainText('Recomputed');
    await expect(page.locator('.confirm-action-modal-confirm:visible')).toHaveCount(0);
    await expect(status(page, 3)).toHaveText('Official');
  });
});

test.describe('Series advancement: overrides', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.describe.configure({ mode: 'serial' });

  test.beforeEach(async ({ page }, testInfo) => {
    await resetSeries(page, seriesIdFor(MOCK_ADVANCEMENT_OVERRIDES_ID, testInfo));
  });

  test('a Manager sees the override rows but no Add bowler, Clear slot, Remove override or Actions column', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_OVERRIDES_ID, testInfo), MANAGER);

    await expect(status(page, 1)).toHaveText('Official');
    await expect(status(page, 2)).toHaveText('Computed');
    const panel = await expand(page, 2);

    await expect(panel.getByTestId('stage-overrides').locator('tbody tr')).toHaveCount(2);
    await expect(panel.getByTestId('stage-overrides')).toContainText('Walk-in registration confirmed by the tournament director.');
    await expect(panel.getByTestId('stage-overrides')).toContainText('Membership lapsed before the event.');
    await expect(panel.getByTestId('stage-overrides')).toContainText('Applied');
    await expect(panel.getByTestId('stage-entries').locator('tbody tr', { hasText: 'Nate Lombardi' })).toContainText('Added by admin');

    await expect(page.getByTestId('stage-add-bowler')).toHaveCount(0);
    await expect(page.getByTestId('entry-clear')).toHaveCount(0);
    await expect(page.getByTestId('override-remove')).toHaveCount(0);
    await expect(panel.getByRole('columnheader', { name: 'Actions' })).toHaveCount(0);
    await expect(page.getByTestId('stage-recompute')).toHaveCount(4);
  });

  test('an Admin sees every override control on the Computed Stage and none on the Official one', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_OVERRIDES_ID, testInfo), ADMIN);

    const official = await expand(page, 1);
    await expect(card(page, 1).getByTestId('stage-add-bowler')).toHaveCount(0);
    await expect(official.getByTestId('entry-clear')).toHaveCount(0);

    const panel = await expand(page, 2);
    await expect(card(page, 2).getByTestId('stage-add-bowler')).toBeVisible();
    // Three slot finishers remain (the Add is not clearable, the fourth was cleared).
    await expect(panel.getByTestId('entry-clear')).toHaveCount(3);
    await expect(panel.getByTestId('override-remove')).toHaveCount(2);
    await expect(panel.getByRole('columnheader', { name: 'Actions' })).toHaveCount(2);
  });

  test('Remove override asks first, and Cancel changes nothing', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_OVERRIDES_ID, testInfo), ADMIN);
    const panel = await expand(page, 2);

    await panel.getByTestId('override-remove').first().click();
    await expect(page.getByText('Remove this override?')).toBeVisible();
    await visibleCancel(page).click();

    await expect(page.getByText('Remove this override?')).toHaveCount(0);
    await expect(panel.getByTestId('override-remove')).toHaveCount(2);
    await expect(toast(page)).toHaveCount(0);
  });

  test('confirming Remove override takes the Added bowler out of the field and sends the Series version', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_OVERRIDES_ID, testInfo);
    await openSeries(page, id, ADMIN);
    const stageId = (await card(page, 2).getAttribute('data-stage-id')) as string;
    const panel = await expand(page, 2);

    const addRow = panel.getByTestId('stage-overrides').locator('tbody tr', { hasText: 'Nate Lombardi' });
    const overrideId = (await addRow.getByTestId('override-remove').getAttribute('data-override-id')) as string;
    await addRow.getByTestId('override-remove').click();

    await expect(page.getByText('Remove this override?')).toBeVisible();
    await expect(page.getByText('Nate Lombardi leaves the field for the 2nd tournament.')).toBeVisible();
    await visibleConfirm(page).click();

    await expect(toast(page)).toContainText('Override Removed');
    await expect(panel.getByTestId('stage-overrides').locator('tbody tr')).toHaveCount(1);
    await expect(panel.getByTestId('stage-entries').locator('tbody tr', { hasText: 'Nate Lombardi' })).toHaveCount(0);

    const sent = await lastRequest(page, 'DELETE', `/series/${id}/stages/${stageId}/overrides/${overrideId}`);
    expect(sent.version).toBe(12);
  });

  test('removing a Clear override puts the bowler back in the field', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_OVERRIDES_ID, testInfo), ADMIN);
    const panel = await expand(page, 2);
    await expect(panel.getByTestId('stage-entries').locator('tbody tr')).toHaveCount(4);

    await panel.getByTestId('stage-overrides').locator('tbody tr', { hasText: 'Clear slot' }).getByTestId('override-remove').click();
    await expect(page.getByText('takes the slot back')).toBeVisible();
    await visibleConfirm(page).click();

    await expect(toast(page)).toContainText('Override Removed');
    await expect(panel.getByTestId('stage-entries').locator('tbody tr')).toHaveCount(5);
    await expect(panel.getByTestId('stage-entries').locator('tbody tr', { hasText: 'Kenji Iverson' })).toBeVisible();
  });

  test.describe('on a phone', () => {
    test.use({ viewport: { width: 390, height: 844 } });

    test('the tables keep Actions behind a row tap and the page does not scroll sideways', async ({ page }, testInfo) => {
      await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_OVERRIDES_ID, testInfo), ADMIN);
      const panel = await expand(page, 2);

      const hasHorizontalScroll = () => page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
      // The data tables compact after the panel renders, so poll rather than read once.
      await expect.poll(hasHorizontalScroll).toBe(false);

      // The card's own actions stay on the screen.
      const recompute = card(page, 2).getByTestId('stage-recompute');
      await expect(recompute).toBeVisible();
      const box = (await recompute.boundingBox()) as { x: number; width: number };
      expect(box.x).toBeGreaterThanOrEqual(0);
      expect(box.x + box.width).toBeLessThanOrEqual(390);

      // Actions is the fifth column, so it sits with the secondary cells until the row is tapped.
      const row = panel.getByTestId('stage-entries').locator('tbody tr[data-expandable]').first();
      const clear = row.getByTestId('entry-clear');
      await expect(clear).toBeHidden();
      await row.click({ position: { x: 5, y: 5 } });
      await expect(row).toHaveAttribute('aria-expanded', 'true');
      await expect(clear).toBeVisible();

      const overrideRow = panel.getByTestId('stage-overrides').locator('tbody tr[data-expandable]').first();
      await expect(overrideRow).toHaveAttribute('aria-expanded', 'false'); // the table is compacted
      await overrideRow.click({ position: { x: 5, y: 5 } });
      await expect(overrideRow).toHaveAttribute('aria-expanded', 'true');
      // Status is the third column, so the long Reason sits with the secondary cells. The screenshot is for review
      // by eye; Playwright can count the Remove button hidden inside the open row, so this asserts only that it is there.
      await expect(overrideRow.getByTestId('override-remove')).toBeAttached();
      await testInfo.attach('override-table-phone', { body: await panel.getByTestId('stage-overrides').screenshot(), contentType: 'image/png' });
      await expect.poll(hasHorizontalScroll).toBe(false);
    });

    test('the Add bowler dialog and its bowler list fit the phone screen', async ({ page }, testInfo) => {
      await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_OVERRIDES_ID, testInfo), ADMIN);
      await openAddBowler(page, 2);

      await page.locator('#override-bowler').fill('Leah');
      const option = page.locator('.neba-autocomplete-option', { hasText: 'Leah Okafor' });
      await expect(option).toBeVisible();
      // Polled: the dialog and list may still be moving into place when the option first shows.
      await expect.poll(() => isUnclipped(option)).toBe(true);
      await option.click();
      await page.locator('#override-reason').fill('Phone check');
      await expect(page.getByTestId('stage-override-save')).toBeEnabled();
    });
  });
});

test.describe('Series advancement: Survivor squad', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.describe.configure({ mode: 'serial' });

  test.beforeEach(async ({ page }, testInfo) => {
    await resetSeries(page, seriesIdFor(MOCK_ADVANCEMENT_SQUAD_ID, testInfo));
  });

  test('the Survivor Stage shows Needs squad and offers Pick squad to a Manager', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_SQUAD_ID, testInfo), MANAGER);

    await expect(status(page, 3)).toHaveText('Pending');
    await expect(card(page, 3).getByTestId('stage-flag-needs-squad')).toBeVisible();
    await expect(card(page, 3).getByTestId('stage-pick-squad')).toBeVisible();

    const panel = await expand(page, 3);
    await expect(panel.getByTestId('stage-output-pending')).toContainText('Waiting for a squad');
  });

  test('the Pick squad dialog lists the squads, and Cancel changes nothing', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_SQUAD_ID, testInfo), MANAGER);

    await card(page, 3).getByTestId('stage-pick-squad').click();
    const modal = page.getByTestId('stage-squad-modal');
    await expect(modal).toBeVisible();
    await expect(page.getByTestId('stage-squad-option')).toHaveCount(2);
    await expect(page.getByTestId('stage-squad-option').first()).toContainText('Has scores');
    await expect(page.getByTestId('stage-squad-save')).toBeDisabled();

    await page.getByTestId('stage-squad-cancel').click();
    await expect(page.getByTestId('stage-squad-modal')).toHaveCount(0);
    await expect(card(page, 3).getByTestId('stage-flag-needs-squad')).toBeVisible();
    await expect(status(page, 3)).toHaveText('Pending');
  });

  test('picking a squad clears Needs squad and computes the Survivor Stage', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_SQUAD_ID, testInfo);
    await openSeries(page, id, MANAGER);
    const stageId = (await card(page, 3).getAttribute('data-stage-id')) as string;

    await card(page, 3).getByTestId('stage-pick-squad').click();
    const option = page.getByTestId('stage-squad-option').first();
    const squadId = (await option.getAttribute('data-squad-id')) as string;
    await option.locator('input[type="radio"]').check();
    await page.getByTestId('stage-squad-save').click();

    await expect(page.getByTestId('stage-squad-modal')).toHaveCount(0);
    await expect(toast(page)).toContainText('Squad Saved');
    await expect(card(page, 3).getByTestId('stage-flag-needs-squad')).toHaveCount(0);
    await expect(status(page, 3)).toHaveText('Computed');
    await expect(card(page, 3).getByTestId('stage-headline')).toHaveText('4 advance');

    const sent = await lastRequest(page, 'PUT', `/series/${id}/stages/${stageId}/squad`);
    expect(sent.squad.squadId).toBe(squadId);
    expect(sent.squad.version).toBe(20);
  });

  test('a 422 on Pick squad stays in the dialog with its message', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_SQUAD_ID, testInfo);
    await openSeries(page, id, MANAGER);
    const stageId = (await card(page, 3).getAttribute('data-stage-id')) as string;
    await page.request.post(`${MOCK_API}/__mock/fail`, {
      params: { path: `/series/${id}/stages/${stageId}/squad`, status: '422', detail: 'The tournament has no such squad.' },
    });

    try {
      await card(page, 3).getByTestId('stage-pick-squad').click();
      await page.getByTestId('stage-squad-option').last().locator('input[type="radio"]').check();
      await page.getByTestId('stage-squad-save').click();

      await expect(page.getByTestId('stage-squad-error')).toContainText('The tournament has no such squad.');
      await expect(page.getByTestId('stage-squad-modal')).toBeVisible();
      await expect(status(page, 3)).toHaveText('Pending');
    } finally {
      await page.request.post(`${MOCK_API}/__mock/reset`, { params: { path: `/series/${id}/stages/${stageId}/squad` } });
    }
  });
});

test.describe('Series advancement: cancelled Stage tournament', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.describe.configure({ mode: 'serial' });

  test.beforeEach(async ({ page }, testInfo) => {
    await resetSeries(page, seriesIdFor(MOCK_ADVANCEMENT_CANCELLED_ID, testInfo));
  });

  test('the rail flags the cancelled Stage and links to the edit page', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_CANCELLED_ID, testInfo);
    await openSeries(page, id, MANAGER);

    const flag = card(page, 2).getByTestId('stage-flag-cancelled');
    await expect(flag).toContainText('Tournament cancelled: remove it from the Series');
    await expect(flag.getByRole('link', { name: 'remove it from the Series' })).toHaveAttribute('href', `/series/${id}/edit`);
    await expect(page.getByTestId('stage-flag-cancelled')).toHaveCount(1);
    await expect(page.locator('.series-node--cancelled')).toHaveCount(1);

    const panel = await expand(page, 2);
    await expect(panel.getByTestId('stage-output-pending')).toContainText('This tournament was cancelled');
  });

  test('a locked Series lets the editor remove only the cancelled Stage, and the Stage list shrinks', async ({ page }, testInfo) => {
    const id = seriesIdFor(MOCK_ADVANCEMENT_CANCELLED_ID, testInfo);
    await page.request.post(`/__test/login?permissions=${MANAGER}`);
    await page.goto(`/series/${id}/edit`);
    await page.waitForSelector('[data-testid="stage-remove-cancelled"]');

    await expect(page.getByTestId('stage-remove-cancelled')).toHaveCount(1);
    await expect(page.getByTestId('stage-cancelled-note')).toHaveText('Tournament cancelled: remove it from the Series');
    await expect(page.getByTestId('series-cancelled-check-warning')).toHaveCount(0);
    await expect(page.locator('li.series-grid__row')).toHaveCount(4);

    await page.getByTestId('stage-remove-cancelled').click();
    await expect(page.locator('li.series-grid__row')).toHaveCount(3);
    await expect(page.getByTestId('stage-remove-cancelled')).toHaveCount(0);

    await page.getByRole('button', { name: 'Save changes' }).click();
    await expect(page).toHaveURL(new RegExp(`/series/${id}$`));

    const sent = await lastRequest(page, 'PUT', `/series/${id}`);
    expect(sent.series.stages).toHaveLength(3);

    const detail = await page.request.get(`${MOCK_API}/series/${id}`).then((r) => r.json());
    expect(detail.stages).toHaveLength(3);
    const advancement = await page.request.get(`${MOCK_API}/series/${id}/advancement`).then((r) => r.json());
    expect(advancement.stages).toHaveLength(3);

    await page.waitForSelector('[data-testid="series-stage-card"]');
    await expect(cards(page)).toHaveCount(3);
    await expect(page.getByTestId('stage-flag-cancelled')).toHaveCount(0);
  });
});


test.describe('Series advancement: marking a Stage official', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.describe.configure({ mode: 'serial' });

  test.beforeEach(async ({ page }, testInfo) => {
    await resetSeries(page, seriesIdFor(MOCK_ADVANCEMENT_REVIEW_ID, testInfo));
  });

  test('a Manager marks the ready Stage official after confirming, and the next Stage becomes ready', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_REVIEW_ID, testInfo), MANAGER);

    await expect(status(page, 1)).toHaveText('Computed');
    await expect(page.getByTestId('stage-make-official')).toHaveCount(1);
    await expect(card(page, 1).getByTestId('stage-make-official')).toBeVisible();

    await card(page, 1).getByTestId('stage-make-official').click();
    await expect(page.getByText('Mark the 1st tournament official?')).toBeVisible();
    await page.locator('.confirm-action-modal-confirm').click();

    await expect(status(page, 1)).toHaveText('Official');
    await expect(card(page, 2).getByTestId('stage-make-official')).toBeVisible();
    await expect(card(page, 1).getByTestId('stage-make-official')).toHaveCount(0);
  });

  test('cancelling the confirmation leaves the Stage Computed', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_REVIEW_ID, testInfo), MANAGER);

    await card(page, 1).getByTestId('stage-make-official').click();
    await page.locator('.confirm-action-modal-cancel').click();

    await expect(status(page, 1)).toHaveText('Computed');
  });

  test('a Tournament Director sees the rail and Mark official, but not Recompute', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_REVIEW_ID, testInfo), TOURNAMENT_DIRECTOR);

    await expect(page.getByTestId('series-progress')).toBeVisible();
    await expect(card(page, 1).getByTestId('stage-make-official')).toBeVisible();
    await expect(page.getByTestId('stage-recompute')).toHaveCount(0);
    await expect(page.getByTestId('stage-pick-squad')).toHaveCount(0);
  });

  test('an editor without Series.MakeStageOfficial sees no Mark official button', async ({ page }, testInfo) => {
    await openSeries(page, seriesIdFor(MOCK_ADVANCEMENT_REVIEW_ID, testInfo), EDITOR_ONLY);

    await expect(page.getByTestId('stage-recompute').first()).toBeVisible();
    await expect(page.getByTestId('stage-make-official')).toHaveCount(0);
  });

  test('the public sees nothing until a Stage is official, then sees who advanced', async ({ page }, testInfo) => {
    const seriesId = seriesIdFor(MOCK_ADVANCEMENT_REVIEW_ID, testInfo);

    await page.goto(`/series/${seriesId}`);
    await page.waitForSelector('.series-stage-list');
    await expect(page.getByTestId('series-stage-results')).toHaveCount(0);

    await page.request.post(`/__test/login?permissions=${MANAGER}`);
    await page.goto(`/series/${seriesId}`);
    await page.waitForSelector('[data-testid="series-stage-card"]');
    await card(page, 1).getByTestId('stage-make-official').click();
    await page.locator('.confirm-action-modal-confirm').click();
    await expect(status(page, 1)).toHaveText('Official');

    await page.context().clearCookies();
    await page.goto(`/series/${seriesId}`);
    await page.waitForSelector('[data-testid="series-stage-results"]');
    await expect(page.getByTestId('series-stage-results')).toHaveCount(1);
    await expect(page.getByTestId('stage-status')).toHaveCount(0);
  });

  test('the public sees a bowler who already advanced in place, the full Survivor standings, and the Placement positions only once the Placement Stage is official', async ({ page }, testInfo) => {
    const seriesId = seriesIdFor(MOCK_ADVANCEMENT_FINALE_ID, testInfo);
    await resetSeries(page, seriesId);

    await page.goto(`/series/${seriesId}`);
    await page.waitForSelector('[data-testid="series-stage-results"]');
    const stages = page.getByTestId('series-stage-results');
    await expect(stages).toHaveCount(3);
    await expect(stages.nth(1).getByTestId('series-advancer').filter({ hasText: 'Advanced in 1st tournament' })).toHaveCount(1);
    await expect(stages.nth(2)).toContainText('Advanced');
    await expect(stages.nth(2).getByRole('cell', { name: 'No', exact: true }).first()).toBeVisible();

    await page.request.post(`/__test/login?permissions=${MANAGER}`);
    await page.goto(`/series/${seriesId}`);
    await page.waitForSelector('[data-testid="series-stage-card"]');
    await expect(card(page, 4).getByTestId('stage-make-official')).toBeVisible();
    await card(page, 4).getByTestId('stage-make-official').click();
    await page.locator('.confirm-action-modal-confirm').click();
    await expect(status(page, 4)).toHaveText('Official');

    await page.context().clearCookies();
    await page.goto(`/series/${seriesId}`);
    // With standings on the page the tournament cards start closed.
    await expect(page.getByTestId('series-standings')).toBeVisible();
    await expect(page.getByTestId('series-stage-results')).toHaveCount(0);
    const toggles = page.getByTestId('series-stage-toggle');
    await expect(async () => {
      await toggles.last().click();
      await expect(page.getByTestId('series-stage-results')).toHaveCount(1, { timeout: 1000 });
    }).toPass();
    // The Placement Stage lists every position, not only the finalists.
    const placement = page.getByTestId('series-stage-results');
    await expect(placement.getByRole('columnheader', { name: 'Finalist' })).toBeVisible();
    await expect(placement.getByRole('cell', { name: 'No', exact: true }).first()).toBeVisible();
  });
});

test.describe('Series advancement: the point list', () => {
  test.describe.configure({ mode: 'serial' });

  const pointsCard = (page: Page) => page.getByTestId('series-points-list-card');

  async function openList(page: Page, testInfo: TestInfo) {
    const seriesId = seriesIdFor(MOCK_POINTS_LIST_ID, testInfo);
    await resetSeries(page, seriesId);
    await openSeries(page, seriesId, ADMIN);
    const toggle = pointsCard(page).locator('.series-expander');
    if ((await toggle.getAttribute('aria-expanded')) !== 'true') await toggle.click();
    await expect(toggle).toHaveAttribute('aria-expanded', 'true');
    return seriesId;
  }

  async function clearFirst(page: Page) {
    await pointsCard(page).getByTestId('points-list-clear').first().click();
  }

  async function giveReason(page: Page, reason: string) {
    await page.getByTestId('stage-override-reason').fill(reason);
    await page.getByTestId('stage-override-save').click();
  }

  test('adds a bowler, then removes that pick', async ({ page }, testInfo) => {
    const seriesId = await openList(page, testInfo);
    await page.getByTestId('points-list-add-bowler').click();
    const picker = page.getByTestId('stage-override-bowler').locator('input');
    await dialogHasFocus(page);
    await picker.click();
    await picker.fill('Nina');
    await page.getByRole('option', { name: /Nina Newcomer/ }).click();
    await page.locator('#override-points').fill('300');

    await giveReason(page, 'From the printed list.');

    await expect(toast(page)).toContainText('Bowler Added');
    await expect(pointsCard(page)).toContainText('Nina Newcomer');
    const sent = await lastRequest(page, 'POST', `/series/${seriesId}/points-list/overrides`);
    expect(JSON.stringify(sent)).toContain('From the printed list.');

    // On a phone, Actions sits with the secondary cells until the row is tapped. neba-data-table.js hides those
    // cells a frame after the table renders, so wait for it before asking what is visible.
    const row = pointsCard(page).locator('tbody tr[data-expandable]', { has: page.getByTestId('override-remove') }).first();
    await expect(row).toBeAttached();
    const remove = pointsCard(page).getByTestId('override-remove').first();
    if (!(await remove.isVisible())) {
      await row.click({ position: { x: 5, y: 5 } });
    }
    await remove.click();
    await visibleConfirm(page).click();

    await expect(toast(page).filter({ hasText: 'Override Removed' })).toBeVisible();
    await expect(pointsCard(page).getByTestId('override-remove')).toHaveCount(0);
  });

  test('clears a bowler from the list', async ({ page }, testInfo) => {
    await openList(page, testInfo);

    await clearFirst(page);
    await giveReason(page, 'Withdrew.');

    await expect(toast(page)).toContainText('Bowler Cleared');
    await expect(pointsCard(page).getByTestId('points-list-clear')).toHaveCount(0);
  });

  test('keeps the dialog open when the server refuses a clear', async ({ page }, testInfo) => {
    const seriesId = await openList(page, testInfo);
    const path = `/series/${seriesId}/points-list/overrides`;
    await page.request.post(`${MOCK_API}/__mock/fail?path=${path}&status=422&detail=Not on the list.`);

    await clearFirst(page);
    await giveReason(page, 'Withdrew.');

    await expect(page.getByTestId('stage-override-error')).toContainText('Not on the list.');
    await page.request.post(`${MOCK_API}/__mock/reset?path=${path}`);
  });

  test('marks the list official, then recomputes it after confirmation', async ({ page }, testInfo) => {
    const seriesId = await openList(page, testInfo);

    await page.getByTestId('points-list-make-official').click();
    await visibleConfirm(page).click();
    await expect(pointsCard(page).getByTestId('points-list-status')).toContainText('Official');

    await page.getByTestId('points-list-recompute').click();
    await visibleConfirm(page).click();

    await expect(pointsCard(page).getByTestId('points-list-status')).toContainText('Computed');
    const sent = await lastRequest(page, 'POST', `/series/${seriesId}/points-list/recomputations`);
    expect(JSON.stringify(sent).toLowerCase()).toContain('"confirmresetofficial":true');
  });
});

