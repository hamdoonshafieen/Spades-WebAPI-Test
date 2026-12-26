import { lobby, join, disconnect, expire, command, view } from "./room.js";
import { saveOnline } from "./matches.js";

export const rejected = (status = 400) => new Response("Room unavailable", {status});

// Serialize seat changes, commands and alarms against the same room snapshot.
export class GameRoom {
  constructor(ctx,env) {
    this.ctx = ctx;
    this.db = ctx.storage;
    this.env = env;
  }

  fetch(request) {
    return this.ctx.blockConcurrencyWhile(async () => {
      const q = new URL(request.url).searchParams;
      const action = q.get("action");
      const token = request.headers.get("X-Spades-Guest");
      const now = Date.now();
      let g = await this.db.get("game");
      if (!g) {
        if (!["create","find"].includes(action)) return rejected(404);
        g = lobby(q.get("room"),q.get("mode")==="quick",action==="create",now);
      } else if (action === "create" || (action === "join" && !g.invite) ||
        (action === "find" && (g.invite || g.quick !== (q.get("mode")==="quick"))) ||
        (action === "resume" && !g.players.some(p => p.token === token))) return rejected(409);

      const seat = join(g,{token,name:q.get("name").trim(),avatar:Number(q.get("avatar"))},now);
      if (seat < 0) return rejected(409);
      const connection = crypto.randomUUID();
      g.players[seat].connection = connection;
      const [client,server] = Object.values(new WebSocketPair());
      for (const old of this.ctx.getWebSockets(String(seat))) old.close(1000,"Reconnected");
      this.ctx.acceptWebSocket(server,[String(seat)]);
      server.serializeAttachment({seat,connection});
      await this.commit(g);
      return new Response(null,{status:101,webSocket:client});
    });
  }

  async commit(g) {
    if (g.phase === "closed") {
      for (const ws of this.ctx.getWebSockets()) ws.close(1000,"Room expired");
      await this.db.deleteAlarm();
      await this.db.deleteAll();
      return;
    }
    if (g.phase === "done" && !g.saved) {
      try {
        await saveOnline(this.env.DB,g);
        g.saved = true;
      } catch {
        console.error("Online result pending D1 retry");
      }
    }
    const retry = g.phase === "done" && !g.saved;
    await this.db.transaction(async tx => {
      await tx.put("game",g);
      await tx.setAlarm(retry ? Math.min(Date.now()+5000,g.deadline) : g.deadline);
    });
    for (const ws of this.ctx.getWebSockets()) {
      const {seat,connection} = ws.deserializeAttachment();
      if (g.players[seat]?.connection === connection && ws.readyState === 1)
        ws.send(JSON.stringify(view(g,seat,Date.now())));
    }
  }

  alarm() {
    return this.ctx.blockConcurrencyWhile(async () => {
      const g = await this.db.get("game");
      if (!g) return;
      expire(g,Date.now());
      await this.commit(g);
    });
  }

  webSocketMessage(ws,data) {
    if (data === "ping") { ws.send("pong"); return; }
    if (typeof data !== "string" || data.length > 256) return ws.close(1009,"Invalid packet");
    let msg;
    try { msg = JSON.parse(data); } catch { return ws.close(1007,"Invalid packet"); }
    return this.update(ws,msg || {});
  }

  webSocketClose(ws) { return this.update(ws,null); }
  webSocketError(ws) { return this.update(ws,null); }

  update(ws,msg) {
    return this.ctx.blockConcurrencyWhile(async () => {
      const g = await this.db.get("game");
      const {seat,connection} = ws.deserializeAttachment();
      if (!g || g.players[seat]?.connection !== connection) return;
      if (!msg) {
        delete g.players[seat].connection;
        disconnect(g,seat,Date.now());
      } else if (msg.type === "emote" && Number.isInteger(msg.value) && msg.value >= 0 && msg.value < 4) {
        const attachment = ws.deserializeAttachment();
        if (Date.now() - (attachment.lastEmote ?? 0) < 1000) return;
        ws.serializeAttachment({...attachment,lastEmote:Date.now()});
        for (const peer of this.ctx.getWebSockets())
          if (peer.readyState === 1) peer.send(JSON.stringify({type:"emote",seat,value:msg.value}));
        return;
      } else if (!command(g,seat,msg,Date.now())) {
        ws.send(JSON.stringify(view(g,seat,Date.now())));
        return;
      }
      await this.commit(g);
    });
  }
}
