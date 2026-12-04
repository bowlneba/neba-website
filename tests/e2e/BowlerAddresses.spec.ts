import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_ADDRESS_CONFLICT_BOWLER_ID, MOCK_ADDRESS_KEEP_BOWLER_ID, MOCK_ADDRESS_RESEND_BOWLER_ID,
  MOCK_ADDRESS_SAVE_BOWLER_ID, MOCK_LOOKUP_NO_MATCH, MOCK_LOOKUP_PARTIAL, MOCK_LOOKUP_UNAVAILABLE, perProjectBowlerId,
} from './mock-api/mock-api-server';

const MOCK_API = 'http://localhost:5151';
const ADDRESSES_PAGE = '/management/bowlers/addresses';

// Unsaved changes are in AddressUnsavedChanges.spec.ts, refused saves in AddressSaveRefusals.spec.ts, and Home's
// counts in ManagementPortalHome.spec.ts. A test here that saves writes only to its own project's bowler, and puts it
// back first so a retry or a reused mock server starts clean.
async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Bowlers.ViewAddresses,Bowlers.VerifyAddresses');
}

async function openFresh(page: Page, id: string): Promise<void> {
  await page.request.post(`${MOCK_API}/__mock/addresses/reset?id=${id}`);
  await openBowler(page, id);
}

const openBowler = (page: Page, id: string, filter = 'unverified') =>
  gotoInteractive(page, `${ADDRESSES_PAGE}?filter=${filter}&bowler=${id}`);

async function sentBody(page: Page, method: string, path: string) {
  const query = `method=${method}&path=${encodeURIComponent(path)}`;
  return (await page.request.get(`${MOCK_API}/__mock/last-request?${query}`)).json();
}

const heading = (page: Page) => page.locator('.panel-head h2');
const rows = (page: Page) => page.locator('a.list-row');
const filter = (page: Page) => page.getByRole('combobox', { name: 'Show' });
const lookUp = (page: Page) => page.getByRole('button', { name: 'Look up' }).click();
const save = (page: Page) => page.getByRole('button', { name: 'Save', exact: true }).click();

async function typeStreet(page: Page, value: string): Promise<void> {
  await page.locator('#bowler-street').fill(value);
  await page.locator('#bowler-street').press('Tab'); // fields bind on change
}

test.describe('Bowler addresses list', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
    await gotoInteractive(page, ADDRESSES_PAGE);
  });

  test('opens the first row and writes it to the address', async ({ page }) => {
    await expect(page).toHaveURL(/\?filter=unverified&bowler=/);
    await expect(rows(page).first()).toHaveAttribute('aria-current', 'true');
    await expect(heading(page)).toBeVisible();
  });

  test('another filter opens its own first row', async ({ page }) => {
    await expect(heading(page)).toBeVisible();

    await filter(page).selectOption('verified');

    await expect(page).toHaveURL(/filter=verified&bowler=/);
    await expect(heading(page)).toHaveText('Viewer, Val');
  });

  test('a search narrows the list and stays out of the address', async ({ page }) => {
    await expect(heading(page)).toBeVisible();

    await page.getByRole('searchbox', { name: 'Search by name' }).pressSequentially('Filler, 07');

    await expect(rows(page)).toHaveCount(1);
    expect(page.url()).not.toContain('Filler');
  });

  test('the pager keeps the filter', async ({ page }) => {
    await expect(heading(page)).toBeVisible();

    await page.getByRole('navigation', { name: 'Bowler pages' }).getByRole('link', { name: 'Next' }).click();

    await expect(page).toHaveURL(/filter=unverified&page=2/);
    await expect(page.getByRole('navigation', { name: 'Bowler pages' })).toContainText('26–');
  });
});

test.describe('Bowler address checking', () => {
  test.beforeEach(async ({ page }) => {
    await signIn(page);
  });

  test('saving a picked match sends its token and opens the next bowler', async ({ page }, testInfo) => {
    const id = perProjectBowlerId(MOCK_ADDRESS_SAVE_BOWLER_ID, testInfo.project.name);
    await openFresh(page, id);
    await expect(heading(page)).toHaveText(`Saver, Sam ${testInfo.project.name}`);

    await lookUp(page);
    await page.getByRole('radio').first().check();
    await save(page);

    await expect(heading(page)).not.toHaveText(`Saver, Sam ${testInfo.project.name}`);
    expect(page.url()).not.toContain(id);
    await expect(page.getByText('Discard unsaved changes?')).toBeHidden();
    const body = await sentBody(page, 'PUT', `/bowlers/${id}/address`);
    expect(body.address.matchToken).toBe('high:12 Main St');
  });

  test('keeping what was typed can mark the address as one that cannot be verified', async ({ page }, testInfo) => {
    const id = perProjectBowlerId(MOCK_ADDRESS_KEEP_BOWLER_ID, testInfo.project.name);
    await openFresh(page, id);

    await typeStreet(page, '7 Dirt Track');
    await lookUp(page);
    await page.getByRole('radio', { name: /Keep what I typed/ }).check();
    await page.getByRole('checkbox', { name: /can't be verified/ }).check();
    await save(page);

    await expect(heading(page)).not.toHaveText(`Keeper, Kim ${testInfo.project.name}`);
    const body = await sentBody(page, 'PUT', `/bowlers/${id}/address`);
    expect(body.address.typed.street).toBe('7 Dirt Track');
    expect(body.address.cannotBeVerified).toBe(true);
  });

  test('a failed send can be tried again', async ({ page }, testInfo) => {
    await openFresh(page, perProjectBowlerId(MOCK_ADDRESS_RESEND_BOWLER_ID, testInfo.project.name));
    await expect(page.getByText('Not sent to the software.')).toBeVisible();

    await page.getByRole('button', { name: 'Try again' }).click();

    await expect(page.getByText('Waiting to be sent to the software.')).toBeVisible();
  });

  for (const [word, text] of [
    [MOCK_LOOKUP_NO_MATCH, 'No matches. Check the spelling and look up again.'],
    [MOCK_LOOKUP_UNAVAILABLE, "Lookup isn't available right now."],
    [MOCK_LOOKUP_PARTIAL, "Only part of the address matched, so it can't be saved as verified."],
  ]) {
    test(`a lookup answering "${word}" says so and still lets the typed address be kept`, async ({ page }) => {
      await openBowler(page, MOCK_ADDRESS_CONFLICT_BOWLER_ID);

      await typeStreet(page, `1 ${word} Rd`);
      await lookUp(page);

      await expect(page.getByText(text)).toBeVisible();
      await expect(page.getByRole('radio', { name: /Keep what I typed/ })).toBeEnabled();
    });
  }

  test('choosing Canada lists its provinces', async ({ page }) => {
    await openBowler(page, MOCK_ADDRESS_CONFLICT_BOWLER_ID);

    await page.locator('#bowler-country').selectOption('CA');

    await expect(page.locator('#bowler-region option[value="ON"]')).toHaveText('Ontario');
  });

  test('a lookup with no street says so under the field and offers no matches', async ({ page }) => {
    await openBowler(page, MOCK_ADDRESS_CONFLICT_BOWLER_ID);

    await typeStreet(page, '');
    await lookUp(page);

    await expect(page.locator('#bowler-street-error')).toHaveText('Enter a street.');
    await expect(page.getByRole('radio')).toHaveCount(0);
  });

  test('Enter in a field looks up and does not save', async ({ page }) => {
    await openBowler(page, MOCK_ADDRESS_CONFLICT_BOWLER_ID);
    await expect(page.locator('#bowler-street')).toBeVisible();

    await page.locator('#bowler-street').press('Enter');

    await expect(page.getByRole('radio').first()).toBeVisible();
    await expect(page.getByText('Someone else changed this bowler first.')).toHaveCount(0);
  });

  test('picking a row moves focus to the bowler, and the page never scrolls sideways', async ({ page }) => {
    await openBowler(page, MOCK_ADDRESS_CONFLICT_BOWLER_ID);
    await expect(heading(page)).toBeVisible();

    await rows(page).filter({ hasText: 'Filler, 02' }).click();

    await expect(heading(page)).toHaveText('Filler, 02');
    await expect(heading(page)).toBeFocused();
    await expect(heading(page)).toBeInViewport();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBeLessThanOrEqual(0);
  });
});
