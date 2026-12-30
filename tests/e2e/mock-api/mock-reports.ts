// Finals reports (#320). PortalReports.spec.ts reads these; nothing here writes.
import type { IncomingMessage, ServerResponse } from 'node:http';

export const MOCK_REPORTS_TOURNAMENT_ID = '01JX0000000000000000070001';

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
    canSave: false,
    savedCopy: { artifactId: '01JX0000000000000000070011', savedAtUtc: '2025-10-12T21:12:00Z', outdatedAtUtc: null },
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
    rounds: [{ size: 16, name: 'Round of 16', sheetCount: 8, undeterminedCount: 0 }],
  },
];

/** The tournament page's facts for the reports tournament, or null. */
export function mockReportTournament(id: string) {
  return id === MOCK_REPORTS_TOURNAMENT_ID
    ? { id, name: 'Mock Reports Singles', startDate: '2025-10-11', endDate: '2025-10-11', status: 'Completed' }
    : null;
}

export function handleReportsRequest(
  req: IncomingMessage,
  res: ServerResponse,
  requestUrl: URL,
  helpers: ReportHelpers,
): boolean {
  const match = /^\/tournaments\/([^/]+)\/reports(?:\/([^/]+))?$/.exec(requestUrl.pathname);
  if (!match || req.method !== 'GET') return false;
  if (helpers.sendOverride(res, requestUrl.pathname)) return true;

  const [, tournamentId, report] = match;
  const list = tournamentId === MOCK_REPORTS_TOURNAMENT_ID ? reports() : [];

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
