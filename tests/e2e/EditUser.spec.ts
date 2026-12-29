import { test, expect, type Locator } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { useMockLock } from './mock-lock';

// Users, CreateUser and EditUser share the mock's /security/users routes, which Users.spec.ts forces to fail.
useMockLock('users');

test.describe.configure({ mode: 'serial' });

// The radios are visually hidden; users click the labels, so the specs do too.
async function choose(row: Locator, state: 'added' | 'default' | 'removed'): Promise<void> {
  await row.locator('label[for$="-' + state + '"]').click();
}

const INVITED_USER_ID = '01JX0000000000000000000500';
const ADMIN_USER_ID = '01JX0000000000000000000498';
const STAFF_WITH_TWO_FACTOR_ID = '01JX0000000000000000000499';
const CALLER_PERMISSIONS =
  'System.GetUsers,System.EditUser,Tournaments.DeleteTournament,Tournaments.ManageTournamentStatus';

test.describe('Edit User page (unauthenticated)', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test('sends the visitor to login', async ({ page }) => {
    await page.goto('/management/users/' + INVITED_USER_ID + '/edit');
    await expect(page).toHaveURL(/\/account\/login\?ReturnUrl=/);
  });
});

test.describe('Edit User page (authenticated)', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=' + CALLER_PERMISSIONS);
  });

  // Overrides are keyed by path only (not method), so reset regardless of how a test ended.
  test.afterEach(async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/reset?path=/security/users/' + INVITED_USER_ID);
    await page.request.post('http://localhost:5151/__mock/two-factor/reset?userId=' + STAFF_WITH_TWO_FACTOR_ID);
    await page.request.post('http://localhost:5151/__mock/reset?path=/security/users/' + STAFF_WITH_TWO_FACTOR_ID + '/two-factor');
  });

  test('an old edit address leads to the page in the portal', async ({ page }) => {
    await page.goto('/account/users/' + INVITED_USER_ID + '/edit');
    await expect(page).toHaveURL(new RegExp('/management/users/' + INVITED_USER_ID + '/edit$'));
  });

  test('opens from the Users list, changes a switch and saves', async ({ page }) => {
    await page.goto('/management/users');
    await page.getByRole('link', { name: 'Edit invited.staff@bowlneba.com' }).click();
    await expect(page).toHaveURL(new RegExp('/management/users/' + INVITED_USER_ID + '/edit$'));

    const row = page.getByRole('row', { name: /Delete Tournament(?! Artifacts)/ });
    await choose(row, 'added');
    await expect(row).toContainText('Allowed');

    await page.getByRole('button', { name: 'Save changes' }).click();

    await expect(page).toHaveURL(/\/management\/users$/);
    await expect(page.locator('.neba-toast-title')).toContainText('User Updated');

    const sent = await (
      await page.request.get(
        'http://localhost:5151/__mock/last-request?method=PUT&path=/security/users/' + INVITED_USER_ID,
      )
    ).json();
    expect(sent.user.version).toBe('mock-user-version');
    expect(sent.user.addedPermissions).toEqual(['Tournaments.DeleteTournament']);
    expect(sent.user.removedPermissions).toEqual([]);
  });

  test('asks before the back link drops a change', async ({ page }) => {
    await gotoInteractive(page, '/management/users/' + INVITED_USER_ID + '/edit');
    await choose(page.getByRole('row', { name: /Delete Tournament(?! Artifacts)/ }), 'added');
    await expect(page.getByRole('row', { name: /Delete Tournament(?! Artifacts)/ })).toContainText('Allowed');

    await page.getByRole('link', { name: 'Back to Users' }).click();

    await expect(page.locator('.confirm-action-modal-confirm')).toBeVisible();
    await expect(page).toHaveURL(new RegExp('/management/users/' + INVITED_USER_ID + '/edit$'));
  });

  test('disables Added for a permission the caller does not hold', async ({ page }) => {
    await page.goto('/management/users/' + INVITED_USER_ID + '/edit');

    const row = page.getByRole('row', { name: /Clear Cache/ });
    await expect(row.getByRole('radio', { name: 'Added' })).toBeDisabled();
    await expect(row.getByRole('radio', { name: 'Removed' })).toBeEnabled();
  });

  for (const [userId, state] of [[INVITED_USER_ID, 'Off'], [ADMIN_USER_ID, 'On']]) {
    test(`shows two-factor sign-in as ${state}`, async ({ page }) => {
      await page.goto('/management/users/' + userId + '/edit');

      await expect(page.locator('.edit-user-two-factor-state')).toHaveText(state);
    });
  }

  test('resets two-factor sign-in after asking, and keeps unsaved changes', async ({ page }) => {
    await gotoInteractive(page, '/management/users/' + STAFF_WITH_TWO_FACTOR_ID + '/edit');
    const state = page.locator('.edit-user-two-factor-state');
    // The prompt's confirm button has the same name.
    const reset = page.locator('.edit-user-two-factor').getByRole('button', { name: 'Reset two-factor' });
    const row = page.getByRole('row', { name: /Delete Tournament(?! Artifacts)/ });
    await choose(row, 'added');
    await expect(row).toContainText('Allowed');

    await reset.click();
    await page.locator('.confirm-action-modal-cancel').click();
    await expect(state).toHaveText('On');

    await reset.click();
    await page.locator('.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-toast-title')).toContainText('Two-Factor Reset');
    await expect(state).toHaveText('Off');
    await expect(row).toContainText('Allowed');
    await expect(page.getByText('Two-factor sign-in is off.', { exact: true })).toBeVisible();
    const recorded = await page.request.get(
      'http://localhost:5151/__mock/last-request?method=DELETE&path=/security/users/' + STAFF_WITH_TWO_FACTOR_ID + '/two-factor',
    );
    expect(recorded.ok()).toBe(true);
  });

  test('says a refused reset was refused, and leaves two-factor on', async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/fail?path=/security/users/' + STAFF_WITH_TWO_FACTOR_ID + '/two-factor&status=403');
    await gotoInteractive(page, '/management/users/' + STAFF_WITH_TWO_FACTOR_ID + '/edit');

    await page.locator('.edit-user-two-factor').getByRole('button', { name: 'Reset two-factor' }).click();
    await page.locator('.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-alert').filter({ hasText: 'Unable to Reset Two-Factor' })).toBeVisible();
    await expect(page.locator('.edit-user-two-factor-state')).toHaveText('On');
  });

  test('shows an Admin the reset button, blocked for someone who is not an Admin', async ({ page }) => {
    await page.goto('/management/users');
    await page.getByRole('link', { name: 'Edit admin@bowlneba.com' }).click();

    await expect(page.locator('.edit-user-two-factor .blockable-reason'))
      .toHaveText("Only an Admin can reset an Admin's two-factor sign-in.");
    await expect(page.locator('.edit-user-two-factor button')).toHaveAttribute('aria-disabled', 'true');
  });

  test('shows the Admin note and no switches for an Admin user', async ({ page }) => {
    await page.goto('/management/users/' + ADMIN_USER_ID + '/edit');

    await expect(page.locator('.neba-alert')).toContainText('Admins have every permission');
    await expect(page.getByRole('radio')).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Save changes' })).toHaveCount(0);
  });

  test('shows an error alert when saving fails', async ({ page }) => {
    await page.goto('/management/users/' + INVITED_USER_ID + '/edit');
    await page.waitForSelector('input[type="radio"]');

    // Set after the page loaded: the mock keys overrides by path, so a failure set earlier would also fail the GET.
    await page.request.post('http://localhost:5151/__mock/fail?path=/security/users/' + INVITED_USER_ID + '&status=403');

    await choose(page.getByRole('row', { name: /Delete Tournament(?! Artifacts)/ }), 'added');
    await page.getByRole('button', { name: 'Save changes' }).click();

    await expect(page.locator('.neba-alert')).toContainText('Unable to Save User');
    await expect(page).toHaveURL(new RegExp('/management/users/' + INVITED_USER_ID + '/edit$'));
  });
});

test.describe('Edit User page (own account)', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test('shows the switches read-only and no Save', async ({ page }) => {
    await page.request.post(
      '/__test/login?permissions=' + CALLER_PERMISSIONS + '&userId=' + INVITED_USER_ID,
    );

    await page.goto('/management/users/' + INVITED_USER_ID + '/edit');

    await expect(page.locator('.neba-alert')).toContainText("can't change your own permissions");
    await expect(page.getByRole('radio', { name: 'Removed' }).first()).toBeDisabled();
    await expect(page.getByRole('button', { name: 'Save changes' })).toHaveCount(0);
  });
});
