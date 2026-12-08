import { test } from "node:test";
import assert from "node:assert/strict";
import { createCipheriv, createHmac, randomBytes } from "node:crypto";
import { readFile } from "node:fs/promises";
import { getPlatformProxy } from "wrangler";
import worker from "../src/worker.js";

test("anonymous player, first zero, personal best, rename, pinned rank and tied pagination", async () => {
  const proxy = await getPlatformProxy({ persist: false, remoteBindings: false });
  try {
    const env = proxy.env;
    const migration = await readFile(new URL("../migrations/0001_players.sql", import.meta.url), "utf8");
    for (const sql of migration.split(";").map(s => s.trim()).filter(Boolean)) await env.DB.prepare(sql).run();
    const upgrade = await readFile(new URL("../migrations/0002_score_submissions.sql", import.meta.url), "utf8");
    for (const sql of upgrade.split(/;\s*(?=ALTER|CREATE)/)) await env.DB.prepare(sql.trim()).run();
    const call = (path, method = "GET", body, token, origin) => worker.fetch(new Request("https://game.test" + path, {
      method,
      headers: { ...(token && {Authorization: "Bearer " + token}), ...(origin && {Origin: origin}) },
      body: body === undefined ? undefined : JSON.stringify(body)
    }), env);
    const { token } = await (await call("/players", "POST", { nickname: "토끼" })).json();
    assert.ok(token);
    assert.equal((await call("/ranking")).status, 401);
    assert.equal((await call("/health", "GET", undefined, undefined, "https://other.test")).status, 403);
    assert.equal((await call("/scores", "OPTIONS", undefined, undefined, "http://localhost:8080")).status, 204);
    const rank = async (cursor = "") => (await call("/ranking" + cursor, "GET", undefined, token)).json();
    assert.equal((await rank()).mine, null);
    const me = async () => (await call("/me", "GET", undefined, token)).json();
    const state = await me();
    assert.equal(state.submitCount, 0);
    function packet(sequence, score, id = randomBytes(16).toString("hex")) {
      const keys = createHmac("sha512", Buffer.from(state.scoreKey, "hex")).update("score-v1/" + sequence).digest();
      const iv = randomBytes(16);
      const cipher = createCipheriv("aes-256-cbc", keys.subarray(0, 32), iv);
      const bytes = Buffer.concat([iv, cipher.update(JSON.stringify({id, score})), cipher.final()]);
      return {playerId: state.playerId, sequence, packet: bytes.toString("base64"),
        tag: createHmac("sha256", keys.subarray(32)).update(bytes).digest("base64")};
    }
    const send = body => call("/scores", "POST", body);
    let sequence = 0;
    let firstPacket;
    for (const score of [0, 1200, 800, 1200]) {
      const body = packet(++sequence, score);
      firstPacket ??= body;
      assert.equal((await send(body)).status, 200);
      assert.equal((await me()).submitCount, sequence);
      assert.equal((await rank()).mine.score, score === 0 ? 0 : 1200);
    }
    assert.equal((await send(firstPacket)).status, 200);
    assert.equal((await send(packet(4, 3000))).status, 409);
    assert.equal((await send({...packet(4, 3000), sequence: 5})).status, 400);
    assert.equal((await send(packet(5, -1))).status, 400);
    assert.equal((await me()).submitCount, 4);
    assert.deepEqual((await Promise.all([send(packet(5, 1)), send(packet(5, 2))])).map(r => r.status).sort(), [200, 409]);
    assert.equal((await me()).submitCount, 5);
    assert.equal((await call("/scores", "POST", { score: -1 }, token)).status, 400);
    assert.equal((await call("/me", "PATCH", { nickname: "새이름" }, token)).status, 200);
    await env.DB.batch(Array.from({length: 30}, (_, i) => env.DB.prepare(
      "INSERT INTO players (token_hash,nickname,best) VALUES (?,?,?)").bind("seed" + i, "동점" + i, 2500)));
    const first = await rank();
    assert.equal(first.mine.rank, 31);
    assert.equal(first.mine.nickname, "새이름");
    assert.equal(first.rows.length, 25);
    const second = await rank("?cursor=" + encodeURIComponent(first.next));
    assert.equal(second.next, "");
    const combined = [...first.rows, ...second.rows];
    assert.equal(new Set(combined.map(p => p.id)).size, 31);
    assert.deepEqual(combined.map(p => p.rank), Array.from({length: 31}, (_, i) => i + 1));
  } finally { await proxy.dispose(); }
});
