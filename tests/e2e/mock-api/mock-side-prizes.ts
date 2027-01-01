// Side prize funds (#411). PortalSideFunds.spec.ts writes a tournament of the project's own;
// POST /__mock/side-prizes/reset?id= empties it.
import type { IncomingMessage, ServerResponse } from 'node:http';
import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

const fundTournamentId = (index: number) => `01JX000000000000000004110${index}`;
const TOURNAMENT_IDS = new Set(E2E_PROJECT_NAMES.map((_, index) => fundTournamentId(index)));

export const mockSideFundTournament = (projectName: string) => fundTournamentId(e2eProjectIndex(projectName));

interface Money { sponsorId: string; amount: number }
interface Place { place: number; amount: number }
interface Winner { bowlerId: string; place: number; amount: number; isScholarship: boolean }
interface Fund {
  id: string; name: string; minimumAge?: number; maximumAge?: number; gender?: string; nebaMoney: number;
  contributions: Money[]; places: Place[]; winners: Winner[];
}

const funds = new Map<string, Fund[]>();
let nextFund = 1;

const GENDER_NAMES: Record<string, string> = { F: 'Female', M: 'Male' };
const bowlerId = (n: number) => `01JX000000000000000004119${n}`;
const NAMES: Record<string, string> = { [bowlerId(1)]: 'Alex Sample', [bowlerId(2)]: 'Jordan Example', [bowlerId(3)]: 'Taylor Mock' };
const eligible = [1, 2, 3].map((n) => ({
  bowlerId: bowlerId(n), name: NAMES[bowlerId(n)], resultPlace: n * 4, mayTakeScholarship: true, startsAsScholarship: true,
}));

function response(fund: Fund, sponsorName: (id: string) => string) {
  const total = fund.nebaMoney + fund.contributions.reduce((sum, money) => sum + money.amount, 0);
  const winner = (w: Winner) => ({ ...w, name: NAMES[w.bowlerId], isEligible: true });

  return {
    id: fund.id, name: fund.name, minimumAge: fund.minimumAge, maximumAge: fund.maximumAge,
    gender: GENDER_NAMES[fund.gender ?? ''],
    nebaMoney: fund.nebaMoney, total,
    contributions: fund.contributions.map((money) => ({ ...money, sponsorName: sponsorName(money.sponsorId) })),
    places: fund.places,
    winners: fund.winners.map(winner),
    suggestions: fund.places.slice(0, eligible.length).map((place, index) => winner({
      bowlerId: eligible[index].bowlerId, place: place.place, amount: place.amount, isScholarship: true,
    })),
    eligible,
    undecided: [],
  };
}

/** The tournament page's facts for a side prize tournament, or null. */
export function mockSidePrizeTournament(id: string) {
  if (!TOURNAMENT_IDS.has(id)) return null;

  return {
    id, name: 'Mock Side Prize Singles', startDate: '2026-10-17', endDate: '2026-10-18', status: 'Completed',
    tournamentType: 'Singles', teamSize: 1,
  };
}

interface SidePrizeHelpers {
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
  record: (key: string, body: string) => void;
  sponsorName: (id: string) => string;
}

export async function handleSidePrizeRequest(
  req: IncomingMessage, res: ServerResponse, requestUrl: URL, helpers: SidePrizeHelpers,
): Promise<boolean> {
  if (req.method === 'POST' && requestUrl.pathname === '/__mock/side-prizes/reset') {
    funds.delete(requestUrl.searchParams.get('id') ?? '');
    res.writeHead(200);
    res.end();
    return true;
  }

  const match = /^\/tournaments\/([^/]+)\/side-prize-funds(?:\/([^/]+))?(\/winners)?$/.exec(requestUrl.pathname);
  if (!match || !TOURNAMENT_IDS.has(match[1])) return false;
  if (helpers.sendOverride(res, requestUrl.pathname)) return true;

  const [, id, fundId, winners] = match;
  const list = funds.get(id) ?? [];
  const noContent = () => { res.writeHead(204); res.end(); };

  if (req.method === 'GET' && !fundId) {
    helpers.sendJson(res, {
      canSaveWinners: true, teamSize: 1, startDate: '2026-10-17', endDate: '2026-10-18',
      funds: list.map((fund) => response(fund, helpers.sponsorName)),
    });
    return true;
  }

  if (req.method === 'DELETE' && fundId) {
    funds.set(id, list.filter((fund) => fund.id !== fundId));
    noContent();
    return true;
  }

  const body = await helpers.readBody(req);
  helpers.record(requestUrl.pathname, body);
  const input = JSON.parse(body);

  if (req.method === 'POST' && !fundId) {
    const created = { ...input.fund, id: `01JX00000000000000000411F${nextFund++ % 10}`, winners: [] };
    funds.set(id, [...list, created]);
    helpers.sendJson(res, { id: created.id }, 201);
    return true;
  }

  const existing = list.find((fund) => fund.id === fundId);
  if (req.method !== 'PUT' || !existing) {
    helpers.sendJson(res, { status: 404 }, 404);
    return true;
  }

  if (winners) {
    existing.winners = input.winners;
  } else {
    Object.assign(existing, { minimumAge: undefined, maximumAge: undefined, gender: undefined }, input.fund);
  }
  noContent();
  return true;
}
