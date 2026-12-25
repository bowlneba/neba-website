// Fines (#321). Data sets, so the specs that run beside each other never meet. A set has one year, an open tournament, a complete one and its own bowlers. Writes change the set; POST
// /__mock/fines/reset?set= puts it back. The year's list holds only the fines of the set that owns the year, which the
// real API would not do with unpaid fines: here it keeps the sets apart. Any tournament outside the sets has no fines.
//   manage       2026        ManagementFines.spec.ts and the Management help screenshot. The page's years start at
//                            2026, so the browser projects share it behind useMockLock('fines').
//   portal-0..2  2019..2021  TournamentFines.spec.ts
//   docs         2025        the Tournament Portal help screenshot
// The list of fines is one list for everyone, as in the API. A spec that adds to it uses a name of its own.
// Home's count is 0 unless a spec sets it with POST /__mock/fines/counts?unpaid= and resets it after.
// Made-up names: the help pages' screenshots show them.
import type { IncomingMessage, ServerResponse } from 'node:http';
import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

export type FineSetKind = 'manage' | 'portal';

const SET_NAMES = [
  'manage',
  ...E2E_PROJECT_NAMES.map((_, index) => `portal-${index}`),
  'docs',
];
const YEARS = [2026, 2019, 2020, 2021, 2025];

const ulid = (tail: number) => `01JX00000000000000000${tail}`;

export const MOCK_FINE_BOWLERS = {
  owes: 'Pell, Marcus', // unpaid, given at the open tournament on its first squad
  paidHere: 'Haddad, Lena', // paid at the open tournament
  earlier: 'Ostrowski, Ray', // unpaid from the tournament before
  waived: 'Quintero, Sam', // waived at the open tournament
  paidByMail: 'Vance, Toni', // paid between tournaments, so it can be undone on the Management Portal
  clean: 'Abbott, Jo', // registered, no fine
};
const BOWLER_NAMES = Object.values(MOCK_FINE_BOWLERS);

/** The IDs, names and year a spec reads for its project. */
export function mockFineSet(kind: FineSetKind, projectName: string) {
  return fineSetNamed(kind === 'manage' ? kind : `${kind}-${e2eProjectIndex(projectName)}`);
}

export function fineSetNamed(name: string) {
  const index = SET_NAMES.indexOf(name);
  if (index < 0) throw new Error(`Unknown fine set "${name}".`);
  const year = YEARS[index];
  const id = (part: number) => ulid(70000 + index * 100 + part);

  return {
    name,
    year,
    open: { id: id(1), name: `Mock Winter Singles ${year}`, date: `${year}-02-06`, status: 'Scheduled' },
    complete: { id: id(2), name: `Mock Spring Doubles ${year}`, date: `${year}-03-06`, status: 'Completed' },
    earlier: { id: id(3), name: `Mock New Year Open ${year}`, date: `${year}-01-09`, status: 'Completed' },
    // The set's seeded fines, numbered as in seed().
    fineId: (number: number) => id(60 + number),
    squadIds: (tournament: 1 | 2 | 3) => [id(tournament * 10 + 1), id(tournament * 10 + 2)],
    bowlerId: (name: string) => id(50 + BOWLER_NAMES.indexOf(name)),
  };
}

type FineSet = ReturnType<typeof fineSetNamed>;

interface Template {
  id: string; name: string; description: string; defaultAmount: number; isRetired: boolean; version: number;
}

interface Fine {
  id: string; bowlerId: string; bowlerName: string; fineTemplateId: string; name: string; amount: number;
  note: string | null; status: 'Unpaid' | 'Paid' | 'Waived';
  givenTournamentId: string; givenTournamentName: string; givenTournamentStartDate: string;
  givenSquadId: string | null; givenSquadStartsAt: string | null;
  paidOn: string | null; paidTournamentId: string | null; paidTournamentName: string | null;
  paidSquadId: string | null; paidSquadStartsAt: string | null;
  waiveReason: string | null; version: number;
}

const STARTING_TEMPLATES: Template[] = [
  { id: '01MAJNHX00DQ5AA2RZK9Q060ST', name: 'Incomplete scoresheet', description: 'The shaded areas of the scoresheet were not all filled in.', defaultAmount: 10, isRetired: false, version: 1 },
  { id: '01MAJNHX00GSTKNDXGQV1KTCZM', name: 'Improper shirt', description: 'A shirt with no name, a name tag that is not horizontal and securely attached to the back, or a white shirt on a bowler who is not a NEBA champion.', defaultAmount: 10, isRetired: false, version: 1 },
  { id: '01MAJNHX00W0VTHPN883T4CDJJ', name: 'No-call no-show', description: 'Reserved a spot, did not cancel and did not come.', defaultAmount: 10, isRetired: false, version: 1 },
  { id: '01MAJNHX00V6JYXZ1TFTA83HZD', name: 'Conduct', description: "Conduct that breaks NEBA's rules.", defaultAmount: 25, isRetired: false, version: 1 },
];
const templates = new Map(STARTING_TEMPLATES.map((template) => [template.id, { ...template }]));

const startsAt = (date: string, squadIndex: number) => `${date}T${squadIndex === 0 ? '14' : '19'}:00:00+00:00`;

function tournamentsOf(set: FineSet) {
  return [
    { ...set.open, squadIds: set.squadIds(1) },
    { ...set.complete, squadIds: set.squadIds(2) },
    { ...set.earlier, squadIds: set.squadIds(3) },
  ];
}

const sets = SET_NAMES.map(fineSetNamed);
const findTournament = (id: string) => sets.flatMap(tournamentsOf).find((tournament) => tournament.id === id);
const setOfTournament = (id: string) => sets.find((set) => tournamentsOf(set).some((t) => t.id === id));

function squadStart(tournamentId: string, squadId: string | null): string | null {
  const tournament = findTournament(tournamentId);
  const index = tournament && squadId ? tournament.squadIds.indexOf(squadId) : -1;
  return index < 0 ? null : startsAt(tournament!.date, index);
}

function seed(set: FineSet): Fine[] {
  const { open, earlier } = set;
  const fine = (part: number, bowlerName: string, templateIndex: number, extra: Partial<Fine> = {}): Fine => {
    const template = STARTING_TEMPLATES[templateIndex];
    const given = extra.givenTournamentId === earlier.id ? earlier : open;
    return {
      id: ulid(70000 + SET_NAMES.indexOf(set.name) * 100 + 60 + part),
      bowlerId: set.bowlerId(bowlerName),
      bowlerName,
      fineTemplateId: template.id,
      name: template.name,
      amount: template.defaultAmount,
      note: null,
      status: 'Unpaid',
      givenTournamentId: given.id,
      givenTournamentName: given.name,
      givenTournamentStartDate: given.date,
      givenSquadId: null,
      givenSquadStartsAt: null,
      paidOn: null,
      paidTournamentId: null,
      paidTournamentName: null,
      paidSquadId: null,
      paidSquadStartsAt: null,
      waiveReason: null,
      version: 1,
      ...extra,
    };
  };

  const [firstSquad] = set.squadIds(1);

  return [
    fine(1, MOCK_FINE_BOWLERS.owes, 1, {
      givenSquadId: firstSquad, givenSquadStartsAt: startsAt(open.date, 0), note: 'No name tag.',
    }),
    fine(2, MOCK_FINE_BOWLERS.paidHere, 0, {
      status: 'Paid', paidOn: open.date, paidTournamentId: open.id, paidTournamentName: open.name,
      paidSquadId: firstSquad, paidSquadStartsAt: startsAt(open.date, 0),
    }),
    fine(3, MOCK_FINE_BOWLERS.earlier, 2, { givenTournamentId: earlier.id }),
    fine(4, MOCK_FINE_BOWLERS.waived, 1, { status: 'Waived', waiveReason: 'Borrowed a shirt for the finals.' }),
    fine(5, MOCK_FINE_BOWLERS.paidByMail, 3, {
      givenTournamentId: earlier.id, status: 'Paid', paidOn: `${set.year}-01-20`,
    }),
  ];
}

const fines = new Map(sets.map((set) => [set.name, seed(set)]));
const allFines = () => [...fines.values()].flat();
let nextId = 90000;
const newId = () => ulid(nextId++);
let unpaidCount = 0;

/** The tournament page's facts for a set's tournament, or null. */
export function mockFineTournament(id: string) {
  const tournament = findTournament(id);
  return tournament
    ? { id, name: tournament.name, startDate: tournament.date, endDate: tournament.date, status: tournament.status }
    : null;
}

const collection = <T>(items: T[]) => ({ items, totalItems: items.length });

// The API's order: newest tournament first, then the bowler's name.
const inListOrder = (list: Fine[]) =>
  [...list].sort((a, b) =>
    b.givenTournamentStartDate.localeCompare(a.givenTournamentStartDate)
    || a.bowlerName.localeCompare(b.bowlerName));

function registeredBowlers(tournamentId: string) {
  const set = setOfTournament(tournamentId);
  if (!set) return [];
  return [MOCK_FINE_BOWLERS.clean, MOCK_FINE_BOWLERS.paidHere, MOCK_FINE_BOWLERS.earlier, MOCK_FINE_BOWLERS.owes,
    MOCK_FINE_BOWLERS.waived]
    .sort((a, b) => a.localeCompare(b))
    .map((name) => ({ bowlerId: set.bowlerId(name), bowlerName: name, usbcId: `7000-${set.bowlerId(name).slice(-5)}` }));
}

function yearPage(params: URLSearchParams) {
  const year = Number(params.get('year'));
  const status = params.get('status');
  const page = Number(params.get('page') ?? 1);
  const pageSize = Number(params.get('pageSize') ?? 25);
  const set = sets.find((candidate) => candidate.year === year);
  const matches = inListOrder(set ? fines.get(set.name)! : []).filter((fine) => !status || fine.status === status);
  const totalPages = Math.ceil(matches.length / pageSize);

  return {
    items: matches.slice((page - 1) * pageSize, page * pageSize),
    totalItems: matches.length,
    pageNumber: page,
    pageSize,
    totalPages,
    hasPreviousPage: page > 1,
    hasNextPage: page < totalPages,
  };
}

export interface FinesMockHelpers {
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
  record: (key: string, body: string) => void;
  bowlerName: (bowlerId: string) => string | undefined;
}

// What each route needs to answer.
interface Exchange {
  res: ServerResponse;
  method: string;
  searchParams: URLSearchParams;
  helpers: FinesMockHelpers;
  refuse: (status: number, reason: string) => true;
  noContent: () => true;
  ok: (data: unknown, status?: number) => true;
  readJson: () => Promise<any>;
}

function exchangeFor(req: IncomingMessage, res: ServerResponse, url: URL, helpers: FinesMockHelpers): Exchange {
  const method = req.method ?? 'GET';
  return {
    res,
    method,
    searchParams: url.searchParams,
    helpers,
    refuse: (status, reason) => {
      res.writeHead(status, { 'Content-Type': 'application/problem+json' });
      res.end(JSON.stringify({ status, errors: [{ name: 'generalErrors', reason }] }));
      return true;
    },
    noContent: () => {
      res.writeHead(204).end();
      return true;
    },
    ok: (data, status = 200) => {
      helpers.sendJson(res, data, status);
      return true;
    },
    readJson: async () => {
      const body = await helpers.readBody(req);
      helpers.record(`${method} ${url.pathname}`, body);
      return JSON.parse(body);
    },
  };
}

// The routes a spec uses to set the mock up.
function handleControl(exchange: Exchange, pathname: string): boolean {
  if (exchange.method !== 'POST') return false;

  if (pathname === '/__mock/fines/reset') {
    const name = exchange.searchParams.get('set');
    const set = sets.find((candidate) => candidate.name === name);
    if (set) fines.set(set.name, seed(set));
    return exchange.noContent();
  }
  if (pathname === '/__mock/fines/counts' || pathname === '/__mock/fines/counts/reset') {
    unpaidCount = Number(exchange.searchParams.get('unpaid') ?? 0);
    return exchange.noContent();
  }
  return false;
}

const hasBeenGiven = (templateId: string) => allFines().some((fine) => fine.fineTemplateId === templateId);
const isNameTaken = (name: string, exceptId: string | undefined) =>
  [...templates.values()].some((t) => t.id !== exceptId && t.name.toLowerCase() === name.trim().toLowerCase());
const NAME_TAKEN = 'Another fine in the list already has this name.';

function listTemplates(exchange: Exchange) {
  const items = [...templates.values()]
    .sort((a, b) => Number(a.isRetired) - Number(b.isRetired) || a.name.localeCompare(b.name))
    .map((template) => ({ ...template, hasBeenGiven: hasBeenGiven(template.id) }));
  return exchange.ok(collection(items));
}

async function createTemplate(exchange: Exchange) {
  const { fineTemplate } = await exchange.readJson();
  if (isNameTaken(fineTemplate.name, undefined)) return exchange.refuse(409, NAME_TAKEN);
  const created = { id: newId(), ...fineTemplate, isRetired: false, version: 1 };
  templates.set(created.id, created);
  return exchange.ok({ id: created.id }, 201);
}

async function updateTemplate(exchange: Exchange, id: string | undefined) {
  const { version, fineTemplate, isRetired } = await exchange.readJson();
  const template = id ? templates.get(id) : undefined;
  if (!template) return exchange.refuse(404, 'The fine was not found.');
  if (template.version !== version) return exchange.refuse(409, 'Someone else changed this fine. Reload it and try again.');
  if (isNameTaken(fineTemplate.name, id)) return exchange.refuse(409, NAME_TAKEN);
  Object.assign(template, fineTemplate, { isRetired, version: version + 1 });
  return exchange.noContent();
}

function deleteTemplate(exchange: Exchange, id: string) {
  if (hasBeenGiven(id)) return exchange.refuse(409, 'This fine has been given, so it cannot be deleted. Retire it instead.');
  templates.delete(id);
  return exchange.noContent();
}

async function handleTemplates(exchange: Exchange, id: string | undefined): Promise<boolean> {
  const { method } = exchange;
  if (method === 'GET' && !id) return listTemplates(exchange);
  if (method === 'POST' && !id) return createTemplate(exchange);
  if (method === 'PUT') return updateTemplate(exchange, id);
  if (method === 'DELETE' && id) return deleteTemplate(exchange, id);
  return false;
}

function squadsOf(tournamentId: string) {
  const tournament = findTournament(tournamentId);
  return collection((tournament?.squadIds ?? []).map((squadId, index) => (
    { squadId, startsAt: startsAt(tournament!.date, index) })));
}

function finesAt(tournamentId: string) {
  return collection(inListOrder(allFines().filter(
    (fine) => fine.givenTournamentId === tournamentId || fine.paidTournamentId === tournamentId)));
}

function outstandingFinesAt(tournamentId: string) {
  const tournament = findTournament(tournamentId);
  const registered = new Set(registeredBowlers(tournamentId).map((bowler) => bowler.bowlerId));
  return collection(inListOrder(allFines().filter((fine) => fine.status === 'Unpaid'
    && registered.has(fine.bowlerId)
    && fine.givenTournamentStartDate <= tournament!.date)));
}

const TOURNAMENT_LISTS: Record<string, (tournamentId: string) => unknown> = {
  squads: squadsOf,
  'registered-bowlers': (tournamentId) => collection(registeredBowlers(tournamentId)),
  fines: finesAt,
  'outstanding-fines': outstandingFinesAt,
};

const givenBowlerName = (tournamentId: string, bowlerId: string, helpers: FinesMockHelpers) =>
  registeredBowlers(tournamentId).find((bowler) => bowler.bowlerId === bowlerId)?.bowlerName
  ?? helpers.bowlerName(bowlerId)
  ?? 'Walk-in, Pat';

async function giveFine(exchange: Exchange, tournamentId: string) {
  const { bowlerId, fine } = await exchange.readJson();
  const tournament = findTournament(tournamentId);
  const set = setOfTournament(tournamentId);
  const template = templates.get(fine.fineTemplateId);
  if (!set || !tournament) return exchange.refuse(404, 'The tournament was not found.');
  if (!template) return exchange.refuse(422, 'This fine is no longer in the list.');
  const id = newId();
  fines.get(set.name)!.push({
    id,
    bowlerId,
    bowlerName: givenBowlerName(tournamentId, bowlerId, exchange.helpers),
    fineTemplateId: template.id,
    name: template.name,
    amount: fine.amount,
    note: fine.note ?? null,
    status: 'Unpaid',
    givenTournamentId: tournamentId,
    givenTournamentName: tournament.name,
    givenTournamentStartDate: tournament.date,
    givenSquadId: fine.squadId ?? null,
    givenSquadStartsAt: squadStart(tournamentId, fine.squadId ?? null),
    paidOn: null, paidTournamentId: null, paidTournamentName: null, paidSquadId: null, paidSquadStartsAt: null,
    waiveReason: null,
    version: 1,
  });
  return exchange.ok({ id }, 201);
}

async function handleTournament(exchange: Exchange, tournamentId: string, part: string): Promise<boolean> {
  if (exchange.method === 'GET') return exchange.ok(TOURNAMENT_LISTS[part](tournamentId));
  if (exchange.method === 'POST' && part === 'fines') return giveFine(exchange, tournamentId);
  return false;
}

interface FineChange {
  exchange: Exchange;
  list: Fine[];
  fine: Fine;
  body: any;
}

function undoPayment({ exchange, fine }: FineChange) {
  if (fine.status !== 'Paid') return exchange.refuse(409, 'This fine is not paid.');
  if (findTournament(fine.paidTournamentId ?? '')?.status === 'Completed') {
    return exchange.refuse(409, 'The tournament is complete, so its payments cannot change.');
  }
  Object.assign(fine, {
    status: 'Unpaid', paidOn: null, paidTournamentId: null, paidTournamentName: null,
    paidSquadId: null, paidSquadStartsAt: null, version: fine.version + 1,
  });
  return exchange.noContent();
}

function saved({ exchange, fine }: FineChange, changes: Partial<Fine>) {
  Object.assign(fine, changes, { version: fine.version + 1 });
  return exchange.noContent();
}

function recordPayment(change: FineChange) {
  const { paidOn, tournamentId, squadId } = change.body.payment;
  return saved(change, {
    status: 'Paid',
    paidOn,
    paidTournamentId: tournamentId ?? null,
    paidTournamentName: findTournament(tournamentId ?? '')?.name ?? null,
    paidSquadId: squadId ?? null,
    paidSquadStartsAt: squadStart(tournamentId ?? '', squadId ?? null),
  });
}

function editFine(change: FineChange) {
  const { exchange, fine, body } = change;
  const template = templates.get(body.fine.fineTemplateId);
  if (!template) return exchange.refuse(422, 'This fine is no longer in the list.');
  return saved(change, {
    fineTemplateId: template.id,
    name: template.id === fine.fineTemplateId ? fine.name : template.name,
    amount: body.fine.amount,
    note: body.fine.note ?? null,
    givenSquadId: body.fine.squadId ?? null,
    givenSquadStartsAt: squadStart(fine.givenTournamentId, body.fine.squadId ?? null),
  });
}

function deleteFine({ exchange, list, fine }: FineChange) {
  list.splice(list.indexOf(fine), 1);
  return exchange.noContent();
}

// Everything but an undo starts from an unpaid fine.
function changeUnpaidFine(change: FineChange, action: string | undefined) {
  const { exchange, fine } = change;
  if (fine.status !== 'Unpaid') {
    return exchange.refuse(409, fine.status === 'Waived' ? 'This fine is already waived.' : 'This fine is already paid.');
  }
  if (action === 'payment') return recordPayment(change);
  if (action === 'waiver') return saved(change, { status: 'Waived', waiveReason: change.body.waiver.reason });
  return exchange.method === 'PUT' ? editFine(change) : deleteFine(change);
}

async function handleFine(exchange: Exchange, fineId: string, action: string | undefined): Promise<boolean> {
  const { method, searchParams } = exchange;
  const list = [...fines.values()].find((candidates) => candidates.some((fine) => fine.id === fineId));
  const fine = list?.find((candidate) => candidate.id === fineId);
  const body = method === 'DELETE' ? { version: Number(searchParams.get('version')) } : await exchange.readJson();

  if (!list || !fine) {
    return method === 'DELETE' && !action ? exchange.noContent() : exchange.refuse(404, 'The fine was not found.');
  }
  if (fine.version !== body.version) return exchange.refuse(409, 'Someone else changed this fine. Reload it and try again.');

  const change = { exchange, list, fine, body };
  return action === 'payment' && method === 'DELETE' ? undoPayment(change) : changeUnpaidFine(change, action);
}

async function handleFines(exchange: Exchange, fineId: string | undefined, action: string | undefined): Promise<boolean> {
  const { method, searchParams } = exchange;
  if (method === 'GET' && !fineId) return exchange.ok(yearPage(searchParams));
  if (method === 'GET' && fineId === 'counts') return exchange.ok({ unpaid: unpaidCount });
  return fineId ? handleFine(exchange, fineId, action) : false;
}

export async function handleFinesRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, helpers: FinesMockHelpers): Promise<boolean> {
  const { pathname } = url;
  const exchange = exchangeFor(req, res, url, helpers);
  if (handleControl(exchange, pathname)) return true;

  const templateMatch = /^\/fine-templates(?:\/([^/]+))?$/.exec(pathname);
  const tournamentMatch = /^\/tournaments\/([^/]+)\/(fines|outstanding-fines|registered-bowlers|squads)$/.exec(pathname);
  const fineMatch = /^\/fines(?:\/([^/]+))?(?:\/(waiver|payment))?$/.exec(pathname);
  if (!templateMatch && !tournamentMatch && !fineMatch) return false;
  // Other mocks list squads for their own tournaments.
  if (tournamentMatch?.[2] === 'squads' && !findTournament(tournamentMatch[1])) return false;
  if (helpers.sendOverride(res, pathname)) return true;

  if (templateMatch) return handleTemplates(exchange, templateMatch[1]);
  if (tournamentMatch) return handleTournament(exchange, tournamentMatch[1], tournamentMatch[2]);
  return handleFines(exchange, fineMatch![1], fineMatch![2]);
}
