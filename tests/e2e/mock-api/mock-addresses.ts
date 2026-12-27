import type { IncomingMessage, ServerResponse } from 'node:http';

import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

// Bowler and bowling center addresses (#295). The lists and default counts never change. A save or resend changes only
// that record's own GET, and specs write only to their project's copy.

const bowlerId = (tail: string) => `01JX00000000000000000${tail}`;

export const MOCK_ADDRESS_VIEW_BOWLER_ID = bowlerId('40001');
export const MOCK_ADDRESS_NONE_BOWLER_ID = bowlerId('40002');
export const MOCK_ADDRESS_CANNOT_VERIFY_BOWLER_ID = bowlerId('40003');
export const MOCK_ADDRESS_TOO_LONG_BOWLER_ID = bowlerId('40004');
export const MOCK_ADDRESS_CHANGED_BOWLER_ID = bowlerId('40005');
export const MOCK_ADDRESS_STALE_PENDING_BOWLER_ID = bowlerId('40006');
export const MOCK_ADDRESS_PENDING_BOWLER_ID = bowlerId('40007');
export const MOCK_ADDRESS_CANADA_BOWLER_ID = bowlerId('40008');
export const MOCK_ADDRESS_NOT_IN_SOFTWARE_BOWLER_ID = bowlerId('40009');
export const MOCK_ADDRESS_CONFLICT_BOWLER_ID = bowlerId('40010'); // PUT answers 409
export const MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID = bowlerId('40011'); // PUT answers 422
export const MOCK_ADDRESS_UNKNOWN_BOWLER_ID = bowlerId('49999'); // GET answers 404
// Written by specs: use perProjectBowlerId.
export const MOCK_ADDRESS_SAVE_BOWLER_ID = bowlerId('40100');
export const MOCK_ADDRESS_KEEP_BOWLER_ID = bowlerId('40200');
export const MOCK_ADDRESS_RESEND_BOWLER_ID = bowlerId('40300');
export const MOCK_ADDRESS_PORTAL_BOWLER_ID = bowlerId('40400');

export const MOCK_CENTER_OPEN = '7001';
export const MOCK_CENTER_CLOSED = '7002';
export const MOCK_CENTER_PLACEHOLDER = 'x7003';
export const MOCK_CENTER_CONFLICT = '7200'; // PUT answers 409
export const MOCK_CENTER_SAVE = '710'; // use perProjectCertificationNumber
export const MOCK_CENTER_LANES = '740'; // use perProjectCertificationNumber

// A lookup's outcome is picked by a word in the typed street.
export const MOCK_LOOKUP_NO_MATCH = 'Nomatch';
export const MOCK_LOOKUP_PARTIAL = 'Partial';
export const MOCK_LOOKUP_UNAVAILABLE = 'Unavailable';

export function perProjectBowlerId(baseId: string, projectName: string): string {
  return `${baseId.slice(0, -5)}Q${e2eProjectIndex(projectName)}${baseId.slice(-3)}`;
}

export function perProjectCertificationNumber(base: string, projectName: string): string {
  return `${base}${e2eProjectIndex(projectName)}`;
}

interface BowlerRecord {
  bowlerId: string;
  bowlerName: string;
  usbcId: string | null;
  street: string | null;
  unit: string | null;
  city: string | null;
  region: string | null;
  country: string | null;
  postalCode: string | null;
  latitude: number | null;
  longitude: number | null;
  cannotBeVerified: boolean;
  softwareSendStatus: string | null;
  softwareSendStatusAt: string | null;
  isNotSent: boolean;
  canRetrySend: boolean;
  isInSoftware: boolean;
  version: number;
}

interface CenterRecord {
  certificationNumber: string;
  name: string;
  status: string;
  street: string;
  unit: string | null;
  city: string;
  region: string;
  country: string;
  postalCode: string;
  latitude: number;
  longitude: number;
  phoneNumbers: { phoneNumberType: string; phoneNumber: string }[];
  emailAddress: string | null;
  website: string | null;
  laneRanges: { startLane: number; endLane: number; pinFallType: string }[];
  version: number;
}

const SENT_AT = '2026-11-30T18:15:00+00:00';
const unverified = { latitude: null, longitude: null };
const noAddress = { ...unverified, street: null, city: null, region: null, country: null, postalCode: null };
const sendFailed = (status: string, canRetrySend: boolean) =>
  ({ softwareSendStatus: status, softwareSendStatusAt: SENT_AT, isNotSent: true, canRetrySend });

function bowler(id: string, name: string, overrides: Partial<BowlerRecord> = {}): BowlerRecord {
  return {
    bowlerId: id, bowlerName: name, usbcId: '1234-5678',
    street: '12 Main St', unit: null, city: 'Woburn', region: 'MA', country: 'US', postalCode: '01801',
    latitude: 42.4793, longitude: -71.1523, cannotBeVerified: false,
    softwareSendStatus: null, softwareSendStatusAt: null, isNotSent: false, canRetrySend: false,
    isInSoftware: true, version: 1,
    ...overrides,
  };
}

const copies = (base: string, name: string, overrides: Partial<BowlerRecord>) =>
  E2E_PROJECT_NAMES.map((project) => bowler(perProjectBowlerId(base, project), `${name} ${project}`, overrides));

const INITIAL_BOWLERS: BowlerRecord[] = [
  ...copies(MOCK_ADDRESS_SAVE_BOWLER_ID, 'Saver, Sam', unverified),
  ...copies(MOCK_ADDRESS_KEEP_BOWLER_ID, 'Keeper, Kim', unverified),
  ...copies(MOCK_ADDRESS_PORTAL_BOWLER_ID, 'Porter, Pat', unverified),
  bowler(MOCK_ADDRESS_CONFLICT_BOWLER_ID, 'Conflict, Cory', unverified),
  bowler(MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID, 'Token, Terry', unverified),
  // Brings the unverified list past one page of 25.
  ...Array.from({ length: 19 }, (_, index) =>
    bowler(bowlerId(String(41000 + index)), `Filler, ${String(index + 1).padStart(2, '0')}`, unverified)),
  bowler(MOCK_ADDRESS_VIEW_BOWLER_ID, 'Viewer, Val'),
  bowler(MOCK_ADDRESS_NONE_BOWLER_ID, 'Nowhere, Ned', noAddress),
  bowler(MOCK_ADDRESS_CANNOT_VERIFY_BOWLER_ID, 'Offmap, Olive', { ...unverified, cannotBeVerified: true }),
  bowler(MOCK_ADDRESS_TOO_LONG_BOWLER_ID, 'Long, Lou', sendFailed('TooLong', false)),
  bowler(MOCK_ADDRESS_CHANGED_BOWLER_ID, 'Changed, Chris', sendFailed('ChangedInSoftware', false)),
  bowler(MOCK_ADDRESS_STALE_PENDING_BOWLER_ID, 'Stale, Stevie', sendFailed('Pending', true)),
  bowler(MOCK_ADDRESS_PENDING_BOWLER_ID, 'Waiting, Wren', { softwareSendStatus: 'Pending', softwareSendStatusAt: SENT_AT }),
  bowler(MOCK_ADDRESS_CANADA_BOWLER_ID, 'North, Noel',
    { city: 'Toronto', region: 'ON', country: 'CA', postalCode: 'M5V2T6' }),
  bowler(MOCK_ADDRESS_NOT_IN_SOFTWARE_BOWLER_ID, 'Webonly, Wes', { isInSoftware: false }),
  ...copies(MOCK_ADDRESS_RESEND_BOWLER_ID, 'Resender, Rae', sendFailed('Failed', true)),
];

function center(number: string, name: string, overrides: Partial<CenterRecord> = {}): CenterRecord {
  return {
    certificationNumber: number, name, status: 'Open',
    street: '40 Lane Ave', unit: null, city: 'Nashua', region: 'NH', country: 'US', postalCode: '03060',
    latitude: 42.7654, longitude: -71.4676,
    phoneNumbers: [{ phoneNumberType: 'Work', phoneNumber: '6035550123' }],
    emailAddress: 'desk@example.com', website: 'https://example.com',
    laneRanges: [{ startLane: 1, endLane: 24, pinFallType: 'Free Fall' }], version: 1,
    ...overrides,
  };
}

const FILLER_CENTER_NAMES = [
  'Alder', 'Bayside', 'Cedar Park', 'Crossroads', 'Eastgate', 'Elm Street', 'Evergreen', 'Fairview', 'Foxglove', 'Granite',
  'Hillcrest', 'Ironwood', 'Juniper', 'Lakeview', 'Maple', 'Meadowbrook', 'Millpond', 'Northfield', 'Orchard', 'Quarry',
  'Ridgeway', 'Riverbend', 'Stonebridge', 'Westfield', 'Willow',
];

const INITIAL_CENTERS: CenterRecord[] = [
  // Made-up names: the help pages' screenshots show them.
  center(MOCK_CENTER_OPEN, 'Birchwood Lanes'),
  center(MOCK_CENTER_CLOSED, 'Harbor Bowl', { status: 'Closed' }),
  center(MOCK_CENTER_PLACEHOLDER, 'Pine Hill Lanes', { status: 'Uncertified' }),
  center(MOCK_CENTER_CONFLICT, 'Conant Road Lanes'),
  ...FILLER_CENTER_NAMES.map((name, index) => center(String(7300 + index), `${name} Lanes`)),
  // Written by specs; kept off the first page.
  ...E2E_PROJECT_NAMES.map((project) =>
    center(perProjectCertificationNumber(MOCK_CENTER_SAVE, project), `Mock Save Lanes ${project}`)),
  ...E2E_PROJECT_NAMES.map((project) =>
    // The help screenshots run as chrome and show its name.
    center(perProjectCertificationNumber(MOCK_CENTER_LANES, project),
      project === 'chrome' ? 'Cedar Ridge Lanes' : `Mock Lane Lanes ${project}`,
      { laneRanges: [{ startLane: 1, endLane: 60, pinFallType: 'Free Fall' }] })),
];

const bowlers = new Map(INITIAL_BOWLERS.map((record) => [record.bowlerId, structuredClone(record)]));
const centers = new Map(INITIAL_CENTERS.map((record) => [record.certificationNumber, structuredClone(record)]));
const matchesByToken = new Map<string, ReturnType<typeof match>>();
let countsOverride: Record<string, number> = {};

type BowlerFilter = (record: BowlerRecord) => boolean;

// A Map, so a query value such as "toString" cannot reach an object's built-in members.
const FILTERS = new Map<string, BowlerFilter>(Object.entries<BowlerFilter>({
  unverified: (r) => r.street !== null && r.latitude === null && !r.cannotBeVerified,
  noAddress: (r) => r.street === null,
  cannotBeVerified: (r) => r.cannotBeVerified,
  notSent: (r) => r.isNotSent,
  verified: (r) => r.latitude !== null,
  all: () => true,
}));

function page<T>(rows: T[], params: URLSearchParams): object {
  const pageNumber = Number(params.get('page') ?? '1');
  const pageSize = Number(params.get('pageSize') ?? '25');
  return { items: rows.slice((pageNumber - 1) * pageSize, pageNumber * pageSize), totalItems: rows.length, pageNumber, pageSize };
}

const nameMatches = (name: string, params: URLSearchParams) =>
  name.toLowerCase().includes((params.get('search') ?? '').toLowerCase());

export function resolveAddressGetRoute(pathname: string, params: URLSearchParams): object | null {
  if (pathname === '/bowlers/addresses') {
    const requested = FILTERS.get(params.get('filter') ?? 'unverified');
    const filter = typeof requested === 'function' ? requested : FILTERS.get('unverified')!;
    const rows = INITIAL_BOWLERS.filter((r) => filter(r) && nameMatches(r.bowlerName, params)).map((r) => ({
      bowlerId: r.bowlerId, bowlerName: r.bowlerName, usbcId: r.usbcId, city: r.city, region: r.region,
      softwareSendStatus: r.softwareSendStatus, softwareSendStatusAt: r.softwareSendStatusAt, isNotSent: r.isNotSent,
    }));
    return page(rows, params);
  }

  if (pathname === '/bowlers/addresses/counts') {
    const counts = Object.fromEntries(
      Array.from(FILTERS).map(([name, filter]) => [name, INITIAL_BOWLERS.filter(filter).length]));
    return { ...counts, ...countsOverride };
  }

  const bowlerMatch = /^\/bowlers\/([^/]+)\/address$/.exec(pathname);
  if (bowlerMatch) return bowlers.get(bowlerMatch[1]) ?? null;

  if (pathname === '/bowling-centers/records') {
    const rows = INITIAL_CENTERS.filter((c) => nameMatches(c.name, params)).map((c) => ({
      certificationNumber: c.certificationNumber, name: c.name, city: c.city, region: c.region, status: c.status,
    }));
    return page(rows, params);
  }

  const centerMatch = /^\/bowling-centers\/records\/([^/]+)$/.exec(pathname);
  return centerMatch ? centers.get(centerMatch[1]) ?? null : null;
}

interface LookUp { street: string; unit?: string | null; city?: string | null; region: string; postalCode?: string | null; country: string }

function match(request: LookUp, street: string, confidence: string, token: string | null) {
  const city = request.city ?? 'Woburn';
  const postalCode = request.postalCode ?? '01801';
  return {
    formattedAddress: `${street}, ${city}, ${request.region} ${postalCode}`,
    street, city, region: request.region, postalCode, country: request.country,
    latitude: 42.5, longitude: -71.1, confidence,
    isPartial: token === null, canBeSelected: token !== null, matchToken: token,
  };
}

function lookUp(request: LookUp): object {
  const unit = request.unit ?? null;
  if (request.street.includes(MOCK_LOOKUP_UNAVAILABLE)) return { isAvailable: false, unit, matches: [] };
  if (request.street.includes(MOCK_LOOKUP_NO_MATCH)) return { isAvailable: true, unit, matches: [] };
  if (request.street.includes(MOCK_LOOKUP_PARTIAL)) {
    return { isAvailable: true, unit, matches: [match(request, request.street, 'Low', null)] };
  }

  const street = request.street.replace(/\s(apt|unit|suite|bldg|lot|#).*$/i, '').trimEnd();
  const matches = [
    match(request, street, 'High', `high:${request.street}`),
    match(request, `${street} Rear`, 'Medium', `medium:${request.street}`),
  ];
  for (const found of matches) matchesByToken.set(found.matchToken as string, found);
  return { isAvailable: true, unit, matches };
}

function sendProblem(res: ServerResponse, status: number, reason: string): void {
  res.writeHead(status, { 'Content-Type': 'application/problem+json' });
  res.end(JSON.stringify({ status, errors: [{ name: 'generalErrors', reason }] }));
}

function sendEmpty(res: ServerResponse, status: number): void {
  res.writeHead(status);
  res.end();
}

function appliedMatch(token: string) {
  const found = matchesByToken.get(token);
  if (!found) return null;
  const { street, city, region, postalCode, country, latitude, longitude } = found;
  return { street, city, region, postalCode, country, latitude, longitude };
}

function saveBowler(res: ServerResponse, id: string, body: string): void {
  if (id === MOCK_ADDRESS_CONFLICT_BOWLER_ID) return sendProblem(res, 409, 'The bowler changed.');
  if (id === MOCK_ADDRESS_BAD_TOKEN_BOWLER_ID) return sendProblem(res, 422, 'The match is no longer valid. Look up again.');
  const record = bowlers.get(id);
  if (!record) return sendEmpty(res, 404);

  const { address } = JSON.parse(body) as {
    address: { unit?: string | null; cannotBeVerified: boolean; matchToken?: string | null; typed?: object | null };
  };
  const fields = address.matchToken ? appliedMatch(address.matchToken) : { ...address.typed, ...unverified };
  Object.assign(record, fields, {
    unit: address.unit ?? null, cannotBeVerified: address.cannotBeVerified, version: record.version + 1,
  });
  sendEmpty(res, 204);
}

function resend(res: ServerResponse, id: string): void {
  const record = bowlers.get(id);
  if (!record) return sendEmpty(res, 404);
  if (!record.canRetrySend) return sendProblem(res, 409, 'This address cannot be sent again.');
  Object.assign(record, { softwareSendStatus: 'Pending', isNotSent: false, canRetrySend: false, version: record.version + 1 });
  sendEmpty(res, 202);
}

function saveCenter(res: ServerResponse, number: string, body: string): void {
  if (number === MOCK_CENTER_CONFLICT) return sendProblem(res, 409, 'The center changed.');
  const record = centers.get(number);
  if (!record) return sendEmpty(res, 404);

  const { address } = JSON.parse(body) as { address: { unit?: string | null; matchToken: string } };
  Object.assign(record, appliedMatch(address.matchToken), { unit: address.unit ?? null, version: record.version + 1 });
  sendEmpty(res, 204);
}

function saveCenterLanes(res: ServerResponse, number: string, body: string): void {
  if (number === MOCK_CENTER_CONFLICT) return sendProblem(res, 409, 'The center changed.');
  const record = centers.get(number);
  if (!record) return sendEmpty(res, 404);

  const { lanes } = JSON.parse(body) as { lanes: { ranges: { startLane: number; endLane: number; pinFallType: string }[] } };
  record.laneRanges = lanes.ranges.map((range) => ({
    ...range, pinFallType: range.pinFallType === 'SP' ? 'String Pin' : 'Free Fall',
  }));
  record.version += 1;
  sendEmpty(res, 204);
}

function handleControl(res: ServerResponse, url: URL): boolean {
  if (url.pathname === '/__mock/bowler-addresses/counts') {
    countsOverride = Object.fromEntries([...url.searchParams].map(([name, value]) => [name, Number(value)]));
  } else if (url.pathname === '/__mock/bowler-addresses/counts/reset') {
    countsOverride = {};
  } else if (url.pathname === '/__mock/addresses/reset') {
    const id = url.searchParams.get('id') ?? '';
    const initialBowler = INITIAL_BOWLERS.find((r) => r.bowlerId === id);
    const initialCenter = INITIAL_CENTERS.find((c) => c.certificationNumber === id);
    if (initialBowler) bowlers.set(id, structuredClone(initialBowler));
    if (initialCenter) centers.set(id, structuredClone(initialCenter));
  } else {
    return false;
  }

  sendEmpty(res, 204);
  return true;
}

export interface AddressMockServer {
  readBody(req: IncomingMessage): Promise<string>;
  sendJson(res: ServerResponse, data: unknown): void;
  sendOverride(res: ServerResponse, pathname: string): boolean;
  record(key: string, body: string): void;
}

/** Handles the address writes and mock controls. Returns false for anything else. */
export async function handleAddressRequest(
  req: IncomingMessage, res: ServerResponse, url: URL, server: AddressMockServer): Promise<boolean> {
  const { pathname } = url;
  if (req.method === 'POST' && handleControl(res, url)) return true;

  const isLookUp = req.method === 'POST' && pathname === '/address-lookups';
  const save = req.method === 'PUT' ? /^\/bowlers\/([^/]+)\/address$/.exec(pathname) : null;
  const send = req.method === 'POST' ? /^\/bowlers\/([^/]+)\/address\/software-sends$/.exec(pathname) : null;
  const centerSave = req.method === 'PUT' ? /^\/bowling-centers\/([^/]+)\/address$/.exec(pathname) : null;
  const laneSave = req.method === 'PUT' ? /^\/bowling-centers\/([^/]+)\/lanes$/.exec(pathname) : null;
  if (!isLookUp && !save && !send && !centerSave && !laneSave) return false;
  if (server.sendOverride(res, pathname)) return true;

  const body = await server.readBody(req);
  if (isLookUp) {
    const request = JSON.parse(body) as LookUp;
    server.record(`POST /address-lookups:${request.street}`, body);
    server.sendJson(res, lookUp(request));
    return true;
  }

  server.record(`${req.method} ${pathname}`, body || '{}');
  if (save) saveBowler(res, save[1], body);
  else if (send) resend(res, send[1]);
  else if (centerSave) saveCenter(res, centerSave[1], body);
  else if (laneSave) saveCenterLanes(res, laneSave[1], body);
  return true;
}
