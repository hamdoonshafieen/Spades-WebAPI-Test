import { BACKFILL_MS, code } from "./room.js";
import { rejected } from "./gameRoom.js";

const roomId = /^[A-F0-9]{8}$/;
const guestKey = /^[a-f0-9]{32}$/;

export async function online(request, env) {
  const url = new URL(request.url);
  const q = url.searchParams;
  const mode = q.get("mode");
  const action = q.get("action");
  const token = request.headers.get("X-Spades-Guest");
  if (request.headers.get("Upgrade")?.toLowerCase() !== "websocket" ||
      !guestKey.test(token) || !["classic","quick"].includes(mode) ||
      !["find","create","join","resume"].includes(action) ||
      !/^[a-zA-Z0-9 _-]{2,20}$/.test((q.get("name") || "").trim()) ||
      !/^(?:[0-9]|[12][0-9]|3[0-5])$/.test(q.get("avatar"))) return rejected();

  let id = q.get("room");
  if (action === "find") {
    const queue = env.QUEUE.get(env.QUEUE.idFromName(mode));
    id = await (await queue.fetch("https://queue/next")).text();
  } else if (action === "create") id = code();
  if (!roomId.test(id)) return rejected();
  const room = env.ROOMS.get(env.ROOMS.idFromName(id));
  q.set("room",id);
  return room.fetch(new Request(url,request));
}

export class MatchQueue {
  constructor(ctx) { this.ctx = ctx; }
  async fetch() {
    return this.ctx.blockConcurrencyWhile(async () => {
      const db = this.ctx.storage;
      let batch = await db.get("batch");
      const now = Date.now();
      if (!batch || batch.count >= 4 || batch.until <= now)
        batch = {id:code(), count:0, until:now + BACKFILL_MS};
      batch.count++;
      await db.put("batch",batch);
      return new Response(batch.id);
    });
  }
}
