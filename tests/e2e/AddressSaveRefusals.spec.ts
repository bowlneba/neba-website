import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import {
  MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID, MOCK_ADDRESS_CONFLICT_BOWLER_ID,
} from './mock-api/mock-api-server';

// These records always refuse a save, so nothing in the mock changes. If the website dropped the error body, each page
// would show its "may or may not have gone through" wording instead.
async function signIn(page: Page): Promise<void> {
  await page.request.post('/__test/login?permissions=Bowlers.ViewAddresses,Bowlers.VerifyAddresses');
}

async function pickFirstMatchAndSave(page: Page): Promise<void> {
  await page.getByRole('button', { name: 'Look up' }).click();
  await page.getByRole('radio').first().check();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
}

const openBowler = (page: Page, id: string) =>
  gotoInteractive(page, `/management/bowlers/addresses?filter=unverified&bowler=${id}`);

test('a refused bowler save shows the reason the API gave', async ({ page }) => {
  await signIn(page);
  await openBowler(page, MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID);

  await pickFirstMatchAndSave(page);

  await expect(page.getByText('The match is no longer valid. Look up again.')).toBeVisible();
  await expect(page.getByText(/may or may not have gone through/)).toHaveCount(0);
});

test('a bowler save conflict is reported as a conflict', async ({ page }) => {
  await signIn(page);
  await openBowler(page, MOCK_ADDRESS_CONFLICT_BOWLER_ID);

  await pickFirstMatchAndSave(page);

  await expect(page.getByText('Someone else changed this bowler first.')).toBeVisible();
});
