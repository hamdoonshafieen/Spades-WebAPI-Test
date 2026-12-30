import test from "node:test";
import assert from "node:assert/strict";
import { DatabaseSync } from "node:sqlite";
import { readFileSync } from "node:fs";
import { legal, move, score, winningPlay } from "../src/game.js";
import { lobby, join, command, disconnect, expire, view } from "../src/room.js";
import { saveOnline, onlineRanks } from "../src/matches.js";
import { online } from "../src/online.js";

const guest = n => ({name:"Guest"+n, token:"private"+n, avatar:n});
function create(quick=true) {
  const g = lobby("1234ABCD",quick,false,0);
  join(g,guest(1),0);
  return g;
}

test("the public deadline fills empty seats and does not leak the remaining deal", () => {
  const g = create();
  expire(g,14999);
  assert.equal(g.phase,"lobby");
  expire(g,15000);
  const sample = view(g,0,15001);
  assert.equal(sample.players.filter(x=>x.bot).length,3);
  assert.equal(sample.hand.length,7);
  assert.ok(!JSON.stringify(sample).includes("private"));
  assert.equal(sample.hands,undefined);
  assert.equal(join(g,guest(2),15001),-1);
  const version = g.version;
  expire(g,15000);
  assert.equal(g.version,version);
  expire(g,g.deadline);
  assert.equal(g.turn,2);
});

test("Quick and Classic match solo bot pacing and preserve human deadlines", () => {
  for (const quick of [true,false]) {
    const g = create(quick);
    let now = g.deadline;
    expire(g,now);
    // The first three seats to bid and play are bots. Seat zero is human.
    for (const phase of ["bid","play"]) {
      for (const seat of [1,2,3,0]) {
        assert.equal(g.phase,phase);
        assert.equal(g.turn,seat);
        now += seat === 0 ? (quick ? 10000 : 20000) : 580;
        assert.equal(g.deadline,now);
        expire(g,now);
      }
    }
    assert.equal(g.deadline,now + 1400);
    expire(g,now + 1399);
    assert.equal(g.phase,"collect");
    expire(g,now + 1400);
    assert.equal(g.phase,"play");
  }
});

test("private owner starts, stale moves fail and reconnect restores the same seat", () => {
  const g = lobby("1234ABCD",true,true,0);
  join(g,guest(1),0);
  join(g,guest(2),0);
  assert.equal(command(g,1,{type:"start",version:0},1),false);
  assert.ok(command(g,0,{type:"start",version:0},1));
  const bid = {type:"bid",version:g.version,value:3};
  assert.equal(command(g,0,bid,4),false);
  disconnect(g,1,8);
  assert.equal(command(g,1,bid,9),false);
  assert.equal(join(g,guest(2),12),1);
  assert.ok(command(g,1,bid,13));
  assert.equal(command(g,1,bid,14),false);
  assert.equal(command(g,0,{...bid,version:g.version},g.deadline),false);
});

test("only legal cards and bids are accepted and spades beat the lead", () => {
  const g = create();
  expire(g,g.deadline);
  assert.ok(!move(g,1,"bid",0));
  assert.ok(move(g,1,"bid",6));
  assert.ok(move(g,2,"bid",1));
  assert.ok(!move(g,3,"bid",2));
  const s = {phase:"play",turn:0,trick:[],hands:[[6,21,50]],broken:false};
  assert.deepEqual(legal(s),[6,21]);
  s.trick.push({seat:3,card:7});
  assert.ok(!move(s,0,"play",50));
  assert.ok(!move(s,0,"play",8));
  assert.ok(move(s,0,"play",6));
  assert.equal(winningPlay([...s.trick,{seat:1,card:39}]).seat,1);
});

test("both modes finish with 52 or 28 unique cards per hand", () => {
  for (const quick of [false,true]) for (let n=0;n<100;n++) {
    const g = create(quick);
    expire(g,g.deadline);
    let steps = 0;
    while (g.phase!=="done") {
      assert.ok(++steps<5000);
      if (g.phase==="bid" && g.bids.every(b=>b===-1)) {
        const deck = g.hands.flat();
        assert.equal(new Set(deck).size,quick?28:52);
        if (quick) assert.ok(deck.every(id=>id%13>=6));
      }
      expire(g,g.deadline);
    }
    if (quick) assert.equal(g.handNumber,1);
    else assert.ok(Math.max(...g.scores)>=250);
    assert.equal(g.tricks.reduce((a,b)=>a+b),quick?7:13);
  }
});

test("Nil, missed contracts, extra tricks and bag penalties agree with Unity", () => {
  for (const [a,b,c,d,bags,net,left] of [
    [0,0,3,4,9,31,0],[0,1,4,3,0,-140,0],[0,2,0,1,9,-300,2],[2,3,1,2,0,32,2]
  ]) {
    const t = score({bids:[a,0,c,0],tricks:[b,0,d,0],bags:[bags,0]},0);
    assert.deepEqual([t.net,t.bags],[net,left]);
  }
});

test("only completed server results reach separate per-mode rankings, exactly once",async t => {
  const db = new DatabaseSync(":memory:");
  t.after(()=>db.close());
  db.exec(readFileSync(new URL("../schema.sql",import.meta.url),"utf8"));
  const adapter = {
    prepare:sql=>({bind:(...args)=>({
      run:()=>db.prepare(sql).run(...args),
      all:()=>({results:db.prepare(sql).all(...args)})
    })}),
    batch:rows=>rows.map(r=>r.run())
  };
  const g = create();
  join(g,guest(2),1);
  while (g.phase!=="done") expire(g,g.deadline);
  await saveOnline(adapter,g);
  await saveOnline(adapter,g);
  assert.deepEqual(await onlineRanks(adapter,"classic"),[]);
  const results = await onlineRanks(adapter,"quick");
  assert.equal(results.length,2);
  assert.equal(results.find(r=>r.playerName==="Guest2").avatarId,3);
  assert.ok(results.every(r=>r.matchesPlayed===1));
  assert.equal(db.prepare("SELECT COUNT(*) AS n FROM matches").get().n,0);
  g.saved = true;
  const vote = {type:"again",version:g.version};
  const id = g.match;
  assert.ok(command(g,0,vote,g.deadline-1));
  assert.equal(g.match,id);
  assert.ok(command(g,1,vote,g.deadline-1));
  assert.notEqual(g.match,id);
});

test("invalid handshake cannot allocate a queue",async () => {
  const req = new Request("https://local/api/online?mode=quick&action=find&name=Joe&avatar=1");
  assert.equal((await online(req,{})).status,400);
});

test("the last human can resume before expiry and a departed seat is a bot on rematch", () => {
  const g = create();
  join(g,guest(2),100);
  expire(g,g.deadline);
  disconnect(g,0,15001);
  disconnect(g,1,15002);
  assert.equal(g.deadline,75002);
  assert.equal(join(g,guest(1),20000),0);
  assert.ok(g.deadline < 31000);
  while (g.phase !== "done") expire(g,g.deadline);
  g.saved = true;
  command(g,0,{type:"again",version:g.version},g.deadline-1000);
  assert.equal(g.players[1].token,undefined);
  assert.equal(g.phase,"bid");
});
