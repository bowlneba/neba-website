// Finals reports (#320). PortalReports.spec.ts reads MOCK_REPORTS_TOURNAMENT_ID and never writes it. Saving writes a
// tournament of the project's own; POST /__mock/reports/reset?id= puts it back.
import type { IncomingMessage, ServerResponse } from 'node:http';
import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

export const MOCK_REPORTS_TOURNAMENT_ID = '01JX0000000000000000070001';

const savingId = (index: number) => `01JX000000000000000007010${index}`;
const SAVING_IDS = E2E_PROJECT_NAMES.map((_, index) => savingId(index));

/** The tournament a spec saves copies of, for its project. */
export function mockSavingReportsTournament(projectName: string): string {
  return savingId(e2eProjectIndex(projectName));
}

// The reports saved since the last reset, by tournament.
const saved = new Map<string, Set<string>>();

const savedCopy = { artifactId: '01JX0000000000000000070012', savedAtUtc: '2026-10-13T14:30:00Z', outdatedAtUtc: null };

const listFor = (tournamentId: string) => {
  if (tournamentId === MOCK_REPORTS_TOURNAMENT_ID) return reports();
  if (!SAVING_IDS.includes(tournamentId)) return [];

  const done = saved.get(tournamentId);
  // Match play has come over, so the bracket and the recap sheets are both final.
  return reports().map((item) => {
    if (item.report === 'bracket') {
      return { ...item, version: 'Final', canSave: true, saveNote: undefined, savedCopy: done?.has('bracket') ? savedCopy : undefined };
    }
    return item.report === 'finals-recap-sheet' ? { ...item, version: 'Final' } : item;
  });
};

interface ReportHelpers {
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
}

const reports = () => [
  {
    report: 'cut-sheet',
    name: 'Cut Sheet',
    description: 'Who made the finals from each squad, the side cuts and at large.',
    version: 'Final',
    warnings: ['2 bowlers have no birth date or gender on file, so they are in no side cut.'],
    canSave: true,
    savedCopy: { artifactId: '01JX0000000000000000070011', savedAtUtc: '2026-10-12T21:12:00Z', outdatedAtUtc: null },
    rounds: [],
  },
  {
    report: 'bracket',
    name: 'Match Play Bracket',
    description: 'Seeds, scores and winners on one page.',
    version: 'BeforeRollCall',
    warnings: [],
    canSave: false,
    saveNote: 'Saved once match play comes over.',
    rounds: [],
  },
  {
    report: 'finals-recap-sheet',
    name: 'Finals Recap Sheet',
    description: 'One round at a time, with seeds and names filled in.',
    version: 'BeforeRollCall',
    warnings: [],
    canSave: false,
    rounds: [
      { size: 16, name: 'Round of 16', sheetCount: 8, undeterminedCount: 0 },
      { size: 8, name: 'Round of 8', sheetCount: 4, undeterminedCount: 4 },
    ],
  },
];

/** The tournament page's facts for the reports tournament, or null. */
export function mockReportTournament(id: string) {
  return id === MOCK_REPORTS_TOURNAMENT_ID || SAVING_IDS.includes(id)
    ? { id, name: 'Mock Reports Singles', startDate: '2026-10-10', endDate: '2026-10-10', status: 'Completed' }
    : null;
}

export function handleReportsRequest(
  req: IncomingMessage,
  res: ServerResponse,
  requestUrl: URL,
  helpers: ReportHelpers,
): boolean {
  if (req.method === 'POST' && requestUrl.pathname === '/__mock/reports/reset') {
    saved.delete(requestUrl.searchParams.get('id') ?? '');
    res.writeHead(200);
    res.end();
    return true;
  }

  const save = /^\/tournaments\/([^/]+)\/reports\/([^/]+)\/saved-copy$/.exec(requestUrl.pathname);
  if (save && req.method === 'PUT') {
    if (helpers.sendOverride(res, requestUrl.pathname)) return true;

    const [, id, segment] = save;
    saved.set(id, (saved.get(id) ?? new Set()).add(segment));
    helpers.sendJson(res, savedCopy);
    return true;
  }

  const match = /^\/tournaments\/([^/]+)\/reports(?:\/([^/]+))?$/.exec(requestUrl.pathname);
  if (!match || req.method !== 'GET') return false;
  if (helpers.sendOverride(res, requestUrl.pathname)) return true;

  const [, tournamentId, report] = match;
  const list = listFor(tournamentId);

  if (!report) {
    helpers.sendJson(res, { items: list }, list.length ? 200 : 404);
    return true;
  }

  if (!list.some((item) => item.report === report)) {
    helpers.sendJson(res, { status: 404 }, 404);
    return true;
  }

  res.writeHead(200, {
    'Content-Type': 'application/pdf',
    'Content-Disposition': `inline; filename="${report}.pdf"`,
  });
  res.end('%PDF-1.4\n%%EOF\n');
  return true;
}
