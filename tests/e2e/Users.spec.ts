import { test, expect } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { useMockLock } from './mock-lock';

useMockLock('users');

test.describe.configure({ mode: 'serial' });

test.describe('Users page (unauthenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('sends the visitor to login', async ({ page }) => {
    await page.goto('/management/users');
    await expect(page).toHaveURL('/account/login?ReturnUrl=%2Fmanagement%2Fusers');
  });
});

test.describe('Users page (GetUsers only, no ResetUserPassword)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers');
  });

  test('shows the user list but hides the Reset Password button', async ({ page }) => {
    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    await expect(page.locator('.neba-table')).toContainText('webmaster@bowlneba.com');
    await expect(page.getByRole('button', { name: 'Reset Password' })).toHaveCount(0);
  });
});

test.describe('Users page (ResetUserPassword only, no GetUsers)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.ResetUserPassword');
  });

  test('refuses the page', async ({ page }) => {
    const response = await page.goto('/management/users');

    expect(response?.status()).toBe(403);
    await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  });
});

test.describe('Users page (authenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,System.ResetUserPassword');
  });

  // A failed assertion earlier in a test can abort it before its own /__mock/reset call runs,
  // leaving an override in place and breaking a later test — resetting here runs regardless of outcome.
  test.afterEach(async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/reset?path=/security/password/reset');
    await page.request.post('http://localhost:5151/__mock/reset?path=/security/users');
  });

  test('opens from the portal menu under System', async ({ page }) => {
    await page.goto('/management');
    const menu = page.getByRole('navigation', { name: 'Management' });

    await expect(menu.getByRole('heading', { level: 2 })).toHaveText(['System']);
    await menu.getByRole('link', { name: 'Users' }).click();

    await expect(page).toHaveURL(/\/management\/users$/);
    await expect(page.locator('.neba-table')).toContainText('webmaster@bowlneba.com');
    await expect(page.getByRole('link', { name: 'Create user' })).toHaveCount(0);
  });

  test('an old list address leads to the page in the portal', async ({ page }) => {
    await page.goto('/account/users');
    await expect(page).toHaveURL(/\/management\/users$/);
  });

  test('shows an error alert and stays on the page when loading the user list fails', async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/fail?path=/security/users&status=422');

    await page.goto('/management/users');
    await page.waitForSelector('.neba-alert');

    await expect(page.locator('.neba-alert')).toContainText('Error Loading Users');
    await expect(page).toHaveURL(/\/management\/users$/);
    await expect(page.locator('.neba-table')).toHaveCount(0);
  });

  test('lists users with their roles and status', async ({ page }) => {
    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    const rows = page.locator('.neba-table tbody tr');
    await expect(rows).toHaveCount(3);
    await expect(rows.nth(0)).toContainText('webmaster@bowlneba.com');
    await expect(rows.nth(0)).toContainText('Webmaster');
    await expect(rows.nth(0)).toContainText('Active');
    await expect(rows.nth(1)).toContainText('invited.staff@bowlneba.com');
    await expect(rows.nth(1)).toContainText('Invite Pending');
  });

  test('searches the user list by email', async ({ page }) => {
    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    await page.getByRole('searchbox', { name: 'Search by email or role' }).fill('invited');

    const rows = page.locator('.neba-table tbody tr');
    await expect(rows).toHaveCount(1);
    await expect(rows.nth(0)).toContainText('invited.staff@bowlneba.com');
  });

  test('searches the user list by role', async ({ page }) => {
    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    await page.getByRole('searchbox', { name: 'Search by email or role' }).fill('journalist');

    const rows = page.locator('.neba-table tbody tr');
    await expect(rows).toHaveCount(1);
    await expect(rows.nth(0)).toContainText('invited.staff@bowlneba.com');
  });

  test('shows a no-matches message when the search matches nothing', async ({ page }) => {
    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    await page.getByRole('searchbox', { name: 'Search by email or role' }).fill('nobody-matches-this');

    await expect(page.locator('.neba-table tbody tr')).toHaveCount(1);
    await expect(page.locator('.neba-table tbody')).toContainText('No users match "nobody-matches-this"');
  });

  test('shows only invitations that were not accepted, and keeps that in the address', async ({ page }) => {
    await gotoInteractive(page, '/management/users');

    await page.getByRole('combobox', { name: 'Show' }).selectOption('invited');

    await expect(page).toHaveURL(/\/management\/users\?status=invited$/);
    const rows = page.locator('.neba-table tbody tr');
    await expect(rows).toHaveCount(1);
    await expect(rows.nth(0)).toContainText('invited.staff@bowlneba.com');
  });

  test('resets a user password after confirming', async ({ page }) => {
    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    await page.locator('.neba-table tbody tr').nth(0).getByRole('button', { name: 'Reset Password' }).click();
    await expect(page.locator('text=Send "webmaster@bowlneba.com" a link to set a new password?')).toBeVisible();

    await page.locator('.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-toast')).toContainText('Password Reset Sent');
  });

  test('cancelling the confirmation does not reset the password', async ({ page }) => {
    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    await page.locator('.neba-table tbody tr').nth(0).getByRole('button', { name: 'Reset Password' }).click();
    await page.locator('.confirm-action-modal-cancel').click();

    await expect(page.locator('text=Send "webmaster@bowlneba.com"')).toHaveCount(0);
  });

  test('shows an error toast when the reset request fails', async ({ page }) => {
    await page.request.post('http://localhost:5151/__mock/fail?path=/security/password/reset&status=404');

    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    await page.locator('.neba-table tbody tr').nth(0).getByRole('button', { name: 'Reset Password' }).click();
    await page.locator('.confirm-action-modal-confirm').click();

    await expect(page.locator('.neba-toast')).toContainText('Reset Password Failed');
  });
});

test.describe('Users page (EditUser)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('shows an edit link per non-Admin user and none on an Admin row', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,System.EditUser');

    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    await expect(page.getByRole('link', { name: 'Edit webmaster@bowlneba.com' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Edit invited.staff@bowlneba.com' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Edit admin@bowlneba.com' })).toHaveCount(0);
  });

  test('hides the edit links without the EditUser permission', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers');

    await page.goto('/management/users');
    await page.waitForSelector('.neba-table');

    await expect(page.getByRole('link', { name: /^Edit / })).toHaveCount(0);
  });
});

test.describe('Users page (phone)', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test('shows the whole email, and opens a row to its actions', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,System.EditUser,System.ResetUserPassword');
    await gotoInteractive(page, '/management/users');

    const row = page.locator('.neba-table tbody tr').nth(1);
    const email = row.locator('td').nth(0);
    await expect(email).toHaveText('invited.staff@bowlneba.com');
    expect((await email.boundingBox())?.width).toBeGreaterThan(120);

    await email.click();

    await expect(row.getByRole('link', { name: 'Edit invited.staff@bowlneba.com' })).toBeVisible();
    await expect(row.getByRole('button', { name: 'Reset Password' })).toBeVisible();
  });
});
