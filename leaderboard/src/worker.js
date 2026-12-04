const PAGE_SIZE = 25;
const MAX_SCORE = 2147483647;

class HttpError extends Error {
  constructor(status, message) {
    super(message);
    this.status = status;
  }
}

async function readBody(request) {
  let body;
  try { body = await request.json(); }
  catch { throw new HttpError(400, "Invalid JSON"); }
  if (!body || typeof body !== "object") throw new HttpError(400, "Invalid body");
  return body;
}

function nicknameOf(body) {
  const nickname = typeof body.nickname === "string" ? body.nickname.trim().normalize("NFC") : "";
  if (!nickname || [...nickname].length > 16 || /[\p{Cc}\p{Cf}]/u.test(nickname)) {
    throw new HttpError(400, "Use 1 to 16 visible characters");
  }
  return nickname;
}

async function digest(token) {
  const bytes = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(token));
  return Array.from(new Uint8Array(bytes), b => b.toString(16).padStart(2, "0")).join("");
}

async function list(db, playerId, cursor) {
  let filter = "", values = [];
  if (cursor !== null) {
    const parts = /^(\d{1,10}):(\d{1,16})$/.exec(cursor);
    if (!parts || +parts[1] > MAX_SCORE || !Number.isSafeInteger(+parts[2]) || +parts[2] < 1)
      throw new HttpError(400, "Invalid cursor");
    values = [+parts[1], +parts[2]];
    filter = " AND (best,id) < (?,?)";
  }
  // All three reads share a D1 batch transaction, including the pinned player's rank.
  const queries = [
    db.prepare("SELECT id,nickname,best AS score FROM players WHERE best IS NOT NULL" + filter +
      " ORDER BY best DESC,id DESC LIMIT ?").bind(...values, PAGE_SIZE + 1),
    db.prepare("SELECT p.nickname,p.best AS score,1 + (SELECT COUNT(*) FROM players WHERE best IS NOT NULL AND (best,id) > (p.best,p.id)) AS rank FROM players p WHERE p.id=? AND p.best IS NOT NULL").bind(playerId)
  ];
  if (values.length) queries.push(db.prepare(
    "SELECT COUNT(*) AS n FROM players WHERE best IS NOT NULL AND (best,id) >= (?,?)").bind(...values));
  const [page, own, before] = await db.batch(queries);
  const rows = page.results.slice(0, PAGE_SIZE);
  const last = rows.at(-1);
  return {
    rows: rows.map((row, i) => ({ ...row, rank: (before?.results[0].n ?? 0) + i + 1 })),
    mine: own.results[0] ?? null,
    next: page.results.length > PAGE_SIZE ? last.score + ":" + last.id : ""
  };
}

async function route(request, env) {
  const { pathname, searchParams } = new URL(request.url);
  const method = request.method;
  if (pathname === "/health" && method === "GET") {
    await env.DB.prepare("SELECT id FROM players LIMIT 1").all();
    return { ok: true };
  }
  if (pathname === "/players" && method === "POST") {
    const nickname = nicknameOf(await readBody(request));
    const token = crypto.randomUUID() + crypto.randomUUID();
    await env.DB.prepare("INSERT INTO players (nickname,token_hash) VALUES (?,?)")
      .bind(nickname, await digest(token)).run();
    return { token, nickname };
  }
  const token = /^Bearer ([a-f0-9-]{72})$/.exec(request.headers.get("Authorization") ?? "")?.[1];
  if (!token) throw new HttpError(401, "Player authentication required");
  const player = await env.DB.prepare("SELECT id FROM players WHERE token_hash=?").bind(await digest(token)).first();
  if (!player) throw new HttpError(401, "Unknown player");
  if (pathname === "/me" && method === "PATCH") {
    const nickname = nicknameOf(await readBody(request));
    await env.DB.prepare("UPDATE players SET nickname=? WHERE id=?").bind(nickname, player.id).run();
    return { nickname };
  }
  if (pathname === "/scores" && method === "POST") {
    const { score } = await readBody(request);
    if (!Number.isInteger(score) || score < 0 || score > MAX_SCORE) throw new HttpError(400, "Invalid score");
    await env.DB.prepare("UPDATE players SET best=? WHERE id=? AND (best IS NULL OR best < ?)")
      .bind(score, player.id, score).run();
    return { ok: true };
  }
  if (pathname === "/ranking" && method === "GET") return list(env.DB, player.id, searchParams.get("cursor"));
  throw new HttpError(404, "Unknown endpoint");
}

export default {
  async fetch(request, env) {
    const origin = request.headers.get("Origin");
    const headers = { "Cache-Control": "no-store", Vary: "Origin" };
    if (origin) {
      const allowed = (env.ALLOWED_ORIGINS ?? "").split(",").map(s => s.trim());
      if (!allowed.includes(origin)) return new Response("Origin not configured", { status: 403, headers });
      headers["Access-Control-Allow-Origin"] = origin;
      headers["Access-Control-Allow-Methods"] = "GET, POST, PATCH, OPTIONS";
      headers["Access-Control-Allow-Headers"] = "Authorization, Content-Type";
    }
    if (request.method === "OPTIONS") return new Response(null, { status: 204, headers });
    try { return Response.json(await route(request, env), { headers }); }
    catch (error) {
      if (!(error instanceof HttpError)) console.error("Leaderboard operation failed", error.message);
      return Response.json({ error: error instanceof HttpError ? error.message : "Database unavailable" },
        { status: error instanceof HttpError ? error.status : 503, headers });
    }
  }
};
