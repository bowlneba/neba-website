// Tournament artifacts (#313). Data sets, so the specs that run beside each other never meet. A set has its own
// completed tournament with one squad. Writes change the set; POST /__mock/artifacts/reset?set= puts it back.
//   portal-0..2  TournamentArtifacts.spec.ts, one per browser project; starts empty
//   docs         the Tournament Portal help screenshot; starts with three files
// As in the API, a caller with no token cannot open a staff file. The list is not filtered: the test sign-in the
// specs use carries no token. Made-up names: the help pages' screenshots show them.
import type { IncomingMessage, ServerResponse } from 'node:http';
import { E2E_PROJECT_NAMES, e2eProjectIndex } from './mock-projects';

const SET_NAMES = [...E2E_PROJECT_NAMES.map((_, index) => `portal-${index}`), 'docs'];

const ulid = (tail: number) => `01JX00000000000000000${tail}`;

export function artifactSetNamed(name: string) {
  const index = SET_NAMES.indexOf(name);
  if (index < 0) throw new Error(`Unknown artifact set "${name}".`);
  const id = (part: number) => ulid(80000 + index * 100 + part);

  return {
    name,
    tournament: { id: id(1), name: `Mock Autumn Trios ${index + 1}`, date: '2025-10-11', status: 'Completed' },
    squadId: id(11),
  };
}

/** The set a spec reads for its project. */
export function mockArtifactSet(projectName: string) {
  return artifactSetNamed(`portal-${e2eProjectIndex(projectName)}`);
}

interface Artifact {
  id: string;
  name: string;
  category: string;
  audience: string;
  contentType: string;
  sizeInBytes: number;
  squadId: string | null;
  addedAtUtc: string;
  addedBy: string | null;
}

const CATEGORIES: Record<number, string> = { 1: 'Results', 2: 'Financial', 3: 'USBC' };
const AUDIENCES: Record<number, string> = { 1: 'Public', 2: 'StaffOnly' };

const sets = SET_NAMES.map(artifactSetNamed);
const artifacts = new Map<string, Artifact[]>();
const uploadedSizes = new Map<string, number>();
let nextId = 0;

function seed(set: ReturnType<typeof artifactSetNamed>): Artifact[] {
  if (set.name !== 'docs') return [];
  const row = (number: number, name: string, rest: Partial<Artifact>): Artifact => ({
    id: ulid(89000 + number),
    name,
    category: 'Results',
    audience: 'Public',
    contentType: 'application/pdf',
    sizeInBytes: 319488,
    squadId: null,
    addedAtUtc: `2025-10-${12 + number}T14:00:00Z`,
    addedBy: 'Dana Whitlock',
    ...rest,
  });

  return [
    row(3, 'USBC tournament report', { category: 'USBC', audience: 'StaffOnly', sizeInBytes: 1258291 }),
    row(2, 'Payout worksheet', {
      category: 'Financial',
      audience: 'StaffOnly',
      contentType: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
      sizeInBytes: 48128,
    }),
    row(1, 'Cut sheet', { squadId: set.squadId }),
  ];
}

const reset = (set: ReturnType<typeof artifactSetNamed>) => artifacts.set(set.name, seed(set));
sets.forEach(reset);

const setOfTournament = (id: string) => sets.find((set) => set.tournament.id === id);

/** The tournament page's facts for a set's tournament, or null. */
export function mockArtifactTournament(id: string) {
  const tournament = setOfTournament(id)?.tournament;
  return tournament
    ? { id, name: tournament.name, startDate: tournament.date, endDate: tournament.date, status: tournament.status }
    : null;
}

interface ArtifactHelpers {
  readBody: (req: IncomingMessage) => Promise<string>;
  sendJson: (res: ServerResponse, data: unknown, statusCode?: number) => void;
  sendOverride: (res: ServerResponse, pathname: string) => boolean;
  record: (key: string, body: string) => void;
}

const noContent = (res: ServerResponse) => {
  res.writeHead(204);
  res.end();
};

type ArtifactSet = ReturnType<typeof artifactSetNamed>;

async function sendUpload(req: IncomingMessage, res: ServerResponse, helpers: ArtifactHelpers) {
  const body = await helpers.readBody(req);
  const fileName = /filename="?([^";\r\n]+)/.exec(body)?.[1] ?? 'file.pdf';
  const path = `tournaments/artifacts/e2e-${++nextId}`;
  uploadedSizes.set(path, body.length);
  helpers.sendJson(res, {
    container: 'bowlneba-private',
    path,
    fileName,
    contentType: /Content-Type: ([^\r\n;]+)\r\n\r\n/i.exec(body)?.[1] ?? 'application/pdf',
    sizeInBytes: body.length,
    url: `http://localhost:5151/mock-storage/${path}`,
  });
}

function sendFile(req: IncomingMessage, res: ServerResponse, helpers: ArtifactHelpers, artifact: Artifact | undefined) {
  if (!artifact || (artifact.audience !== 'Public' && !req.headers.authorization)) {
    helpers.sendJson(res, { status: 404 }, 404);
    return;
  }

  res.writeHead(200, {
    'Content-Type': artifact.contentType,
    'Content-Disposition': `attachment; filename*=UTF-8''${encodeURIComponent(artifact.name)}.pdf`,
  });
  res.end('%PDF-1.4\n%%EOF\n');
}

/** An add or an edit. */
async function writeArtifact(
  req: IncomingMessage,
  res: ServerResponse,
  pathname: string,
  helpers: ArtifactHelpers,
  list: Artifact[],
  artifactId: string | undefined,
) {
  const body = await helpers.readBody(req);
  helpers.record(`${req.method} ${pathname}`, body);
  const request = JSON.parse(body) as {
    artifact: { name: string; category: number; audience: number; squadId?: string };
    file?: { path: string; contentType: string; sizeInBytes: number };
  };
  const changes = {
    name: request.artifact.name,
    category: CATEGORIES[request.artifact.category],
    audience: AUDIENCES[request.artifact.audience],
    squadId: request.artifact.squadId ?? null,
  };

  if (req.method === 'POST' && request.file) {
    const id = ulid(89500 + ++nextId);
    list.unshift({
      ...changes,
      id,
      contentType: request.file.contentType,
      sizeInBytes: uploadedSizes.get(request.file.path) ?? request.file.sizeInBytes,
      addedAtUtc: new Date().toISOString(),
      addedBy: 'Dana Whitlock',
    });
    helpers.sendJson(res, { id }, 201);
    return;
  }

  const artifact = list.find((candidate) => candidate.id === artifactId);
  if (req.method === 'PUT' && artifact) {
    Object.assign(artifact, changes);
    noContent(res);
    return;
  }

  helpers.sendJson(res, { status: 404 }, 404);
}

/** A request under the tournament of a set. */
async function handleSetRequest(
  req: IncomingMessage,
  res: ServerResponse,
  pathname: string,
  helpers: ArtifactHelpers,
  set: ArtifactSet,
  [, , resource, artifactId, isFile]: RegExpExecArray,
): Promise<boolean> {
  if (resource === 'squads') {
    if (artifactId) return false;
    helpers.sendJson(res, { items: [{ squadId: set.squadId, startsAt: `${set.tournament.date}T10:00:00` }], totalItems: 1 });
    return true;
  }

  if (helpers.sendOverride(res, pathname)) return true;

  const list = artifacts.get(set.name)!;

  if (req.method === 'GET' && !artifactId) {
    helpers.sendJson(res, { items: list, totalItems: list.length });
  } else if (req.method === 'GET' && isFile) {
    sendFile(req, res, helpers, list.find((candidate) => candidate.id === artifactId));
  } else if (req.method === 'DELETE' && artifactId) {
    artifacts.set(set.name, list.filter((artifact) => artifact.id !== artifactId));
    noContent(res);
  } else {
    await writeArtifact(req, res, pathname, helpers, list, artifactId);
  }

  return true;
}

export async function handleArtifactsRequest(
  req: IncomingMessage,
  res: ServerResponse,
  requestUrl: URL,
  helpers: ArtifactHelpers,
): Promise<boolean> {
  const { pathname } = requestUrl;

  if (req.method === 'POST' && pathname === '/__mock/artifacts/reset') {
    reset(artifactSetNamed(requestUrl.searchParams.get('set') ?? ''));
    noContent(res);
    return true;
  }

  if (req.method === 'POST' && pathname === '/tournaments/artifacts/files') {
    if (!helpers.sendOverride(res, pathname)) await sendUpload(req, res, helpers);
    return true;
  }

  const match = /^\/tournaments\/([^/]+)\/(artifacts|squads)(?:\/([^/]+))?(\/file)?$/.exec(pathname);
  const set = match && setOfTournament(match[1]);
  if (match && set) return handleSetRequest(req, res, pathname, helpers, set, match);

  // Every tournament page asks for its files, so a tournament outside the sets has none.
  if (req.method !== 'GET' || match?.[2] !== 'artifacts' || match[3]) return false;
  if (!helpers.sendOverride(res, pathname)) helpers.sendJson(res, { items: [], totalItems: 0 });
  return true;
}
