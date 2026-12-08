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

async function submitScore(db, body) {
  const { playerId, sequence, packet, tag } = body;
  if (!Number.isSafeInteger(playerId) || playerId < 1 || !Number.isSafeInteger(sequence) || sequence < 1 ||
      typeof packet !== "string" || packet.length > 512 || typeof tag !== "string" || tag.length !== 44)
    throw new HttpError(400, "Invalid submission");
  const player = await db.prepare("SELECT score_key FROM players WHERE id=?").bind(playerId).first();
  if (!player?.score_key) throw new HttpError(401, "Invalid submission key");
  let data;
  try {
    const decode = s => Uint8Array.from(atob(s), c => c.charCodeAt(0));
    const raw = Uint8Array.from(player.score_key.match(/../g), pair => parseInt(pair, 16));
    const hmac = (hash, bytes, usage) => crypto.subtle.importKey("raw", bytes, {name: "HMAC", hash}, false, [usage]);
    const root = await hmac("SHA-512", raw, "sign");
    const keys = new Uint8Array(await crypto.subtle.sign("HMAC", root, new TextEncoder().encode("score-v1/" + sequence)));
    const bytes = decode(packet);
    const mac = await hmac("SHA-256", keys.slice(32), "verify");
    if (!await crypto.subtle.verify("HMAC", mac, decode(tag), bytes)) throw new Error();
    const aes = await crypto.subtle.importKey("raw", keys.slice(0, 32), "AES-CBC", false, ["decrypt"]);
    const plain = await crypto.subtle.decrypt({name: "AES-CBC", iv: bytes.slice(0, 16)}, aes, bytes.slice(16));
    data = JSON.parse(new TextDecoder().decode(plain));
  } catch { throw new HttpError(400, "Invalid authenticated score"); }
  if (!Number.isInteger(data?.score) || data.score < 0 || data.score > MAX_SCORE ||
      typeof data.id !== "string" || !/^[a-f0-9]{32}$/.test(data.id))
    throw new HttpError(400, "Invalid score");
  const [, receipt, state] = await db.batch([
    db.prepare("INSERT INTO score_submissions (player_id,submission_id,sequence,score) " +
      "SELECT id,?,?,? FROM players WHERE id=? AND submit_count=? ON CONFLICT DO NOTHING")
      .bind(data.id, sequence, data.score, playerId, sequence - 1),
    db.prepare("SELECT score FROM score_submissions WHERE player_id=? AND submission_id=?").bind(playerId, data.id),
    db.prepare("SELECT submit_count AS submitCount FROM players WHERE id=?").bind(playerId)
  ]);
  if (receipt.results[0]?.score !== data.score) throw new HttpError(409, "Submission conflict");
  return state.results[0];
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
  if (pathname === "/scores" && method === "POST") return submitScore(env.DB, await readBody(request));
  const token = /^Bearer ([a-f0-9-]{72})$/.exec(request.headers.get("Authorization") ?? "")?.[1];
  if (!token) throw new HttpError(401, "Player authentication required");
  const player = await env.DB.prepare("SELECT id FROM players WHERE token_hash=?").bind(await digest(token)).first();
  if (!player) throw new HttpError(401, "Unknown player");
  if (pathname === "/me" && method === "GET") {
    const [, state] = await env.DB.batch([
      env.DB.prepare("UPDATE players SET score_key=hex(randomblob(32)) WHERE id=? AND score_key IS NULL").bind(player.id),
      env.DB.prepare("SELECT id AS playerId, submit_count AS submitCount, score_key AS scoreKey FROM players WHERE id=?").bind(player.id)
    ]);
    return state.results[0];
  }
  if (pathname === "/me" && method === "PATCH") {
    const nickname = nicknameOf(await readBody(request));
    await env.DB.prepare("UPDATE players SET nickname=? WHERE id=?").bind(nickname, player.id).run();
    return { nickname };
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
