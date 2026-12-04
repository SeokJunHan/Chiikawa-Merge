import { test } from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { getPlatformProxy } from "wrangler";
import worker from "../src/worker.js";

test("anonymous player, first zero, personal best, rename, pinned rank and tied pagination", async () => {
  const proxy = await getPlatformProxy({ persist: false });
  try {
    const env = proxy.env;
    const migration = await readFile(new URL("../migrations/0001_players.sql", import.meta.url), "utf8");
    for (const sql of migration.split(";").map(s => s.trim()).filter(Boolean)) await env.DB.prepare(sql).run();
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
    for (const score of [0, 1200, 800, 1200]) {
      assert.equal((await call("/scores", "POST", { score }, token)).status, 200);
      assert.equal((await rank()).mine.score, score === 0 ? 0 : 1200);
    }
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
