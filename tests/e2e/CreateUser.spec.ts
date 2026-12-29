import { test, expect, type Locator } from '@playwright/test';

import { gotoInteractive } from './blazor';
import { MOCK_CONFLICT_USER_EMAIL } from './mock-api/mock-api-server';
import { useMockLock } from './mock-lock';

// Users, CreateUser and EditUser share the mock's /security/users routes, which Users.spec.ts forces to fail.
useMockLock('users');

test.describe.configure({ mode: 'serial' });

// The radios are visually hidden; users click the labels, so the specs do too.
async function choose(row: Locator, state: 'added' | 'default' | 'removed'): Promise<void> {
  await row.locator('label[for$="-' + state + '"]').click();
}

test.describe('Create User page (unauthenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test('does not show the account menu', async ({ page }) => {
    await page.goto('/');
    await page.waitForSelector('h1');
    await expect(page.locator('.account-menu')).toHaveCount(0);
  });

  test('sends a visitor to the create page to login', async ({ page }) => {
    await page.goto('/management/users/new');
    await expect(page).toHaveURL(/\/account\/login\?ReturnUrl=/);
  });
});

test.describe('Create User page (authenticated)', () => {
  test.use({ viewport: { width: 1200, height: 800 } });

  test.beforeEach(async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,System.CreateUser');
  });

  test('opens from the Create user button on the Users list', async ({ page }) => {
    await gotoInteractive(page, '/management/users');

    await page.getByRole('link', { name: 'Create user' }).click();

    await expect(page).toHaveURL(/\/management\/users\/new$/);
    await page.waitForSelector('#email');
  });

  test('an old create address leads to the page in the portal', async ({ page }) => {
    await page.goto('/account/create-user');
    await expect(page).toHaveURL(/\/management\/users\/new$/);
  });

  test('shows a validation error when submitting with no email', async ({ page }) => {
    await gotoInteractive(page, '/management/users/new');

    await page.locator('button[type="submit"]').click();

    await expect(page.locator('.neba-card')).toContainText('Email is required.');
    await expect(page).toHaveURL(/\/management\/users\/new$/);
  });

  test('shows a validation error when submitting with no roles selected', async ({ page }) => {
    await gotoInteractive(page, '/management/users/new');

    await page.locator('#email').fill('new.staff@bowlneba.com');
    await page.locator('button[type="submit"]').click();

    await expect(page.locator('.neba-card')).toContainText('Select at least one role.');
    await expect(page).toHaveURL(/\/management\/users\/new$/);
  });

  test('creates the user and shows a success message', async ({ page }) => {
    await gotoInteractive(page, '/management/users/new');

    await page.locator('#email').fill('new.staff@bowlneba.com');
    await page.getByRole('checkbox', { name: 'Webmaster' }).check();

    await page.locator('button[type="submit"]').click();

    await expect(page.locator('.neba-alert-title')).toContainText('Invite Sent');
    await expect(page.locator('.neba-alert')).toContainText('new.staff@bowlneba.com');
    await expect(page).toHaveURL(/\/management\/users\/new$/);
  });

  test('sends the added and removed permissions chosen in the overrides section', async ({ page }) => {
    await page.request.post('/__test/login?permissions=System.GetUsers,System.CreateUser,Cache.Clear,Tournaments.DeleteTournament');

    await gotoInteractive(page, '/management/users/new');

    await page.locator('#email').fill('overrides.staff@bowlneba.com');
    await page.getByRole('checkbox', { name: 'Webmaster' }).check();

    await choose(page.getByRole('row', { name: /Clear Cache/ }), 'added');
    await choose(page.getByRole('row', { name: /Delete Tournament(?! Artifacts)/ }), 'removed');

    await page.locator('button[type="submit"]').click();
    await expect(page.locator('.neba-alert-title')).toContainText('Invite Sent');

    const sent = await (
      await page.request.get('http://localhost:5151/__mock/last-request?method=POST&path=/security/users')
    ).json();
    expect(sent.user.addedPermissions).toEqual(['Cache.Clear']);
    expect(sent.user.removedPermissions).toEqual(['Tournaments.DeleteTournament']);
  });

  test('shows an error alert and stays on the page when creation fails', async ({ page }) => {
    await gotoInteractive(page, '/management/users/new');

    await page.locator('#email').fill(MOCK_CONFLICT_USER_EMAIL);
    await page.getByRole('checkbox', { name: 'Manager' }).check();

    await page.locator('button[type="submit"]').click();

    await expect(page.locator('.neba-alert-title')).toContainText('Unable to Create User');
    await expect(page).toHaveURL(/\/management\/users\/new$/);
  });
});
