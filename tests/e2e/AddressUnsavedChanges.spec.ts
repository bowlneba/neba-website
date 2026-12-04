import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_ADDRESS_CONFLICT_BOWLER_ID, MOCK_CENTER_OPEN } from './mock-api/mock-api-server';

// Nothing here saves, so the mock's data never changes and the specs can share it.
const ADDRESSES_PAGE = '/management/bowlers/addresses';
const START = `${ADDRESSES_PAGE}?filter=unverified&bowler=${MOCK_ADDRESS_CONFLICT_BOWLER_ID}`;
const EDITED = '99 Unsaved Rd';

async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Bowlers.ViewAddresses,Bowlers.VerifyAddresses,'
    + 'BowlingCenters.ViewCenters,BowlingCenters.VerifyAddress');
}

const prompt = (page: Page) => page.locator('.neba-modal-backdrop').filter({ hasText: 'Discard unsaved changes?' });
const stay = (page: Page) => page.locator('.confirm-action-modal-cancel').click();
const leave = (page: Page) => page.locator('.confirm-action-modal-confirm').click();
const street = (page: Page, form = 'bowler') => page.locator(`#${form}-street`);
const row = (page: Page, name: RegExp) => page.getByRole('link', { name });

async function edit(page: Page, form = 'bowler', value = EDITED): Promise<void> {
  await expect(street(page, form)).toBeVisible();
  await street(page, form).fill(value);
  await street(page, form).press('Tab'); // fields bind on change
}

async function clickSidebar(page: Page, name: string): Promise<void> {
  if ((page.viewportSize()?.width ?? 0) <= 900) {
    await page.getByRole('button', { name: 'Open menu' }).click();
  }

  await page.getByRole('navigation', { name: 'Management' }).getByRole('link', { name, exact: true }).click();
}

test.describe('Unsaved bowler address', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
    await gotoInteractive(page, START);
    await edit(page);
  });

  test('a sidebar link asks first, Stay keeps the input, Leave goes', async ({ page }) => {
    await clickSidebar(page, 'Home');
    await expect(prompt(page)).toBeVisible();
    await stay(page);
    await expect(street(page)).toHaveValue(EDITED);
    expect(new URL(page.url()).pathname).toBe(ADDRESSES_PAGE);

    await clickSidebar(page, 'Home');
    await leave(page);
    await expect(page.getByRole('heading', { name: 'Home', level: 1 })).toBeVisible();
  });

  test('another bowler in the list asks first', async ({ page }) => {
    await row(page, /Filler, 02/).click();

    await expect(prompt(page)).toBeVisible();
    await stay(page);
    await expect(street(page)).toHaveValue(EDITED);
    expect(page.url()).toContain(MOCK_ADDRESS_CONFLICT_BOWLER_ID);
  });

  test('the guard is still on after the person has left once', async ({ page }) => {
    await row(page, /Filler, 02/).click();
    await leave(page);
    await expect(page.getByRole('heading', { name: /Filler, 02/, level: 2 })).toBeVisible();

    await edit(page);
    await row(page, /Filler, 03/).click();

    await expect(prompt(page)).toBeVisible();
  });

  test('a plain link out of the portal asks first', async ({ page }) => {
    await page.getByRole('link', { name: 'Back to BowlNEBA' }).click();

    await expect(prompt(page)).toBeVisible();
    await stay(page);
    await expect(street(page)).toHaveValue(EDITED);
  });

  test('paging and searching keep the form and do not ask', async ({ page }) => {
    await page.getByRole('link', { name: 'Next', exact: true }).click();
    await expect(page).toHaveURL(/page=2/);
    await expect(prompt(page)).toHaveCount(0);

    await page.getByRole('searchbox', { name: 'Search by name' }).fill('Filler');
    await expect(row(page, /Filler, 01/)).toBeVisible();
    await expect(prompt(page)).toHaveCount(0);
    await expect(street(page)).toHaveValue(EDITED);
  });

  test('reloading the tab asks first', async ({ page, browserName }) => {
    test.skip(browserName === 'webkit', 'WebKit does not raise beforeunload reliably under automation.');
    // Prove the page knows the form is dirty before relying on the browser's own prompt.
    await row(page, /Filler, 02/).click();
    await expect(prompt(page)).toBeVisible();
    await stay(page);

    const dialog = page.waitForEvent('dialog');
    void page.evaluate(() => { setTimeout(() => location.reload(), 0); });
    const asked = await dialog;

    expect(asked.type()).toBe('beforeunload');
    await asked.dismiss();
    await expect(street(page)).toHaveValue(EDITED);
  });
});

test('the browser Back button asks before it drops a bowler address', async ({ page }) => {
  await signIn(page);
  await gotoInteractive(page, START);
  await row(page, /Filler, 02/).click();
  await expect(page.getByRole('heading', { name: /Filler, 02/, level: 2 })).toBeVisible();
  await edit(page);

  await page.goBack();

  await expect(prompt(page)).toBeVisible();
  await stay(page);
  await expect(street(page)).toHaveValue(EDITED);
  await expect(page.getByRole('heading', { name: /Filler, 02/, level: 2 })).toBeVisible();
});

test('a sidebar link asks before it drops a center address', async ({ page }) => {
  await signIn(page);
  await gotoInteractive(page, `/management/bowling-centers/${MOCK_CENTER_OPEN}`);
  await page.getByRole('button', { name: 'Check address' }).click();
  await edit(page, 'center');

  await clickSidebar(page, 'Home');

  await expect(prompt(page)).toBeVisible();
  await stay(page);
  await expect(street(page, 'center')).toHaveValue(EDITED);
});
