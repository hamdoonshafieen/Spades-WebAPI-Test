import { online } from "./online.js";
export { GameRoom } from "./gameRoom.js";
export { MatchQueue } from "./online.js";
import { validSample, saveSample } from "./playtests.js";
import { leaderboard, onlineRanks, saveMatch } from "./matches.js";
import { validateMatchPayload } from "./validation.js";

const CORS_HEADERS = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type",
};

function jsonResponse(data, status = 200) {
  return new Response(JSON.stringify(data), {
    status,
    headers: {
      "Content-Type": "application/json; charset=utf-8",
      ...CORS_HEADERS,
    },
  });
}

export default {
  async fetch(request, env) {
    if (request.method === "OPTIONS") {
      return new Response(null, { status: 204, headers: CORS_HEADERS });
    }

    const url = new URL(request.url);
    const path = url.pathname.replace(/\/+$/, "");
    if (path === "/api/online") return online(request,env);

    if (request.method === "GET" && (path === "" || path === "/health")) {
      return jsonResponse({ ok: true, service: "spades-leaderboard-api" });
    }

    if (request.method === "GET" && path === "/api/leaderboard") {
      try {
        const mode = url.searchParams.get("online");
        if (mode === "quick" || mode === "classic")
          return jsonResponse({ entries: await onlineRanks(env.DB,mode) });
        return jsonResponse({ entries: await leaderboard(env.DB) });
      } catch (err) {
        console.error("Leaderboard query failed:", err);
        return jsonResponse({ error: "Database error loading leaderboard." }, 500);
      }
    }

    if (request.method === "POST" && ["/api/matches", "/api/playtests"].includes(path)) {
      const contentType = request.headers.get("content-type") || "";
      if (contentType.split(";")[0].trim().toLowerCase() !== "application/json") {
        return jsonResponse({ error: "Content-Type must be application/json." }, 415);
      }

      let body;
      try {
        body = await request.json();
      } catch {
        return jsonResponse({ error: "Invalid JSON body." }, 400);
      }

      if (path === "/api/playtests") {
        if (!validSample(body)) return jsonResponse({ error: "Invalid sample." }, 400);
        try {
          await saveSample(env.DB, body);
          return jsonResponse({ ok: true });
        } catch {
          return jsonResponse({ error: "Sample storage unavailable." }, 503);
        }
      }

      const validation = validateMatchPayload(body);
      if (!validation.ok) {
        return jsonResponse({ error: validation.error }, 400);
      }

      try {
        const saved = await saveMatch(env.DB, validation.value);
        if (!saved) {
          return jsonResponse({ error: "Match ID already used for a different result." }, 409);
        }
        return jsonResponse({ ok: true, id: saved.id }, saved.created ? 201 : 200);
      } catch (err) {
        console.error("Save match failed:", err);
        return jsonResponse({ error: "Database error saving match." }, 500);
      }
    }

    return jsonResponse({ error: "Not found." }, 404);
  },
};
