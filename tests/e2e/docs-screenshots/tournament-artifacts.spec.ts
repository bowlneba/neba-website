import { test, expect, type Page } from '@playwright/test';
import path from 'node:path';

import { gotoInteractive } from '../blazor';
import { artifactSetNamed } from '../mock-api/mock-artifacts';

/**
 * Generates the screenshots embedded in docs/help/tournament-artifacts.md.
 *
 * Run via `npm run docs:screenshots` (playwright.docs.config.ts), never as part of the
 * normal E2E suite — see ADR-0007 (docs/adr/0007-in-repo-user-help-documentation.md).
 */

const dir = path.join('docs', 'help', 'images', 'tournament-artifacts');
const MOCK_API = 'http://localhost:5151';
const PERMISSIONS = 'Tournaments.ViewArtifacts,Tournaments.UploadArtifacts,Tournaments.EditArtifacts,'
  + 'Tournaments.DeleteArtifacts';

// The dialog fades in; capture it once that has finished.
async function settle(page: Page): Promise<void> {
  await page.evaluate(async () => {
    // A cancelled animation rejects, and there is nothing left of it to wait for.
    await Promise.allSettled(document.getAnimations().map((animation) => animation.finished));
  });
}

test.use({ viewport: { width: 1200, height: 900 } });

test('tournament artifacts help screenshots', async ({ page }) => {
  const { tournament } = artifactSetNamed('docs');
  await page.request.post(`${MOCK_API}/__mock/artifacts/reset?set=docs`);
  await page.request.post(`/__test/login?permissions=${PERMISSIONS}`);

  const portal = `/tournaments/${tournament.id}/portal/artifacts`;
  await gotoInteractive(page, portal);
  await expect(page.getByRole('link', { name: 'Cut sheet' })).toBeVisible();
  await page.screenshot({ path: path.join(dir, 'artifacts.png') });

  for (const [button, title, file] of [
    [/^Upload/, 'Upload a file', 'upload'],
    [/^Edit/, 'Edit artifact', 'edit'],
    [/^Delete/, 'Delete this artifact?', 'delete'],
  ] as const) {
    await gotoInteractive(page, portal);
    await page.getByRole('button', { name: button }).first().click();
    await expect(page.getByRole('dialog', { name: title })).toBeVisible();
    await settle(page);
    await page.screenshot({ path: path.join(dir, `${file}.png`) });
  }

  await gotoInteractive(page, `/tournaments/${tournament.id}`);
  const files = page.locator('.td-files');
  await expect(files).toBeVisible();
  await files.screenshot({ path: path.join(dir, 'public.png') });
});
