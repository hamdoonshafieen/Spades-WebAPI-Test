import { online, MatchQueue } from "../src/online.js";
import { GameRoom as Room } from "../src/gameRoom.js";
import { legal } from "../src/game.js";

export { MatchQueue };
// Exercise the socket lifecycle independently from D1 (covered by SQLite tests).
export class GameRoom extends Room {
  constructor(ctx,env) {
    super(ctx,{...env,DB:{
      prepare: () => ({bind: (...args) => args}),
      batch: async rows => { if (rows.length !== 8) throw Error("Expected four results"); }
    }});
  }
}

const check = (condition,description) => { if (!condition) throw Error(description); };
const delay = ms => new Promise(resolve => setTimeout(resolve,ms));
async function connect(env, id, action="find",room="") {
  const request = new Request("https://game/api/online?name=Guest"+id+"&avatar="+id+
    "&mode=quick&action="+action+"&room="+room,
    {headers: { Upgrade:"websocket", "X-Spades-Guest": String(id).repeat(32) }});
  const response = await online(request,env);
  const ws = response.webSocket;
  check(ws,"Failed upgrade: " + response.status);
  ws.accept();
  const states = [];
  ws.addEventListener("message",e => { states.push(JSON.parse(e.data)); });
  async function wait(predicate) {
    for (let i=0;i<200;i++) {
      const state = states.find(predicate);
      if (state) return state;
      await delay(20);
    }
    throw Error("Missing snapshot " + id + ": " + JSON.stringify(states.at(-1)));
  }
  return {ws,wait};
}

export default {
  async test(ctrl,env) {
    const a = await connect(env,1);
    const b = await connect(env,2);
    const c = await connect(env,3);
    const d = await connect(env,4);
    const all = [a,b,c,d];
    const hands = await Promise.all(all.map(x => x.wait(s => s.phase==="bid")));
    check(new Set(hands.flatMap(s => s.hand)).size===28,"private hands");
    check(hands.every(s=>s.room===hands[0].room && s.hand.length===7),"queue");
    const send = (x,value) => x.ws.send(JSON.stringify({type:"bid",value,version:hands[0].version}));
    send(a,6);
    send(b,2);
    const bid = await a.wait(s=>s.bids?.[1]===2);
    check(bid.bids[0]===-1,"forged seat");
    b.ws.close(1000,"pause");
    await a.wait(s=>s.players?.[1]?.online===false);
    const back = await connect(env,2,"resume",bid.room);
    const resumed = await back.wait(s=>s.phase==="bid");
    check(resumed.seat===1 && String(resumed.hand)===String(hands[1].hand),"reconnect");
    all[1] = back;
    let snapshot = resumed;
    for (let i=0;i<40 && snapshot.phase!=="done";i++) {
      const {turn,version,phase} = snapshot;
      const sender = all[turn];
      const own = await sender.wait(s=>s.version===version);
      if (phase !== "collect") {
        const hands = [];
        hands[turn] = own.hand;
        const value = phase==="bid" ? 1 : legal({...own,hands})[0];
        sender.ws.send(JSON.stringify({type:phase,value,version}));
      }
      snapshot = await a.wait(s=>s.version>version);
    }
    check(snapshot.phase==="done" && snapshot.saved,"server completion");
    for (const x of all) x.ws.send(JSON.stringify({type:"again",version:snapshot.version}));
    await a.wait(s=>s.match && s.match!==snapshot.match && s.phase==="bid");
    const host = await connect(env,5,"create");
    const invite = await host.wait(s=>s.invite);
    const guest = await connect(env,6,"join",invite.room);
    await host.wait(s=>s.players.length===2);
    host.ws.send(JSON.stringify({type:"start",version:0}));
    const dealt = await guest.wait(s=>s.phase==="bid");
    check(dealt.players[2].bot && dealt.players[3].bot,"private fill");
    for (const x of [a,back,c,d,host,guest]) x.ws.close(1000,"end");
  }
};
