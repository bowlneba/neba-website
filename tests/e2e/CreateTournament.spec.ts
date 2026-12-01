import { test, expect } from '@playwright/test';

import { fillDateInput, fillDateTimeInput } from './fixtures/date-input-helpers';
import { useMockLock } from './mock-lock';

useMockLock('create-tournament');

test.describe.configure({ mode: 'serial' });

test.describe('Tournaments page — create tournament (unauthenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('does not show the Create Tournament button', async ({ page }) => {
    await page.goto('/tournaments');
    await page.waitForSelector('h1');
    await expect(page.getByRole('link', { name: 'Create Tournament' })).toHaveCount(0);
  });

  test('shows a permission message when navigating directly to the create page', async ({ page }) => {
    await page.goto('/tournaments/new');
    await expect(page.locator('.news-empty-text')).toContainText("don't have permission to create tournaments");
  });
});

test.describe('Tournaments page — create tournament (authenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=Tournaments.CreateTournament');
  });

  // A failed assertion earlier in a test can abort it before its own /__mock/reset call runs,
  // leaving the /tournaments override in place and breaking every later test's POST /tournaments —
  // the mock server keys overrides by path only, not method. Resetting here runs regardless of outcome.
  test.afterEach(async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/reset?path=/tournaments');
  });

  test('shows the Create Tournament button and navigates to the create page', async ({ page }) => {
    await page.goto('/tournaments');
    await page.waitForSelector('h1');

    await expect(page.getByRole('link', { name: 'Create Tournament' })).toBeVisible();
    await page.getByRole('link', { name: 'Create Tournament' }).click();

    await expect(page).toHaveURL(/\/tournaments\/new$/);
    await page.waitForSelector('#name');
  });

  test('shows validation errors when submitting an empty form', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.locator('button[type="submit"].neba-btn-primary').click();

    await expect(page.locator('.neba-card')).toContainText('Name is required.');
    await expect(page.locator('.neba-card')).toContainText('Start date is required.');
    await expect(page.locator('.neba-card')).toContainText('End date is required.');
    await expect(page).toHaveURL(/\/tournaments\/new$/);
  });

  test('creates the tournament and navigates to its detail page', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.locator('#name').fill('New Playwright Tournament');
    await fillDateInput(page, 'start-date', '2026-10-04');
    await fillDateInput(page, 'end-date', '2026-10-05');

    await page.locator('button[type="submit"].neba-btn-primary').click();

    await expect(page.locator('.neba-toast')).toContainText('Tournament Created');
    await expect(page).toHaveURL(/\/tournaments\/01JX000000000000000000\d+$/);
  });

  test('uploads a logo and includes it when creating the tournament', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.locator('#name').fill('Logo Upload Tournament');
    await fillDateInput(page, 'start-date', '2026-11-01');
    await fillDateInput(page, 'end-date', '2026-11-02');

    await page.locator('input.neba-file-upload-input').setInputFiles({
      name: 'logo.png',
      mimeType: 'image/png',
      buffer: Buffer.from(
        'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=',
        'base64'
      ),
    });

    await expect(page.locator('.neba-file-upload-item-status--success')).toBeVisible();

    await page.locator('button[type="submit"].neba-btn-primary').click();

    await expect(page.locator('.neba-toast')).toContainText('Tournament Created');
    await expect(page).toHaveURL(/\/tournaments\/01JX000000000000000000\d+$/);
  });

  test('shows an error alert and stays on the page when creation fails', async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/fail?path=/tournaments&status=409');

    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.locator('#name').fill('Conflicting Tournament');
    await fillDateInput(page, 'start-date', '2026-12-01');
    await fillDateInput(page, 'end-date', '2026-12-02');

    await page.locator('button[type="submit"].neba-btn-primary').click();

    await expect(page.locator('.neba-alert-title')).toContainText('Unable to Create Tournament');
    await expect(page).toHaveURL(/\/tournaments\/new$/);
  });

  test('picks a previous tournament and sends it when creating the tournament', async ({ page }, testInfo) => {
    const name = 'Previous Tournament Pick ' + testInfo.project.name;

    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.locator('#name').fill(name);
    await fillDateInput(page, 'start-date', '2027-03-06');
    await fillDateInput(page, 'end-date', '2027-03-07');

    // Same format (Singles) and ended before the start date, from the seasons before it.
    const picker = page.locator('#previous-tournament');
    await expect(picker.locator('option', { hasText: 'NEBA Spring Classic (03/2026)' })).toHaveCount(1);
    await picker.selectOption({ label: 'NEBA Spring Classic (03/2026)' });

    await page.locator('button[type="submit"].neba-btn-primary').click();
    await expect(page.locator('.neba-toast')).toContainText('Tournament Created');

    const response = await page.request.get(
      'http://localhost:5151/__mock/last-request?method=POST&path=' + encodeURIComponent('/tournaments:' + name));
    const sent = await response.json();
    expect(sent.tournament.previousTournamentId).toBe('01JX0000000000000000000010');
  });

  test('sends no previous tournament when none is picked', async ({ page }, testInfo) => {
    const name = 'No Previous Tournament ' + testInfo.project.name;

    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.locator('#name').fill(name);
    await fillDateInput(page, 'start-date', '2027-04-03');
    await fillDateInput(page, 'end-date', '2027-04-04');

    await page.locator('button[type="submit"].neba-btn-primary').click();
    await expect(page.locator('.neba-toast')).toContainText('Tournament Created');

    const response = await page.request.get(
      'http://localhost:5151/__mock/last-request?method=POST&path=' + encodeURIComponent('/tournaments:' + name));
    const sent = await response.json();
    expect(sent.tournament.previousTournamentId ?? null).toBeNull();
  });

  test('clears the previous tournament with a notice when the format changes', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await fillDateInput(page, 'start-date', '2027-03-06');
    await fillDateInput(page, 'end-date', '2027-03-07');
    const picker = page.locator('#previous-tournament');
    await picker.selectOption({ label: 'NEBA Spring Classic (03/2026)' });

    await page.locator('#tournament-type').selectOption('Doubles');

    await expect(page.locator('[role="status"]')).toContainText('same format');
    await expect(picker).toHaveValue('');
  });

  test('picks an existing oil pattern and shows its summary card', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.getByRole('button', { name: 'Pick Existing' }).click();
    await page.locator('#pattern-search').fill('Typhoon');
    await page.locator('.neba-autocomplete-option', { hasText: 'Typhoon' }).click();

    await expect(page.getByText('Typhoon', { exact: true })).toBeVisible();
    await expect(page.locator('.neba-badge', { hasText: 'Medium' }).first()).toBeVisible();
  });

  test('creates a new oil pattern inline via the picker', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.getByRole('button', { name: 'Create New' }).click();

    await page.locator('#new-pattern-name').fill('Playwright Pattern');
    await page.locator('#new-pattern-length').fill('44');
    await page.locator('#new-pattern-volume').fill('25');
    await page.locator('#new-pattern-left').fill('6');
    await page.locator('#new-pattern-right').fill('4');

    await page.locator('button.neba-btn-primary.neba-btn-sm', { hasText: 'Add Pattern' }).click();

    // A successful "Add Pattern" switches the picker back to "Pick Existing" mode with the new
    // pattern selected, proving the create-then-select round trip happened.
    await expect(page.locator('#pattern-search')).toBeVisible();
    await expect(page.getByText('Playwright Pattern', { exact: true })).toBeVisible();
  });

  test('shows a validation error and does not create a pattern when a required field is left blank', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.getByRole('button', { name: 'Create New' }).click();

    await page.locator('#new-pattern-name').fill('Incomplete Pattern');
    // Length, Volume, Left Ratio, and Right Ratio are left blank.

    await page.locator('button.neba-btn-primary.neba-btn-sm', { hasText: 'Add Pattern' }).click();

    await expect(page.locator('p.text-red-600')).toHaveText('Length is required.');
    await expect(page.locator('#new-pattern-name')).toBeVisible();
    await expect(page.getByText('Incomplete Pattern', { exact: true })).not.toBeVisible();
  });

  test('defaults the new pattern name to the search text when no existing pattern matches', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.getByRole('button', { name: 'Pick Existing' }).click();
    await page.locator('#pattern-search').fill('Nonexistent Pattern');
    await expect(page.locator('.neba-autocomplete-empty')).toBeVisible();

    await page.getByRole('button', { name: 'Create New' }).click();

    await expect(page.locator('#new-pattern-name')).toHaveValue('Nonexistent Pattern');
  });

  test('sets the oil pattern reveal date/time', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await fillDateTimeInput(page, 'oil-pattern-reveal', '2026-12-01T14:30');

    const container = page.locator('#oil-pattern-reveal').locator('xpath=..');
    await expect(container.locator('[data-segment="month"]')).toHaveValue('12');
    await expect(container.locator('[data-segment="day"]')).toHaveValue('01');
    await expect(container.locator('[data-segment="hour"]')).toHaveValue('02');
    await expect(container.locator('[data-segment="meridiem"]')).toHaveValue('PM');
  });

  test('warns before discarding unsaved changes on Cancel', async ({ page }) => {
    await page.goto('/tournaments/new');
    await page.waitForSelector('#name');

    await page.locator('#name').fill('Unsaved Tournament');
    await page.locator('button.neba-btn-secondary', { hasText: 'Cancel' }).click();

    await expect(page.locator('.neba-modal-backdrop')).toContainText('Discard unsaved changes?');

    await page.locator('button.confirm-action-modal-confirm').click();
    await expect(page).toHaveURL(/\/tournaments$/);
  });
});
