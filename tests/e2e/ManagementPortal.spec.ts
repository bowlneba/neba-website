import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_ADDRESS_PORTAL_BOWLER_ID, MOCK_ADDRESS_VIEW_BOWLER_ID, MOCK_CENTER_OPEN, perProjectBowlerId } from './mock-api/mock-api-server';

// Home's lines and counts are asserted in ManagementPortalHome.spec.ts, which holds the counts lock.
const ADDRESSES = 'Bowlers.ViewAddresses';
const VERIFY = 'Bowlers.VerifyAddresses';
const CENTERS = 'BowlingCenters.ViewCenters';
const TAX = 'Tax.ViewReadiness';
const MEMBERSHIPS = 'Memberships.View';
const ADDRESSES_PAGE = '/management/bowlers/addresses';
const CENTERS_PAGE = '/management/bowling-centers';
const TAX_PAGE = '/management/tax/earnings';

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
      await signIn(page, ADDRESSES);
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
      await signIn(page, CENTERS);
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
    await page.goto(ADDRESSES_PAGE);

    await expect(page).toHaveURL('/account/login?ReturnUrl=%2Fmanagement%2Fbowlers%2Faddresses');
    await page.getByRole('link', { name: 'Cancel' }).click();
    await expect(page).toHaveURL('/');
  });

  test('Back to BowlNEBA returns to the public site', async ({ page }) => {
    await signIn(page, ADDRESSES);
    await page.goto('/management');

    await page.getByRole('link', { name: 'Back to BowlNEBA' }).click();

    await expect(page).toHaveURL('/');
    await expect(page.locator('.neba-navbar')).toBeAttached();
  });

  test('the browser Back button does not bring the portal back after sign-out', async ({ page }) => {
    await signIn(page, ADDRESSES);
    await page.goto('/management');
    await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
    await page.goto('/about');
    await page.context().clearCookies();

    await page.goBack();

    await expect(page).toHaveURL('/account/login?ReturnUrl=%2Fmanagement');
  });
});

// The centers page does not rewrite its own address, so the address assertion holds.
test('the skip link moves focus to the main content and stays on the page', async ({ page }) => {
  await signIn(page, CENTERS);
  await gotoInteractive(page, CENTERS_PAGE);

  await page.locator('a.skip-link').focus();
  await page.keyboard.press('Enter');

  await expect(page.locator('#main-content')).toBeFocused();
  await expect(page).toHaveURL(CENTERS_PAGE);
});

test.describe('Management Portal access', () => {
  test('someone with one module sees that module only', async ({ page }) => {
    await signIn(page, ADDRESSES);
    await gotoInteractive(page, '/management');

    await showMenu(page);
    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Addresses/]);
    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Bowlers']);
    await expect(menu(page).locator('hr')).toHaveCount(0);
  });

  test('someone with both modules sees both, the second below a line with no heading', async ({ page }) => {
    await signIn(page, ADDRESSES, CENTERS);
    await gotoInteractive(page, '/management');

    await showMenu(page);
    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Addresses/, /Bowling Centers/]);
    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Bowlers']);
    await expect(menu(page).locator('hr')).toHaveCount(1);
  });

  test('someone with Earnings sees it under Tax Reporting and can open it', async ({ page }) => {
    await signIn(page, TAX);
    await gotoInteractive(page, '/management');

    await showMenu(page);
    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Earnings/, /Pay/, /1099 Filing/]);
    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Tax Reporting']);
    await menu(page).getByRole('link', { name: 'Earnings' }).click();

    await expect(page).toHaveURL(TAX_PAGE);
    await expect(page.getByRole('heading', { name: 'Earnings', level: 1 })).toBeVisible();
  });

  test('Membership comes under Bowlers, after Addresses and before Bowling Centers', async ({ page }) => {
    await signIn(page, ADDRESSES, MEMBERSHIPS, CENTERS);
    await gotoInteractive(page, '/management');

    await showMenu(page);
    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Addresses/, /Membership/, /Bowling Centers/]);
    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Bowlers']);
  });

  test('Tax Reporting comes after Bowling Centers', async ({ page }) => {
    await signIn(page, ADDRESSES, CENTERS, TAX);
    await gotoInteractive(page, '/management');

    await showMenu(page);
    await expect(menu(page).getByRole('link')).toHaveText([/Home/, /Addresses/, /Bowling Centers/, /Earnings/, /Pay/, /1099 Filing/]);
    await expect(menu(page).getByRole('heading', { level: 2 })).toHaveText(['Bowlers', 'Tax Reporting']);
  });

  for (const address of ['/management', ADDRESSES_PAGE, `${CENTERS_PAGE}/${MOCK_CENTER_OPEN}`, TAX_PAGE, '/management/nothing-here']) {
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
    await signIn(page, ADDRESSES);

    await page.goto('/management');
    await expect(page.locator('meta[name="robots"]')).toHaveAttribute('content', 'noindex, nofollow');
    await page.goto('/');
    await expect(page.locator('meta[name="robots"]')).toHaveCount(0);
  });

  for (const address of [CENTERS_PAGE, TAX_PAGE, '/management/bowlers', '/management/nothing-here']) {
    test(`someone with another module is refused at ${address} and keeps their menu`, async ({ page }) => {
      await signIn(page, ADDRESSES);

      const response = await page.goto(address);

      expect(response?.status()).toBe(403);
      await expectNoAccess(page, address);
      await expect(page.getByRole('link', { name: 'Go to Management home' })).toBeVisible();
    });
  }

  test('a link inside the portal to a refused page shows the no-access page', async ({ page }) => {
    await signIn(page, ADDRESSES, CENTERS);
    await gotoInteractive(page, '/management');
    await signIn(page, ADDRESSES);

    await showMenu(page);
    await menu(page).getByRole('link', { name: 'Bowling Centers' }).click();

    await expectNoAccess(page, CENTERS_PAGE);
    await showMenu(page);
    await expect(menu(page).getByRole('link', { name: 'Bowling Centers' })).toHaveCount(0);
  });

  test('a person who may view but not verify a bowler sees the data and no action', async ({ page }) => {
    await signIn(page, ADDRESSES);
    await gotoInteractive(page, `${ADDRESSES_PAGE}?filter=all&bowler=${MOCK_ADDRESS_VIEW_BOWLER_ID}`);

    await expect(page.getByRole('heading', { name: 'Viewer, Val', level: 2 })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Look up' })).toHaveCount(0);
  });

  test('a person who may view but not verify a center sees the data and no action', async ({ page }) => {
    await signIn(page, CENTERS);
    await gotoInteractive(page, `${CENTERS_PAGE}/${MOCK_CENTER_OPEN}`);

    await expect(page.getByRole('heading', { name: 'Birchwood Lanes', level: 1 })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Check address' })).toHaveCount(0);
  });

  test('a blocked action can be reached, says why, and works once nothing blocks it', async ({ page }, testInfo) => {
    const id = perProjectBowlerId(MOCK_ADDRESS_PORTAL_BOWLER_ID, testInfo.project.name);
    await page.request.post(`http://localhost:5151/__mock/addresses/reset?id=${id}`);
    await signIn(page, ADDRESSES, VERIFY);
    await gotoInteractive(page, `${ADDRESSES_PAGE}?filter=unverified&bowler=${id}`);
    await page.getByRole('button', { name: 'Look up' }).click();
    const save = page.getByRole('button', { name: 'Save', exact: true });

    await save.focus();
    await expect(save).toBeFocused();
    await expect(save).toHaveAccessibleDescription('Choose a match, or keep what you typed.');
    await page.keyboard.press('Enter');
    await expect(page.getByText('Address saved')).toHaveCount(0);

    await page.getByRole('radio').first().check();
    await expect(save).not.toHaveAttribute('aria-disabled', 'true');
    await save.click();
    await expect(page.getByText('Address saved', { exact: true })).toBeVisible();
  });
});

test.describe('Management Portal drawer', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test.beforeEach(async ({ page }) => {
    await signIn(page, ADDRESSES, CENTERS);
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
    await menu(page).getByRole('link', { name: 'Bowling Centers' }).click();

    await expect(page.getByRole('heading', { name: 'Bowling Centers', level: 1 })).toBeVisible();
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
