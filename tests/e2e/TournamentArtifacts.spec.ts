import { test, expect } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { mockArtifactSet } from './mock-api/mock-artifacts';

const MOCK_API = 'http://localhost:5151';
const PERMISSIONS = 'Tournaments.ViewArtifacts,Tournaments.UploadArtifacts';

// Each browser project has its own tournament, so they run beside each other. Within one they take turns.
test.describe.configure({ mode: 'serial' });

test.describe('Tournament artifacts', () => {
  test.beforeEach(async ({ page }, testInfo) => {
    const set = mockArtifactSet(testInfo.project.name);
    await page.request.post(`${MOCK_API}/__mock/artifacts/reset?set=${set.name}`);
    await page.request.post(`/__test/login?permissions=${PERMISSIONS}`);
  });

  test('a public file staff upload shows on the tournament page', async ({ page }, testInfo) => {
    const { tournament } = mockArtifactSet(testInfo.project.name);
    await gotoInteractive(page, `/tournaments/${tournament.id}/portal/artifacts`);
    await expect(page.getByText('No artifacts yet.')).toBeVisible();

    await page.getByRole('button', { name: 'Upload' }).click();
    const dialog = page.getByRole('dialog', { name: 'Upload a file' });
    await dialog.locator('input[type=file]').setInputFiles({
      name: 'standings.pdf',
      mimeType: 'application/pdf',
      buffer: Buffer.from('%PDF-1.4\n%%EOF\n'),
    });
    await expect(dialog.getByText('Uploaded', { exact: true })).toBeVisible();
    await dialog.getByRole('textbox', { name: 'Name' }).fill('Final standings');
    await dialog.getByLabel('Public, on the tournament page').check();
    await dialog.getByRole('button', { name: 'Upload' }).click();
    await expect(page.getByRole('link', { name: 'Final standings' })).toBeVisible();

    await gotoInteractive(page, `/tournaments/${tournament.id}`);
    const file = page.getByRole('link', { name: /Final standings/ });
    await expect(file).toBeVisible();

    const response = await page.request.get((await file.getAttribute('href'))!);
    expect(response.status()).toBe(200);
    expect(response.headers()['content-type']).toBe('application/pdf');
  });

  test('a save with nothing filled in says what is missing', async ({ page }, testInfo) => {
    const { tournament } = mockArtifactSet(testInfo.project.name);
    await gotoInteractive(page, `/tournaments/${tournament.id}/portal/artifacts`);

    await page.getByRole('button', { name: 'Upload' }).click();
    const dialog = page.getByRole('dialog', { name: 'Upload a file' });
    await dialog.getByRole('button', { name: 'Upload' }).click();

    await expect(dialog.getByText('Choose a file.')).toBeVisible();
    await expect(dialog.getByText('Enter a name.')).toBeVisible();
  });

  test('a refused save keeps the dialog and what was typed', async ({ page }, testInfo) => {
    const { tournament } = mockArtifactSet(testInfo.project.name);
    const addRoute = `/tournaments/${tournament.id}/artifacts`;
    await gotoInteractive(page, `/tournaments/${tournament.id}/portal/artifacts`);

    await page.getByRole('button', { name: 'Upload' }).click();
    const dialog = page.getByRole('dialog', { name: 'Upload a file' });
    await dialog.locator('input[type=file]').setInputFiles({
      name: 'standings.pdf',
      mimeType: 'application/pdf',
      buffer: Buffer.from('%PDF-1.4\n%%EOF\n'),
    });
    await expect(dialog.getByText('Uploaded', { exact: true })).toBeVisible();
    await dialog.getByRole('textbox', { name: 'Name' }).fill('Final standings');
    // The list has the same route, so the failure is set only once the page has loaded it.
    await page.request.post(`${MOCK_API}/__mock/fail?path=${addRoute}&status=422&detail=Refused by the mock.`);

    try {
      await dialog.getByRole('button', { name: 'Upload' }).click();

      await expect(dialog.getByRole('alert')).toContainText('Refused by the mock.');
      await expect(dialog.getByRole('textbox', { name: 'Name' })).toHaveValue('Final standings');
    } finally {
      await page.request.post(`${MOCK_API}/__mock/reset?path=${addRoute}`);
    }
  });

  test('someone without the permission is refused', async ({ page }, testInfo) => {
    const { tournament } = mockArtifactSet(testInfo.project.name);
    await page.request.post('/__test/login?permissions=Tournaments.ManageTournamentStatus');

    await page.goto(`/tournaments/${tournament.id}/portal/artifacts`);

    await expect(page.getByRole('heading', { name: "You don't have access to this page" })).toBeVisible();
  });
});
