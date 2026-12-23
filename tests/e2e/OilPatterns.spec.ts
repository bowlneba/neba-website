import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { useMockLock } from './mock-lock';

// One test here fails the pattern list, which the Lane Pattern spec reads too.
useMockLock('oil-patterns');

const VIEW = 'OilPatterns.View';
const EDIT = 'OilPatterns.Edit';
const DELETE = 'OilPatterns.Delete';
const CREATE = 'OilPatterns.Create';
const LIST = '/management/oil-patterns';
const USED = `${LIST}/01JX0000000000000000000201`;
const UNUSED = `${LIST}/01JX0000000000000000000202`;
const TAKEN = `${LIST}/01JX0000000000000000000203`;
const FAIL_LIST = 'http://localhost:5151/__mock/fail?path=/oil-patterns&status=400';
const RESET_LIST = 'http://localhost:5151/__mock/reset?path=/oil-patterns';

async function signIn(page: Page, ...permissions: string[]): Promise<void> {
  await page.request.post(`/__test/login?permissions=${permissions.join(',')}`);
}

const names = (page: Page) => page.locator('.patterns-table tbody tr td:first-child a');
const isPhone = (page: Page) => (page.viewportSize()?.width ?? 0) <= 767;

test.describe('Oil Patterns list', () => {
  test('lists patterns and keeps search, filters and sort after a reload', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, LIST);
    await expect(names(page)).toHaveText(['Badger', 'Cheetah', 'Typhoon']);

    await page.getByRole('button', { name: 'Distance' }).click();
    await expect(names(page)).toHaveText(['Cheetah', 'Typhoon', 'Badger']);

    await page.getByRole('slider', { name: 'Maximum distance' }).fill('45');
    await expect(page).toHaveURL(/maxLength=45/);
    await page.getByRole('searchbox', { name: 'Search by name' }).fill('h');
    await expect(page).toHaveURL(/search=h/);
    await expect(names(page)).toHaveText(['Cheetah', 'Typhoon']);

    await page.reload();

    await expect(names(page)).toHaveText(['Cheetah', 'Typhoon']);
    await expect(page.getByRole('searchbox', { name: 'Search by name' })).toHaveValue('h');
    await expect(page.getByRole('slider', { name: 'Maximum distance' })).toHaveValue('45');

    await page.getByRole('button', { name: 'Clear filters' }).click();
    await expect(names(page)).toHaveText(['Cheetah', 'Typhoon', 'Badger']);
    await expect(page.getByRole('slider', { name: 'Maximum distance' })).toHaveValue('58');
  });

  test('moves a slider by keyboard', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, LIST);
    await expect(names(page)).toHaveCount(3);

    const lowest = page.getByRole('slider', { name: 'Minimum distance' });
    await lowest.focus();
    for (let step = 0; step < 6; step++) {
      await lowest.press('ArrowRight');
    }

    await expect(page).toHaveURL(/minLength=34/);
    await expect(names(page)).toHaveText(['Badger', 'Typhoon']);
  });

  test('shows three sort headers on a phone', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, LIST);
    test.skip(!isPhone(page), 'The phone layout only.'); // NOSONAR: skips only off a phone

    await expect(page.locator('.patterns-table th button:visible')).toHaveText(['Name', 'Distance', 'Volume']);
  });

  test('hides actions without permission', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, LIST);

    await expect(names(page)).toHaveCount(3);
    await expect(page.getByRole('link', { name: 'Add pattern' })).toHaveCount(0);
  });
});

test.describe('Oil Patterns list failure', () => {
  test.afterEach(async ({ page }) => {
    await page.request.post(RESET_LIST);
  });

  test('says the list could not be loaded, and Try again loads it', async ({ page }) => {
    await signIn(page, VIEW);
    await page.request.post(FAIL_LIST);
    await gotoInteractive(page, LIST);
    await expect(page.getByRole('alert')).toContainText('Oil patterns could not be loaded');

    await page.request.post(RESET_LIST);
    await page.getByRole('button', { name: 'Try again' }).click();

    await expect(names(page)).toHaveCount(3);
  });
});

test.describe('Oil Patterns access', () => {
  test('sends a signed-out visitor to sign in', async ({ page }) => {
    await page.goto(LIST);

    await expect(page).toHaveURL(/\/account\/login/);
  });

  test('refuses someone without the View permission', async ({ page }) => {
    await signIn(page, CREATE);

    for (const address of [LIST, `${LIST}/new`, UNUSED]) {
      await page.goto(address);
      await expect(page.locator('.patterns-table, #pattern-name')).toHaveCount(0);
      await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
    }
  });
});

test.describe('Oil pattern page', () => {
  test('edits, and keeps typing after a stale save', async ({ page }) => {
    await signIn(page, VIEW, EDIT);
    await gotoInteractive(page, UNUSED);
    const name = page.locator('#pattern-name');
    await expect(name).toHaveValue('Cheetah');
    // The strip is decoration, so only its box can show that it was drawn.
    expect((await page.locator('.lane-big .lane').boundingBox())?.height).toBe(14);

    await name.fill('Cheetah II');
    await name.press('Enter');
    await expect(page.getByText('The changes were saved.')).toBeVisible();
    // The save locks and reloads the form; neither may take the focus away.
    await expect(name).toBeFocused();

    await name.fill('Stale Pattern');
    await page.getByRole('button', { name: 'Save changes' }).click();
    await expect(page.getByText('Someone else may have changed this pattern.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Reload' })).toBeVisible();
    await expect(name).toHaveValue('Stale Pattern');
  });

  test('requires a name before saving', async ({ page }) => {
    await signIn(page, VIEW, EDIT);
    await gotoInteractive(page, UNUSED);
    const name = page.locator('#pattern-name');
    await expect(name).toHaveValue('Cheetah');

    await name.fill('');
    await name.blur();
    await page.getByRole('button', { name: 'Save changes' }).click();

    await expect(page.getByText('Name is required.').first()).toBeVisible();
    await expect(page.getByText('The changes were saved.')).toHaveCount(0);
  });

  test('says why a delete was refused', async ({ page }) => {
    await signIn(page, VIEW, DELETE);
    await gotoInteractive(page, TAKEN);
    await page.getByRole('button', { name: 'Delete pattern' }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Delete pattern' }).click();

    await expect(page.getByRole('alert')).toContainText('It is used by: NEBA Spring Classic.');
    await expect(page).toHaveURL(TAKEN);
  });

  test('blocks delete while used, and deletes an unused pattern', async ({ page }) => {
    await signIn(page, VIEW, DELETE);
    await gotoInteractive(page, USED);
    await expect(page.getByText('Used by 1 tournament')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Delete pattern' })).toHaveAttribute('aria-disabled', 'true');

    await gotoInteractive(page, UNUSED);
    await page.getByRole('button', { name: 'Delete pattern' }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Delete pattern' }).click();

    await expect(page).toHaveURL(LIST);
    await expect(page.getByText('Cheetah was deleted.')).toBeVisible();
  });

  test('asks before leaving unsaved changes', async ({ page }) => {
    await signIn(page, VIEW, EDIT);
    await gotoInteractive(page, UNUSED);
    await page.locator('#pattern-name').fill('Cheetah II');
    await page.locator('#pattern-name').blur();

    await page.getByRole('link', { name: 'Back to Oil Patterns' }).click();

    await expect(page.getByRole('dialog')).toBeVisible();
    await expect(page).toHaveURL(UNUSED);
  });

  test('shows facts and no actions to someone who may only view', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, UNUSED);

    await expect(page.getByText('22.50 mL')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Save changes' })).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Delete pattern' })).toHaveCount(0);
  });
});

async function fillNewPattern(page: Page, name: string): Promise<void> {
  await page.locator('#pattern-name').fill(name);
  await page.locator('#pattern-length').fill('40');
  await page.locator('#pattern-volume').fill('25');
  await page.locator('#pattern-left').fill('3');
  await page.locator('#pattern-right').fill('3');
}

test.describe('Add oil pattern page', () => {
  test('adds a pattern and shows the Kegel warning', async ({ page }) => {
    await signIn(page, VIEW, CREATE);
    await gotoInteractive(page, LIST);
    await page.getByRole('link', { name: 'Add pattern' }).click();
    await expect(page.getByRole('heading', { name: 'Add oil pattern' })).toBeVisible();
    await page.waitForLoadState('networkidle');

    await fillNewPattern(page, 'Unchecked Pattern');
    await page.getByRole('button', { name: 'Add pattern' }).click();

    await expect(page).toHaveURL(`${LIST}/01JX0000000000000000000299`);
    await expect(page.getByText('Saved, but the Kegel ID was not checked.')).toBeVisible();
  });

  test('requires the fields before adding', async ({ page }) => {
    await signIn(page, VIEW, CREATE);
    await gotoInteractive(page, `${LIST}/new`);

    await page.getByRole('button', { name: 'Add pattern' }).click();

    for (const message of ['Name is required.', 'Distance is required.', 'Volume is required.']) {
      await expect(page.getByText(message).first()).toBeVisible();
    }
    await expect(page).toHaveURL(`${LIST}/new`);
  });

  test('keeps the input when the add is refused', async ({ page }) => {
    await signIn(page, VIEW, CREATE);
    await gotoInteractive(page, `${LIST}/new`);

    await fillNewPattern(page, 'Refused Pattern');
    await page.getByRole('button', { name: 'Add pattern' }).click();

    await expect(page.getByText('A pattern with this Kegel ID is already in the library.')).toBeVisible();
    await expect(page.locator('#pattern-name')).toHaveValue('Refused Pattern');
  });

  test('asks before leaving a half-typed pattern', async ({ page }) => {
    await signIn(page, VIEW, CREATE);
    await gotoInteractive(page, `${LIST}/new`);
    await page.locator('#pattern-name').fill('Half');
    await page.locator('#pattern-name').blur();

    await page.getByRole('link', { name: 'Cancel' }).click();

    await expect(page.getByRole('dialog')).toBeVisible();
    await expect(page).toHaveURL(`${LIST}/new`);
  });

  test('gives no form to someone who may only view', async ({ page }) => {
    await signIn(page, VIEW);
    await gotoInteractive(page, `${LIST}/new`);

    await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
    await expect(page.locator('#pattern-name')).toHaveCount(0);
  });
});
