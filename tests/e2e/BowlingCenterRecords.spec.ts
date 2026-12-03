import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { useMockLock } from './mock-lock';
import {
  MOCK_CENTER_CLOSED, MOCK_CENTER_CONFLICT, MOCK_CENTER_OPEN, MOCK_CENTER_SAVE, MOCK_LOOKUP_PARTIAL,
  MOCK_LOOKUP_UNAVAILABLE, perProjectCertificationNumber,
} from './mock-api/mock-api-server';

const MOCK_API = 'http://localhost:5151';
const CENTERS_PAGE = '/management/bowling-centers';
const CENTERS_LIST_PATH = '/bowling-centers/records';

// One test here makes the list fail for every caller of the mock.
useMockLock('bowling-center-records');

// The sidebar prompt is in AddressUnsavedChanges.spec.ts and the refused save in AddressSaveRefusals.spec.ts. The test
// here that saves writes only to its own project's center, and puts it back first.
async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=BowlingCenters.ViewCenters,BowlingCenters.VerifyAddress');
}

const heading = (page: Page) => page.getByRole('heading', { level: 1 });
const checkAddress = (page: Page) => page.getByRole('button', { name: 'Check address' }).click();
const lookUp = (page: Page) => page.getByRole('button', { name: 'Look up' }).click();
const isPhone = (page: Page) => (page.viewportSize()?.width ?? 0) < 768;

const openRecord = (page: Page, number: string) => gotoInteractive(page, `${CENTERS_PAGE}/${number}`);

async function typeStreet(page: Page, value: string): Promise<void> {
  await page.locator('#center-street').fill(value);
  await page.locator('#center-street').press('Tab'); // fields bind on change
}

test.describe('Bowling center grid', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
    await gotoInteractive(page, CENTERS_PAGE);
    await expect(page.getByRole('link', { name: 'Birchwood Lanes' })).toBeVisible();
  });

  test('a name opens its record, and the back link returns', async ({ page }) => {
    await page.getByRole('link', { name: 'Birchwood Lanes' }).click();
    await expect(heading(page)).toHaveText('Birchwood Lanes');

    await page.getByRole('link', { name: 'Back to Bowling Centers' }).click();

    await expect(heading(page)).toHaveText('Bowling Centers');
    await expect(page.getByRole('link', { name: 'Birchwood Lanes' })).toBeVisible();
  });

  test('a search narrows the grid and stays out of the address', async ({ page }) => {
    await page.getByRole('searchbox', { name: 'Search by name' }).pressSequentially('Harbor');

    await expect(page.locator('tbody tr')).toHaveCount(1);
    expect(page.url()).not.toContain('Harbor');
  });

  test('the page number is in the address', async ({ page }) => {
    await page.getByRole('navigation', { name: 'Bowling center pages' }).getByRole('link', { name: 'Next' }).click();

    await expect(page).toHaveURL(/\?page=2/);
    await expect(page.getByRole('navigation', { name: 'Bowling center pages' })).toContainText('Page 2 of 2');
  });

  test('on a phone the name has room, a closed center is tagged, and a tapped row shows its status', async ({ page }) => {
    test.skip(!isPhone(page), 'phone layout only'); // NOSONAR: skips only off a phone
    const closed = page.locator('tbody tr').filter({ hasText: 'Harbor Bowl' });

    await expect(closed.locator('.centers-tag')).toBeVisible();
    expect((await closed.locator('td').first().boundingBox())!.width).toBeGreaterThan(120);
    await expect(closed.locator('td').nth(3)).toBeHidden();

    await closed.locator('td').nth(1).click();

    await expect(closed.locator('td').nth(3)).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
  });
});

test.describe('Bowling center grid failure', () => {
  test.afterEach(async ({ page }) => {
    await page.request.post(`${MOCK_API}/__mock/reset?path=${encodeURIComponent(CENTERS_LIST_PATH)}`);
  });

  test('a list that fails says so, and Try again loads it', async ({ page }) => {
    await signIn(page);
    await page.request.post(`${MOCK_API}/__mock/fail?path=${encodeURIComponent(CENTERS_LIST_PATH)}&status=400`);
    await gotoInteractive(page, CENTERS_PAGE);
    await expect(page.getByRole('alert')).toContainText('Bowling centers could not be loaded');

    await page.request.post(`${MOCK_API}/__mock/reset?path=${encodeURIComponent(CENTERS_LIST_PATH)}`);
    await page.getByRole('button', { name: 'Try again' }).click();

    await expect(page.getByRole('link', { name: 'Birchwood Lanes' })).toBeVisible();
  });
});

test.describe('Bowling center record', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
  });

  test('a checked address is saved and shown', async ({ page }, testInfo) => {
    const number = perProjectCertificationNumber(MOCK_CENTER_SAVE, testInfo.project.name);
    await page.request.post(`${MOCK_API}/__mock/addresses/reset?id=${number}`);
    await openRecord(page, number);

    await checkAddress(page);
    await typeStreet(page, '77 New Alley');
    await lookUp(page);
    await page.getByRole('radio').first().check();
    await page.getByRole('button', { name: 'Save', exact: true }).click();

    await expect(page.locator('.record-address')).toContainText('77 New Alley');
    await expect(page.getByText('Discard unsaved changes?')).toBeHidden();
    const query = `method=PUT&path=${encodeURIComponent(`/bowling-centers/${number}/address`)}`;
    const body = await (await page.request.get(`${MOCK_API}/__mock/last-request?${query}`)).json();
    expect(body.address.matchToken).toBe('high:77 New Alley');
  });

  for (const [word, text] of [
    [MOCK_LOOKUP_PARTIAL, 'A center needs a full match.'],
    [MOCK_LOOKUP_UNAVAILABLE, "Lookup isn't available right now."],
  ]) {
    test(`a lookup answering "${word}" cannot be saved`, async ({ page }) => {
      await openRecord(page, MOCK_CENTER_OPEN);
      await checkAddress(page);

      await typeStreet(page, `1 ${word} Rd`);
      await lookUp(page);

      await expect(page.getByText(text).first()).toBeVisible();
      await expect(page.getByRole('button', { name: 'Save', exact: true })).toHaveAttribute('aria-disabled', 'true');
    });
  }

  test('a lookup with no street says so under the field and offers no matches', async ({ page }) => {
    await openRecord(page, MOCK_CENTER_OPEN);
    await checkAddress(page);

    await typeStreet(page, '');
    await lookUp(page);

    await expect(page.locator('#center-street-error')).toHaveText('Enter a street.');
    await expect(page.getByRole('radio')).toHaveCount(0);
  });

  test('a conflict reloads the record and closes the matches', async ({ page }) => {
    await openRecord(page, MOCK_CENTER_CONFLICT);
    await checkAddress(page);
    await lookUp(page);
    await page.getByRole('radio').first().check();

    await page.getByRole('button', { name: 'Save', exact: true }).click();

    await expect(page.getByText('Someone else saved this center first.')).toBeVisible();
    await expect(page.getByRole('radio')).toHaveCount(0);
  });

  test('Cancel with changes asks before it closes the form', async ({ page }) => {
    await openRecord(page, MOCK_CENTER_CLOSED);
    await checkAddress(page);
    await typeStreet(page, '5 Changed Mind Way');

    await page.getByRole('button', { name: 'Cancel', exact: true }).click();
    await page.getByRole('button', { name: 'Discard' }).click();

    await expect(page.locator('#center-street')).toHaveCount(0);
    await expect(page.locator('.record-address')).toContainText('40 Lane Ave');
  });

  test('the back link asks before it drops a changed address', async ({ page }) => {
    await openRecord(page, MOCK_CENTER_CLOSED);
    await checkAddress(page);
    await typeStreet(page, '5 Changed Mind Way');

    await page.getByRole('link', { name: 'Back to Bowling Centers' }).click();
    await page.locator('.neba-modal-backdrop').filter({ hasText: 'Discard unsaved changes?' })
      .locator('.confirm-action-modal-confirm').click();

    await expect(heading(page)).toHaveText('Bowling Centers');
    await expect(page.getByRole('link', { name: 'Birchwood Lanes' })).toBeVisible();
  });

  test('an unknown center is reported as not found', async ({ page }) => {
    await page.goto(`${CENTERS_PAGE}/99999`);

    await expect(page.getByText('Bowling center not found.')).toBeVisible();
  });
});
