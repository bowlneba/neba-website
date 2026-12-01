import { test, expect } from '@playwright/test';
import {
  MOCK_TOURNAMENT_INVITATIONAL_ERRORS_ID,
  MOCK_TOURNAMENT_INVITATIONAL_PAST_ID,
  MOCK_TOURNAMENT_INVITATIONAL_UPCOMING_ID,
  MOCK_TOURNAMENT_TEAM_ID,
  perProjectTournamentId,
} from './mock-api/mock-api-server';
import { gotoInteractive } from './blazor';
import { useMockLock } from './mock-lock';

const MOCK_TOURNAMENT_ID = '01JX0000000000000000000010';
const MOCK_TOURNAMENT_OIL_REVEAL_PENDING_ID = '01JX0000000000000000000030';
const MOCK_TOURNAMENT_OIL_REVEALED_ID = '01JX0000000000000000000031';
const MOCK_TOURNAMENT_OIL_REVEAL_MGMT_ID = '01JX0000000000000000000032';
const MOCK_TOURNAMENT_SPONSOR_MGMT_ID = '01JX0000000000000000000040';
const MOCK_ACME_SPONSOR_ID = '01JX0000000000000000000101';
const MOCK_TOURNAMENT_STATUS_ACTIONS_ID = '01JX0000000000000000000050';
const MOCK_TOURNAMENT_TRUNCATE_ACTIONS_ID = '01JX0000000000000000000051';
const MOCK_TOURNAMENT_ADDED_MONEY_UPCOMING_ID = '01JX0000000000000000000060';
const MOCK_TOURNAMENT_ADDED_MONEY_PAST_ID = '01JX0000000000000000000061';

useMockLock('tournament-detail');

test.describe('Tournament Detail page', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_ID}`);
    await page.waitForSelector('.td-hero');
  });

  test('renders tournament name', async ({ page }) => {
    await expect(page.locator('.td-hero__title')).toContainText('NEBA Spring Classic');
  });

  test('hero shows the tournament type badge', async ({ page }) => {
    const badge = page.locator('.td-hero__chips .type-pill');
    await expect(badge).toBeVisible();
    await expect(badge).toHaveClass(/type-singles/);
  });

  test('past tournament uses past hero styling', async ({ page }) => {
    await expect(page.locator('.td-hero')).toHaveClass(/td-hero--past/);
  });

  test('displays champion pill with winner name', async ({ page }) => {
    await expect(page.locator('.td-hero__champion-pill')).toContainText('Current Leader');
  });

  test('back link navigates to tournaments list', async ({ page }) => {
    await page.locator('.tournament-detail__back-link').click();
    await expect(page).toHaveURL('/tournaments');
  });

  test('displays the title sponsor name in the "Presented by" hero text', async ({ page }) => {
    await expect(page.locator('.td-hero__sponsor')).toContainText('Pro Shop Plus');
  });

  test('renders sponsor cards for every tournament sponsor', async ({ page }) => {
    const cards = page.locator('.td-rail-sponsor-card');
    await expect(cards).toHaveCount(2);
    await expect(cards.nth(0)).toContainText('Pro Shop Plus');
    await expect(cards.nth(1)).toContainText('Regional Lanes');
  });

  test('clicking a sponsor card navigates to the sponsor detail page', async ({ page }) => {
    await page.locator('.td-rail-sponsor-card', { hasText: 'Pro Shop Plus' }).click();
    await expect(page).toHaveURL('/sponsors/pro-shop-plus');
  });
});

test.describe('Tournament Detail — not found', () => {
  test('unknown tournament id redirects to not-found', async ({ page }) => {
    await page.goto('/tournaments/does-not-exist');
    await expect(page).toHaveURL('/not-found');
  });
});

test.describe('Tournament Detail — manage sponsors permission boundary', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('does not show the Manage Sponsors section for a viewer without the permission', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_ID}`);
    await page.waitForSelector('.td-hero');

    await expect(page.locator('.mts-panel')).toHaveCount(0);
    await expect(page.getByText('Manage Sponsors')).toHaveCount(0);
  });
});

test.describe('Tournament Detail — manage sponsors (authorized)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });
  test.describe.configure({ mode: 'serial' });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tournaments.ManageSponsors');
    // Starts without Acme: an earlier test, in this browser or another, may have left it attached.
    await page.request.delete(
      `http://localhost:5151/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}/sponsors/${MOCK_ACME_SPONSOR_ID}`
    );
  });

  // Resets the add-sponsor failure override (if any test below set it) so it never leaks into
  // a later test — same rationale as CreateTournament.spec.ts's afterEach.
  test.afterEach(async ({ page }) => {
    await page.request.post(
      `http://localhost:5151/__mock/reset?path=/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}/sponsors`
    );
    await page.request.post(
      `http://localhost:5151/__mock/reset?path=/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}/sponsors/${MOCK_ACME_SPONSOR_ID}`
    );
  });


  // The modal takes focus through a JS call after it opens. Typing before that can lose the input.
  async function dialogHasFocus(page: import('@playwright/test').Page) {
    await expect(page.locator('[role="dialog"]:focus-within').first()).toBeVisible();
  }

  // Attaches Acme through the mock API so the edit specs don't depend on the add spec having run.
  async function attachAcme(page: import('@playwright/test').Page) {
    await page.request.delete(
      `http://localhost:5151/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}/sponsors/${MOCK_ACME_SPONSOR_ID}`
    );
    await page.request.post(`http://localhost:5151/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}/sponsors`, {
      data: { sponsor: { sponsorId: MOCK_ACME_SPONSOR_ID, titleSponsor: false, sponsorshipAmount: 1000 } },
    });
  }

  test('shows the Manage Sponsors section with an empty state for an authorized viewer', async ({ page }) => {
    await gotoInteractive(page, `/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}`);
    await page.waitForSelector('.td-hero');

    await expect(page.locator('.mts-panel')).toBeVisible();
    await expect(page.locator('.mts-panel__empty')).toContainText('No sponsors attached to this tournament yet.');
  });

  test('adds a sponsor via the Add Sponsor modal', async ({ page }) => {
    await gotoInteractive(page, `/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}`);
    await page.waitForSelector('.td-hero');

    await page.locator('.mts-panel__header button', { hasText: '+ Add Sponsor' }).click();
    await expect(page.locator('.neba-modal-backdrop')).toBeVisible();
    await dialogHasFocus(page);

    await page.locator('#sponsor-pick').selectOption({ label: 'Acme Bowling Supply' });
    await page.locator('#sponsor-amount').fill('750');
    await page.locator('#title-sponsor').check();

    await page.locator('.mts-modal-actions button.neba-btn-primary', { hasText: 'Add Sponsor' }).click();

    await expect(page.locator('.neba-toast')).toContainText('Sponsor Added');

    const row = page.locator('.mts-row', { hasText: 'Acme Bowling Supply' });
    await expect(row).toBeVisible();
    await expect(row).toContainText('Title Sponsor');
    await expect(row).toContainText('$750');
  });

  test('edits a sponsor\'s added money via the Edit Added Money modal', async ({ page }) => {
    await attachAcme(page);
    await gotoInteractive(page, `/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}`);
    await page.waitForSelector('.td-hero');

    const row = page.locator('.mts-row', { hasText: 'Acme Bowling Supply' });
    await row.getByRole('button', { name: 'Edit added money for Acme Bowling Supply' }).click();
    await expect(page.locator('.neba-modal-backdrop')).toBeVisible();
    await dialogHasFocus(page);

    await page.locator('#sponsor-edit-amount').fill('1200');
    await page.locator('.mts-modal-actions button.neba-btn-primary', { hasText: 'Save' }).click();

    await expect(page.locator('.neba-toast')).toContainText('Added Money Updated');
    await expect(row).toContainText('$1,200');
  });

  test('keeps Save off for an empty or out-of-range added money amount', async ({ page }) => {
    await attachAcme(page);
    await gotoInteractive(page, `/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}`);
    await page.waitForSelector('.td-hero');

    await page.getByRole('button', { name: 'Edit added money for Acme Bowling Supply' }).click();
    await dialogHasFocus(page);
    const amount = page.locator('#sponsor-edit-amount');
    const save = page.locator('.mts-modal-actions button.neba-btn-primary', { hasText: 'Save' });

    await amount.fill('1200');
    await expect(save).toBeEnabled();
    await amount.fill('100000');
    await expect(save).toBeDisabled();
    await amount.fill('');
    await expect(save).toBeDisabled();
  });

  test('shows an error alert and keeps the modal open when editing a sponsor\'s added money fails', async ({ page }) => {
    await attachAcme(page);
    await page.request.post(
      `http://localhost:5151/__mock/fail?path=/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}/sponsors/${MOCK_ACME_SPONSOR_ID}&status=409`
    );

    await gotoInteractive(page, `/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}`);
    await page.waitForSelector('.td-hero');

    await page.getByRole('button', { name: 'Edit added money for Acme Bowling Supply' }).click();
    await dialogHasFocus(page);
    await page.locator('#sponsor-edit-amount').fill('300');
    await page.locator('.mts-modal-actions button.neba-btn-primary', { hasText: 'Save' }).click();

    await expect(page.locator('.neba-alert-title')).toContainText("Couldn't Update Amount");
    await expect(page.locator('.neba-modal-backdrop')).toBeVisible();
  });

  test('removes a sponsor after confirming', async ({ page }) => {
    await attachAcme(page);
    await gotoInteractive(page, `/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}`);
    await page.waitForSelector('.td-hero');

    const row = page.locator('.mts-row', { hasText: 'Acme Bowling Supply' });
    await expect(row).toBeVisible();
    await row.locator('.mts-row__remove').click();

    await expect(page.locator('.neba-modal-backdrop')).toContainText('Remove sponsor?');
    await page.locator('button.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-toast')).toContainText('Sponsor Removed');
    await expect(page.locator('.mts-panel__empty')).toContainText('No sponsors attached to this tournament yet.');
  });

  test('cancelling with unsaved changes shows a clickable discard confirmation above the Add Sponsor modal', async ({ page }) => {
    await gotoInteractive(page, `/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}`);
    await page.waitForSelector('.td-hero');

    await page.locator('.mts-panel__header button', { hasText: '+ Add Sponsor' }).click();
    await dialogHasFocus(page);
    await page.locator('#sponsor-pick').selectOption({ label: 'Acme Bowling Supply' });

    await page.locator('.mts-modal-actions button.neba-btn-secondary', { hasText: 'Cancel' }).click();

    // Regression: the discard confirmation used to render behind the still-open Add Sponsor
    // modal (both backdrops shared z-index 1000), making it unclickable.
    const confirmDialog = page.getByRole('dialog', { name: 'Discard unsaved changes?' });
    await expect(confirmDialog).toBeVisible();
    await confirmDialog.locator('button.confirm-action-modal-confirm', { hasText: 'Discard' }).click();

    await expect(page.locator('.neba-modal-backdrop')).toHaveCount(0);
  });

  test('shows an error alert and keeps the modal state when adding a sponsor fails', async ({ page }) => {
    await page.request.post(
      `http://localhost:5151/__mock/fail?path=/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}/sponsors&status=409`
    );

    await gotoInteractive(page, `/tournaments/${MOCK_TOURNAMENT_SPONSOR_MGMT_ID}`);
    await page.waitForSelector('.td-hero');

    await page.locator('.mts-panel__header button', { hasText: '+ Add Sponsor' }).click();
    await dialogHasFocus(page);
    await page.locator('#sponsor-pick').selectOption({ label: 'Acme Bowling Supply' });
    await page.locator('#sponsor-amount').fill('500');
    await page.locator('.mts-modal-actions button.neba-btn-primary', { hasText: 'Add Sponsor' }).click();

    await expect(page.locator('.neba-alert-title')).toContainText("Couldn't Add Sponsor");
  });
});

test.describe('Tournament Detail — oil pattern reveal gating', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('hides full pattern details before reveal for an ordinary viewer', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_OIL_REVEAL_PENDING_ID}`);
    await page.waitForSelector('.td-hero');

    const section = page.locator('.tournament-detail__section').filter({ hasText: 'Oil Pattern' });
    await expect(section).toBeVisible();
    await expect(section.locator('.td-pattern-card')).toHaveCount(0);
    await expect(section.locator('.td-hero__chip', { hasText: 'Medium' })).toBeVisible();
  });

  test('shows full pattern details once the reveal date/time has passed', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_OIL_REVEALED_ID}`);
    await page.waitForSelector('.td-hero');

    await expect(page.locator('.td-pattern-card__name')).toContainText('Scorpion');
    await expect(page.locator('.td-reveal-note')).toContainText('Revealed to the public');
  });

  test('shows full pattern details before reveal for a viewer with tournament-management permission', async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tournaments.ManageSponsors');

    await page.goto(`/tournaments/${MOCK_TOURNAMENT_OIL_REVEAL_MGMT_ID}`);
    await page.waitForSelector('.td-hero');

    await expect(page.locator('.td-pattern-card__name')).toContainText('Scorpion');
    await expect(page.locator('.td-reveal-note')).toContainText('Full details reveal to the public on');
  });
});

test.describe('Tournament Detail — delete tournament (unauthenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('does not show the delete button', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_ID}`);
    await page.waitForSelector('.td-hero');
    await expect(page.locator('.td-hero__delete-btn')).toHaveCount(0);
  });
});

test.describe('Tournament Detail — delete tournament (authorized)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });
  test.describe.configure({ mode: 'serial' });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tournaments.DeleteTournament');
  });

  test('shows the delete button', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_ID}`);
    await page.waitForSelector('.td-hero');
    await expect(page.locator('.td-hero__delete-btn')).toBeVisible();
  });

  test('navigates back to the tournament schedule after confirming delete', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_ID}`);
    await page.waitForSelector('.td-hero');

    await page.locator('.td-hero__delete-btn').click();
    await expect(page.locator('.neba-modal-content')).toContainText('Delete tournament?');

    await page.locator('button.confirm-action-modal-confirm').click();

    await expect(page).toHaveURL(/\/tournaments$/);
  });

  test('shows a conflict toast and stays on the page when the tournament has historical records', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_ID}`);
    await page.waitForSelector('.td-hero');

    // Set the failure override only after the initial GET has loaded the page — GET and DELETE
    // share the same /tournaments/{id} path, so setting it beforehand would break the page load too.
    await page.request.post(
      `http://localhost:5151/__mock/fail?path=/tournaments/${MOCK_TOURNAMENT_ID}&status=409`);

    await page.locator('.td-hero__delete-btn').click();
    await page.locator('button.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-toast')).toContainText('Delete Failed');
    await expect(page).toHaveURL(new RegExp(`/tournaments/${MOCK_TOURNAMENT_ID}$`));

    await page.request.post(
      `http://localhost:5151/__mock/reset?path=/tournaments/${MOCK_TOURNAMENT_ID}`);
  });
});

test.describe('Tournament Detail — manage status (unauthenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('does not show the truncate or cancel buttons', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_STATUS_ACTIONS_ID}`);
    await page.waitForSelector('.td-hero');
    await expect(page.locator('.td-hero__truncate-btn')).toHaveCount(0);
    await expect(page.locator('.td-hero__cancel-btn')).toHaveCount(0);
  });
});

test.describe('Tournament Detail — manage status (authorized)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });
  test.describe.configure({ mode: 'serial' });

  // Per-project copies of the tournaments, so parallel browser projects don't change each other's state.
  let statusActionsId: string;
  let truncateActionsId: string;

  test.beforeEach(async ({ page }, testInfo) => {
    statusActionsId = perProjectTournamentId(MOCK_TOURNAMENT_STATUS_ACTIONS_ID, testInfo.project.name);
    truncateActionsId = perProjectTournamentId(MOCK_TOURNAMENT_TRUNCATE_ACTIONS_ID, testInfo.project.name);
    await page.request.post('/__test/login?permissions=Tournaments.ManageTournamentStatus');
  });

  // Resets any failure override set below so it never leaks into a later test — same rationale
  // as CreateTournament.spec.ts's afterEach. Harmless to call when no override is set.
  test.afterEach(async ({ page }) => {
    await page.request.post(
      `http://localhost:5151/__mock/reset?path=/tournaments/${statusActionsId}/truncate`
    );
    await page.request.post(
      `http://localhost:5151/__mock/reset?path=/tournaments/${statusActionsId}/cancel`
    );
  });

  test('shows the truncate and cancel buttons while the tournament is scheduled', async ({ page }) => {
    await page.goto(`/tournaments/${statusActionsId}`);
    await page.waitForSelector('.td-hero');
    await expect(page.locator('.td-hero__truncate-btn')).toBeVisible();
    await expect(page.locator('.td-hero__cancel-btn')).toBeVisible();
    await expect(page.locator('.td-status-badge')).toHaveCount(0);
  });

  test('shows a failed toast and leaves the tournament scheduled when truncating fails', async ({ page }) => {
    await page.goto(`/tournaments/${statusActionsId}`);
    await page.waitForSelector('.td-hero');

    // Set the failure override only after the initial GET has loaded the page — GET and PATCH
    // share the same /tournaments/{id} path prefix, so setting it beforehand would break the
    // page load too (same pattern as the delete-tournament conflict test above).
    await page.request.post(
      `http://localhost:5151/__mock/fail?path=/tournaments/${statusActionsId}/truncate&status=409`
    );

    await page.locator('.td-hero__truncate-btn').click();
    await page.locator('button.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-toast')).toContainText('Truncate Failed');
    await expect(page.locator('.td-status-badge')).toHaveCount(0);
    await expect(page.locator('.td-hero__truncate-btn')).toBeVisible();
    await expect(page.locator('.td-hero__cancel-btn')).toBeVisible();
  });

  test('shows a failed toast and leaves the tournament scheduled when cancelling fails', async ({ page }) => {
    await page.goto(`/tournaments/${statusActionsId}`);
    await page.waitForSelector('.td-hero');

    await page.request.post(
      `http://localhost:5151/__mock/fail?path=/tournaments/${statusActionsId}/cancel&status=409`
    );

    await page.locator('.td-hero__cancel-btn').click();
    await page.locator('button.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-toast')).toContainText('Cancel Failed');
    await expect(page.locator('.td-status-badge')).toHaveCount(0);
    await expect(page.locator('.td-hero__truncate-btn')).toBeVisible();
    await expect(page.locator('.td-hero__cancel-btn')).toBeVisible();
  });

  test('marks the tournament cancelled after confirming, hides the status actions, and shows the cancelled badge and note', async ({ page }) => {
    await page.goto(`/tournaments/${statusActionsId}`);
    await page.waitForSelector('.td-hero');

    await page.locator('.td-hero__cancel-btn').click();
    await expect(page.locator('.neba-modal-content')).toContainText('Cancel this tournament?');

    await page.locator('button.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-toast')).toContainText('Tournament Cancelled');
    await expect(page.locator('.td-status-badge')).toContainText('Cancelled');
    await expect(page.locator('.td-eligibility-note')).toContainText('No official results');
    await expect(page.locator('.td-hero__truncate-btn')).toHaveCount(0);
    await expect(page.locator('.td-hero__cancel-btn')).toHaveCount(0);
  });

  // Uses MOCK_TOURNAMENT_TRUNCATE_ACTIONS_ID rather than MOCK_TOURNAMENT_STATUS_ACTIONS_ID —
  // Truncate finalizes the tournament just like Cancel above, so it needs its own tournament to
  // avoid observing (or clobbering) the Cancel happy-path test's finalized status.
  test('marks the tournament truncated after confirming, hides the status actions, and shows the truncated badge and note', async ({ page }) => {
    await page.goto(`/tournaments/${truncateActionsId}`);
    await page.waitForSelector('.td-hero');

    await page.locator('.td-hero__truncate-btn').click();
    await expect(page.locator('.neba-modal-content')).toContainText('Mark tournament truncated?');

    await page.locator('button.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-toast')).toContainText('Tournament Truncated');
    await expect(page.locator('.td-status-badge')).toContainText('Truncated');
    await expect(page.locator('.td-eligibility-note')).toContainText('Does not count toward a title');
    await expect(page.locator('.td-hero__truncate-btn')).toHaveCount(0);
    await expect(page.locator('.td-hero__cancel-btn')).toHaveCount(0);
  });
});

test.describe('Tournament Detail — added money breakdown', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('upcoming tournament lists sponsors by amount with NEBA last', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_ADDED_MONEY_UPCOMING_ID}`);
    await page.waitForSelector('.td-hero');

    await expect(page.locator('.td-rail-price__value')).toHaveText('$1,550');
    await expect(page.locator('.td-rail-price .tamb__line')).toHaveText([
      /Pro Shop Plus\s*\$1,000/,
      /Greater Boston Area Bowling Proprietors Association & Friends of NEBA\s*\$250/,
      /NEBA\s*\$300/,
    ]);
  });

  test('past tournament lists tied sponsors A to Z and leaves out the zero-amount sponsor', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_ADDED_MONEY_PAST_ID}`);
    await page.waitForSelector('.td-hero');

    await expect(page.locator('.td-rail-card .tamb__line')).toHaveText([
      /Regional Lanes\s*\$700/,
      /Zenith Lanes\s*\$700/,
      /NEBA\s*\$100/,
    ]);
    await expect(page.locator('.tamb')).not.toContainText('Presenting Co');
    await expect(page.locator('.td-hero__sponsor')).toContainText('Presenting Co');
  });

  test.describe('on a phone', () => {
    test.use({ viewport: { width: 375, height: 800 } });

    test('keeps a long sponsor name inside the page width', async ({ page }) => {
      await page.goto(`/tournaments/${MOCK_TOURNAMENT_ADDED_MONEY_UPCOMING_ID}`);
      await page.waitForSelector('.td-hero');

      const overflows = await page.evaluate(
        () => document.documentElement.scrollWidth > document.documentElement.clientWidth
      );
      expect(overflows).toBe(false);
    });
  });
});


test.describe('Tournament Detail page - rules link', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('upcoming Invitational opens the rules slide-out, closes on Escape and links to the full page', async ({ page }) => {
    await page.goto('/tournaments/01JX0000000000000000000070');
    await page.waitForSelector('.td-hero');

    const button = page.getByRole('button', { name: 'Invitational rules' });
    await button.click();

    const dialog = page.getByRole('dialog');
    await expect(dialog).toContainText('Rule 601');
    await expect(dialog).not.toContainText('Rule 602');

    const fullLink = dialog.getByRole('link', { name: 'Open full rules page' });
    await expect(fullLink).toHaveAttribute('href', '/tournaments/rules#invitational');

    // Escape is handled by the dialog, so wait until focus has moved into it.
    await expect(dialog).toBeFocused();
    await page.keyboard.press('Escape');
    await expect(dialog).toBeHidden();
    await expect(button).toBeFocused();

    await button.click();
    await page.getByRole('dialog').getByRole('link', { name: 'Open full rules page' }).click();
    await expect(page).toHaveURL(/\/tournaments\/rules#invitational$/);
  });

  test('completed Invitational has no rules button', async ({ page }) => {
    await page.goto('/tournaments/01JX0000000000000000000071');
    await page.waitForSelector('.td-hero');

    await expect(page.getByRole('button', { name: 'Invitational rules' })).toHaveCount(0);
  });
});

test.describe('Tournament Detail page — team eligibility and defending champions', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('a scheduled team tournament links to the team eligibility checker', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_TEAM_ID}`);
    await page.waitForSelector('.td-hero');

    const link = page.locator('.td-help-cards a.td-team-link');
    await expect(link).toContainText('Check team eligibility');
    await link.click();

    await expect(page).toHaveURL(new RegExp(`/tournaments/${MOCK_TOURNAMENT_TEAM_ID}/team-eligibility$`));
  });

  test('a scheduled tournament with a previous tournament shows its defending champions in the hero', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_TEAM_ID}`);
    await page.waitForSelector('.td-hero');

    const panel = page.locator('.td-hero .defending--panel');
    await expect(panel).toContainText('Defending champions');
    await expect(panel).toContainText('2098 Season');
    await expect(panel).toContainText('Dana Defender / Dave Defender');
  });

  test('a team that won two tournaments in a row shows the 2x medallion in the hero', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_TEAM_ID}`);
    await page.waitForSelector('.td-hero');

    const medal = page.locator('.td-hero .defending--panel .defending__medal');
    await expect(medal).toHaveText('2x');
    await expect(medal).toHaveAttribute('aria-label', '2 titles in a row');
  });

  test('a completed tournament shows neither the eligibility link nor defending champions', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_ID}`);
    await page.waitForSelector('.td-hero');

    await expect(page.locator('a.td-team-link')).toHaveCount(0);
    await expect(page.locator('.defending')).toHaveCount(0);
  });
});

test.describe('Tournament Detail page — eligible bowlers', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('a scheduled Invitational lists and filters eligible bowlers, and a past one has no section', async ({ page }) => {
    await page.goto(`/tournaments/${MOCK_TOURNAMENT_INVITATIONAL_UPCOMING_ID}`);
    await page.waitForSelector('.eligible-bowlers__table tbody tr');

    const rows = page.locator('.eligible-bowlers__table tbody tr');
    await expect(rows).toHaveCount(3);

    // The page is server-rendered until its Blazor circuit attaches, and text typed before then is
    // lost, so refill until the list narrows.
    await expect(async () => {
      await page.locator('.eligible-bowlers__search').fill('baxter');
      await expect(rows).toHaveCount(1, { timeout: 1000 });
    }).toPass({ timeout: 20000 });
    await expect(rows).toContainText('Ben Baxter');

    await page.goto(`/tournaments/${MOCK_TOURNAMENT_INVITATIONAL_PAST_ID}`);
    await page.waitForSelector('.td-hero');
    await expect(page.locator('.eligible-bowlers')).toHaveCount(0);
  });

  test('a failed load shows an error beside the rest of the page, and Try again loads the list', async ({ page }, testInfo) => {
    const tournamentId = perProjectTournamentId(MOCK_TOURNAMENT_INVITATIONAL_ERRORS_ID, testInfo.project.name);
    const failPath = `/tournaments/${tournamentId}/eligible-bowlers`;

    try {
      // A 4xx: a 5xx would make the site retry past the expect timeout.
      await page.request.post(`http://localhost:5151/__mock/fail?path=${failPath}&status=400`);
      await page.goto(`/tournaments/${tournamentId}`);

      await expect(page.locator('.eligible-bowlers__error')).toContainText('Could not load the eligible bowlers.');
      await expect(page.locator('.td-hero__title')).toContainText('NEBA Upcoming Invitational');

      await page.request.post(`http://localhost:5151/__mock/reset?path=${failPath}`);
      await page.getByRole('button', { name: 'Try again' }).click();

      await expect(page.locator('.eligible-bowlers__table tbody tr')).toHaveCount(3);
    } finally {
      await page.request.post(`http://localhost:5151/__mock/reset?path=${failPath}`);
    }
  });
});
