export const E2E_PROJECT_NAMES = ['chrome', 'mobile-chrome', 'mobile-safari'] as const;

export function e2eProjectIndex(projectName: string): number {
  const index = E2E_PROJECT_NAMES.indexOf(projectName as (typeof E2E_PROJECT_NAMES)[number]);
  if (index < 0) {
    throw new Error(`Unknown Playwright project "${projectName}"; add it to E2E_PROJECT_NAMES.`);
  }

  return index;
}
