import { start, move, collect, deal, autoMove } from "./game.js";

const BOT_TURN_MS = 580;
const PHASE_DELAY_MS = { collect:1400, between:6500, done:120000 };

export const BACKFILL_MS = 15000;
export const code = () => crypto.randomUUID().slice(0,8).toUpperCase();
export function lobby(id, quick, invite, now) {
  return { id, quick, invite, phase:"lobby", version:0, players:[], turn:-1,
    deadline:now + (invite ? 90000 : BACKFILL_MS) };
}

export function join(g, guest, now) {
  let seat = g.players.findIndex(p => p.token === guest.token);
  if (seat < 0) {
    if (g.phase !== "lobby" || g.players.length >= 4 || now >= g.deadline) return -1;
    seat = g.players.push(guest) - 1;
  }
  if (!g.players.some(p => p.online) && g.resumeDelay !== undefined) {
    g.deadline = now + g.resumeDelay;
    delete g.resumeDelay;
  }
  g.players[seat].online = true;
  if (g.phase === "lobby" && g.players.length === 4) begin(g,now);
  return seat;
}

function begin(g, now) {
  // Drop departed guests before a new deal so a bot cannot earn future
  // rankings on their behalf. Keep connected seats and their partnerships.
  for (let i = 0; i < 4; i++) {
    if (g.players[i]?.online) continue;
    const avatar = Array.from({length:36},(_,i) => i).find(i => !g.players.some(p => p.avatar === i));
    g.players[i] = {name:"Bot " + (i + 1), avatar, online:false};
  }
  start(g);
  advance(g,now);
}

function advance(g,now) {
  g.version++;
  const human = g.players[g.turn].online;
  g.deadline = now + (PHASE_DELAY_MS[g.phase] ?? (human ? (g.quick ? 10000 : 20000) : BOT_TURN_MS));
}

export function command(g,seat,msg,now) {
  if (!g.players[seat]?.online || msg.version !== g.version || now >= g.deadline) return false;
  if (msg.type === "start" && g.phase === "lobby" && g.invite &&
      seat === g.players.findIndex(p => p.online)) {
    begin(g,now);
  } else if (msg.type === "again" && g.phase === "done" && g.saved) {
    if (!g.votes.includes(seat)) g.votes.push(seat);
    if (g.players.every((p,i) => !p.online || g.votes.includes(i))) begin(g,now);
  } else {
    if (!move(g,seat,msg.type,msg.value)) return false;
    advance(g,now);
  }
  return true;
}

// An early or repeated alarm must never advance a second turn.
export function expire(g,now) {
  if (now < g.deadline) return;
  if (g.phase === "done" || !g.players.some(p => p.online)) { g.phase = "closed"; return; }
  if (g.phase === "lobby") return begin(g,now);
  if (g.phase === "between") deal(g);
  else if (g.phase === "collect") collect(g);
  else autoMove(g);
  advance(g,now);
}

export function disconnect(g,seat,now) {
  g.players[seat].online = false;
  if (g.phase === "done") {
    if (g.saved && g.players.some(p => p.online) && g.players.every((p,i) => !p.online || g.votes.includes(i)))
      begin(g,now);
    return;
  }
  if (!g.players.some(p => p.online) && g.phase !== "lobby") {
    g.resumeDelay = Math.max(500,g.deadline - now);
    g.deadline = now + 60000;
  } else if (g.turn === seat && ["bid","play"].includes(g.phase))
    g.deadline = Math.min(g.deadline, now + 4000);
}

export function view(g,seat,now) {
  // Explicit allowlist. Never send the shuffle, another hand or guest credentials.
  return { type:"state", room:g.id, quick:g.quick, invite:g.invite, seat,
    host:g.players.findIndex(p => p.online), version:g.version, phase:g.phase,
    players:g.players.map(p => ({name:p.name, avatar:p.avatar, online:p.online, bot:!p.token})),
    remaining:Math.max(0,g.deadline-now), turn:g.turn, hand:g.hands?.[seat],
    handNumber:g.handNumber, trickNumber:g.trickNumber, bids:g.bids, tricks:g.tricks,
    trick:g.trick, broken:g.broken, scores:g.scores, bags:g.bags, history:g.history,
    winner:g.winner, match:g.match, saved:g.saved, voted:g.votes?.includes(seat) };
}
