import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';

// The two sample modules, which exist in Development only, stand in for real ones until #303.
const PEOPLE = 'System.GetUsers';
const TAX = 'BackgroundJobs.ViewDashboard';

async function signIn(page: Page, ...permissions: string[]): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions.join(',')}`);
}

const menu = (page: Page) => page.getByRole('navigation', { name: 'Management' });
const isDrawer = (page: Page) => (page.viewportSize()?.width ?? 0) <= 900;

async function showMenu(page: Page): Promise<void> {
  if (isDrawer(page)) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }
}

async function expectNoAccess(page: Page, address: string): Promise<void> {
  await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  await expect(page.getByRole('link', { name: 'website@bowlneba.com' })).toBeVisible();
  expect(new URL(page.url()).pathname).toBe(address);
}

test.describe('Management Portal entry', () => {
  test.describe('on a wide screen', () => {
    test.use({ viewport: { width: 1200, height: 800 } });

    test('the account menu links to the portal for someone with a module', async ({ page }) => {
      await signIn(page, PEOPLE);
      await page.goto('/');

      await page.getByRole('button', { name: 'Account menu' }).hover();
      await page.locator('.account-dropdown').getByRole('link', { name: 'Management' }).click();

      await expect(page).toHaveURL('/management');
      await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
      await expect(menu(page)).toBeVisible();
    });

    test('there is no link for someone with no module', async ({ page }) => {
      await signIn(page, 'News.CreateArticle');
      await page.goto('/');
      await page.waitForSelector('.account-menu');

      await expect(page.locator('a[href="/management"]')).toHaveCount(0);
    });
  });

  test.describe('on a phone', () => {
    test.use({ viewport: { width: 390, height: 844 } });

    test('the navigation menu links to the portal for someone with a module', async ({ page }) => {
      await signIn(page, PEOPLE);
      await gotoInteractive(page, '/about');

      await page.getByRole('button', { name: 'Toggle navigation menu' }).click();
      await page.locator('.neba-nav-menu').getByRole('link', { name: 'Management' }).click();

      await expect(page).toHaveURL('/management');
      await expect(page.getByRole('button', { name: 'Open menu' })).toBeVisible();
      await expect(page.getByRole('button', { name: 'Account menu' })).toBeVisible();
    });

    test('there is no link for someone with no module', async ({ page }) => {
      await signIn(page, 'News.CreateArticle');
      await gotoInteractive(page, '/about');

      await page.getByRole('button', { name: 'Toggle navigation menu' }).click();

      await expect(page.locator('a[href="/management"]')).toHaveCount(0);
    });
  });

  test('a signed-out person goes to login, and Cancel there leaves for the public home page', async ({ page }) => {
    await page.goto('/management/samples/people');

    await expect(page).toHaveURL('/account/login?ReturnUrl=%2Fmanagement%2Fsamples%2Fpeople');
    await page.getByRole('link', { name: 'Cancel' }).click();
    await expect(page).toHaveURL('/');
  });

  test('Back to BowlNEBA returns to the public site', async ({ page }) => {
    await signIn(page, PEOPLE);
    await page.goto('/management');

    await page.getByRole('link', { name: 'Back to BowlNEBA' }).click();

    await expect(page).toHaveURL('/');
    await expect(page.locator('.neba-navbar')).toBeAttached();
  });

  test('the browser Back button does not bring the portal back after sign-out', async ({ page }) => {
    await signIn(page, PEOPLE);
    await page.goto('/management');
    await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
    await page.goto('/about');
    await page.context().clearCookies();

    await page.goBack();

    await expect(page).toHaveURL('/account/login?ReturnUrl=%2Fmanagement');
  });
});

test('the skip link moves focus to the main content and stays on the page', async ({ page }) => {
  await signIn(page, PEOPLE);
  await gotoInteractive(page, '/management/samples/people');

  await page.locator('a.skip-link').focus();
  await page.keyboard.press('Enter');

  await expect(page.locator('#main-content')).toBeFocused();
  await expect(page).toHaveURL('/management/samples/people');
});

test.describe('Management Portal access', () => {
  test('someone with one module sees that module only', async ({ page }) => {
    await signIn(page, PEOPLE);
    await gotoInteractive(page, '/management');

    await expect(page.getByRole('link', { name: /3\s*sample people need verification/ })).toBeVisible();
    await expect(page.getByText('sample thing keeps')).toHaveCount(0);
    await showMenu(page);
    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Sample people/]);
  });

  test('someone with both modules sees both, and Home opens the filtered list', async ({ page }) => {
    await signIn(page, PEOPLE, TAX);
    await gotoInteractive(page, '/management');

    await expect(page.getByRole('link', { name: /1\s*sample thing keeps the year from being ready/ })).toBeVisible();
    await expect(page.getByText('sample matches failed')).toHaveCount(0);
    await page.getByRole('link', { name: /sample people need verification/ }).click();

    await expect(page).toHaveURL('/management/samples/people?status=unverified');
    await expect(page.locator('table tbody tr')).toHaveCount(3);
  });

  for (const address of ['/management', '/management/samples/people', '/management/nothing-here']) {
    test(`someone with no module is refused at ${address}`, async ({ page }) => {
      await signIn(page, 'News.CreateArticle');

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      expect(response?.headers()['cache-control']).toBe('no-store');
      expect(response?.headers()['x-robots-tag']).toBe('noindex, nofollow');
      await expectNoAccess(page, address);
      await expect(page.getByRole('link', { name: 'Go to Management home' })).toHaveCount(0);
    });
  }

  test('the no-access page keeps its title once its interactive parts have started', async ({ page }) => {
    await signIn(page, 'News.CreateArticle');

    await gotoInteractive(page, '/management/nothing-here');

    await expect(page).toHaveTitle('No Access - BowlNEBA');
  });

  test('only portal pages ask search engines to stay away', async ({ page }) => {
    await signIn(page, PEOPLE);

    await page.goto('/management');
    await expect(page.locator('meta[name="robots"]')).toHaveAttribute('content', 'noindex, nofollow');
    await page.goto('/');
    await expect(page.locator('meta[name="robots"]')).toHaveCount(0);
  });

  for (const address of ['/management/samples/tax', '/management/nothing-here']) {
    test(`someone with another module is refused at ${address} and keeps their menu`, async ({ page }) => {
      await signIn(page, PEOPLE);

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      await expectNoAccess(page, address);
      await expect(page.getByRole('link', { name: 'Go to Management home' })).toBeVisible();
    });
  }

  test('a link inside the portal to a refused page shows the no-access page', async ({ page }) => {
    await signIn(page, PEOPLE, TAX);
    await gotoInteractive(page, '/management/samples/people');
    await signIn(page, PEOPLE);

    await showMenu(page);
    await menu(page).getByRole('link', { name: 'Sample tax' }).click();

    await expectNoAccess(page, '/management/samples/tax');
    await showMenu(page);
    await expect(menu(page).getByRole('link', { name: 'Sample tax' })).toHaveCount(0);
  });

  test('a person who may view but not act sees the data and no action', async ({ page }) => {
    await signIn(page, TAX);
    await page.goto('/management/samples/tax');

    await expect(page.getByText('The sample year is open.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Mark the year complete' })).toHaveCount(0);
  });

  test('a blocked action can be reached, says why, and works once nothing blocks it', async ({ page }) => {
    await signIn(page, TAX, 'Cache.Clear');
    await gotoInteractive(page, '/management/samples/tax');
    const action = page.getByRole('button', { name: 'Mark the year complete' });

    await action.focus();
    await expect(action).toBeFocused();
    await expect(action).toHaveAccessibleDescription('The sample payouts are not settled.');
    await page.keyboard.press('Enter');
    await expect(page.getByText('The sample year is open.')).toBeVisible();

    await page.getByRole('button', { name: 'Settle the payouts' }).click();
    await expect(action).not.toHaveAttribute('aria-disabled', 'true');
    await action.click();
    await expect(page.getByText('The sample year is complete.')).toBeVisible();
  });
});

test.describe('Management Portal drawer', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test.beforeEach(async ({ page }) => {
    await signIn(page, PEOPLE, TAX);
    await gotoInteractive(page, '/management');
  });

  test('keyboard: opens, holds focus, and gives it back on Escape', async ({ page }) => {
    const button = page.getByRole('button', { name: 'Open menu' });

    await button.focus();
    await page.keyboard.press('Enter');
    await expect(menu(page).getByRole('link', { name: 'Home' })).toBeFocused();
    await expect(page.locator('main')).toHaveAttribute('inert', '');

    await page.keyboard.press('Escape');
    await expect(button).toBeFocused();
    await expect(page.locator('main')).not.toHaveAttribute('inert');
  });

  test('closes after choosing a page', async ({ page }) => {
    await page.getByRole('button', { name: 'Open menu' }).click();
    await menu(page).getByRole('link', { name: 'Sample people' }).click();

    await expect(page.getByRole('heading', { name: 'Sample people', level: 1 })).toBeVisible();
    await expect(page.locator('#management-menu')).not.toBeInViewport();
    await expect(page.locator('main')).not.toHaveAttribute('inert');
  });

  test('closes on the backdrop', async ({ page }) => {
    await page.getByRole('button', { name: 'Open menu' }).click();
    await page.locator('.portal-backdrop').click({ position: { x: 380, y: 400 } });

    await expect(page.locator('#management-menu')).not.toBeInViewport();
  });

  test('closes on its own button and gives focus back', async ({ page }) => {
    await page.getByRole('button', { name: 'Open menu' }).click();

    await page.getByRole('button', { name: 'Close menu' }).click();

    await expect(page.locator('#management-menu')).not.toBeInViewport();
    await expect(page.getByRole('button', { name: 'Open menu' })).toBeFocused();
  });
});
