// Lineage statement (#316). PortalLineage.spec.ts and the help screenshots read MOCK_LINEAGE_TOURNAMENT_ID and never
// write it. Saving and making official write a tournament of the project's own; POST /__mock/lineage/reset?id= puts it
// back.
import type { IncomingMessage, ServerResponse } from 'node:http';
import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

export const MOCK_LINEAGE_TOURNAMENT_ID = '01JX0000000000000000031600';

const writableId = (index: number) => `01JX000000000000000003161${index}`;
// Its own, because a /__mock/fail override is keyed by path and would break the saving test beside it.
const failingId = (index: number) => `01JX000000000000000003163${index}`;
const WRITABLE_IDS = new Set(E2E_PROJECT_NAMES.flatMap((_, index) => [writableId(index), failingId(index)]));

export const mockWritableLineageTournament = (projectName: string) => writableId(e2eProjectIndex(projectName));

export const mockFailingLineageTournament = (projectName: string) => failingId(e2eProjectIndex(projectName));

const squad = (n: number, startsAt: string, entries: number, notFinished: number, source = 'Bowled') => ({
  squadId: `01JX000000000000000003162${n}`, startsAt, entries, gamesPerSquad: 5, gamesNotFinished: notFinished,
  games: entries * 5 - notFinished, source,
});

const SQUADS = [
  squad(1, '2026-10-17T09:00:00-04:00', 34, 0),
  squad(2, '2026-10-17T13:00:00-04:00', 36, 2),
  squad(3, '2026-10-17T17:00:00-04:00', 32, 0),
  squad(4, '2026-10-18T09:00:00-04:00', 28, 0, 'Projected'),
];

const ENTRIES = SQUADS.reduce((sum, q) => sum + q.entries, 0);
const NOT_FINISHED = SQUADS.reduce((sum, q) => sum + q.gamesNotFinished, 0);
const QUALIFYING = SQUADS.reduce((sum, q) => sum + q.games, 0);
const FINALS = 62;
const TOTAL = QUALIFYING + FINALS;

interface Amounts { lineageRate?: number; trophyDonation?: number }
interface State extends Amounts { official?: object }
const saved = new Map<string, State>();

const money = (rate: number | undefined, donation: number | undefined) => {
  const lineage = rate === undefined ? undefined : TOTAL * rate;
  return { lineage, amountOwed: lineage === undefined ? undefined : Math.max(lineage - (donation ?? 0), 0) };
};

function stateFor(id: string): State | null {
  if (id === MOCK_LINEAGE_TOURNAMENT_ID) return { lineageRate: 3, trophyDonation: 50 };
  if (!WRITABLE_IDS.has(id)) return null;
  return saved.get(id) ?? { trophyDonation: 50 };
}

function lineageFor(id: string): object | null {
  const state = stateFor(id);
  if (!state) return null;

  return {
    lineageRate: state.lineageRate,
    trophyDonation: state.trophyDonation,
    entries: ENTRIES,
    gamesPerSquad: 5,
    gamesNotFinished: NOT_FINISHED,
    qualifyingGames: QUALIFYING,
    finalsGames: FINALS,
    totalGames: TOTAL,
    finalsSource: 'Projected',
    finalistCount: 32,
    canTypeFinalsGames: false,
    isFinal: false,
    ...money(state.lineageRate, state.trophyDonation),
    squads: SQUADS,
    official: state.official,
    officialDiffers: false,
  };
}

/** The tournament page's facts for a lineage tournament, or null. */
export function mockLineageTournament(id: string) {
  if (!stateFor(id)) return null;
  return {
    id, name: 'Mock Lineage Singles', startDate: '2026-10-17', endDate: '2026-10-18', status: 'Scheduled',
    tournamentType: 'Singles', teamSize: 1,
  };
}

interface LineageHelpers {
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
  record: (key: string, body: string) => void;
}

function makeOfficial(res: ServerResponse, id: string, state: State, body: string, helpers: LineageHelpers): void {
  const accepted = (JSON.parse(body) as { acceptsProjected?: boolean }).acceptsProjected === true;
  if (state.lineageRate === undefined || !accepted) {
    const reason = state.lineageRate === undefined
      ? 'Set the lineage rate first.' : 'The figures still include projected games.';
    helpers.sendJson(res, { status: 409, errors: [{ name: 'generalErrors', reason }] }, 409);
    return;
  }

  saved.set(id, {
    ...state,
    official: {
      entries: ENTRIES, gamesPerSquad: 5, gamesNotFinished: NOT_FINISHED, qualifyingGames: QUALIFYING,
      finalsGames: FINALS, totalGames: TOTAL, rate: state.lineageRate, trophyDonation: state.trophyDonation,
      ...money(state.lineageRate, state.trophyDonation), includesProjection: true,
      madeAtUtc: '2026-10-18T18:14:00Z', artifactId: '01JX0000000000000000031680',
    },
  });
  res.writeHead(204);
  res.end();
}

export async function handleLineageRequest(
  req: IncomingMessage, res: ServerResponse, requestUrl: URL, helpers: LineageHelpers,
): Promise<boolean> {
  if (req.method === 'POST' && requestUrl.pathname === '/__mock/lineage/reset') {
    saved.delete(requestUrl.searchParams.get('id') ?? '');
    res.writeHead(200);
    res.end();
    return true;
  }

  const match = /^\/tournaments\/([^/]+)\/lineage(\/official|\/pdf)?$/.exec(requestUrl.pathname);
  if (!match) return false;
  if (helpers.sendOverride(res, requestUrl.pathname)) return true;

  const [, id, action] = match;
  const state = stateFor(id);
  if (!state) {
    helpers.sendJson(res, { status: 404 }, 404);
    return true;
  }

  if (req.method === 'GET' && action === '/pdf') {
    res.writeHead(200, { 'Content-Type': 'application/pdf' });
    res.end('%PDF-1.4 mock lineage statement');
    return true;
  }

  if (req.method === 'GET' && !action) {
    helpers.sendJson(res, lineageFor(id));
    return true;
  }

  if (req.method !== 'PUT') return false;

  const body = await helpers.readBody(req);
  helpers.record(requestUrl.pathname, body);

  if (action === '/official') {
    makeOfficial(res, id, state, body, helpers);
    return true;
  }

  const { amounts } = JSON.parse(body) as { amounts: Amounts };
  saved.set(id, { ...state, lineageRate: amounts.lineageRate, trophyDonation: amounts.trophyDonation });
  res.writeHead(204);
  res.end();
  return true;
}
