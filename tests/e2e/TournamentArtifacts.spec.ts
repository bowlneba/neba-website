import { test, expect } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { mockArtifactSet } from './mock-api/mock-artifacts';

const MOCK_API = 'http://localhost:5151';
const PERMISSIONS = 'Tournaments.ViewArtifacts,Tournaments.UploadArtifacts';

// Each browser project has its own tournament, so they run beside each other.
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
});
