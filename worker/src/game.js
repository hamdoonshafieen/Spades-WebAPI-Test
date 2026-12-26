// Wire card IDs match Spades.Core.Card.Index. Only the server sees the full deal.
const suit = c => Math.floor(c / 13);
const four = value => Array(4).fill(value);

function shuffle(deck) {
  const word = new Uint32Array(1);
  for (let n = deck.length; n > 1; n--) {
    const limit = 2 ** 32 - (2 ** 32 % n);
    do crypto.getRandomValues(word); while (word[0] >= limit);
    const j = word[0] % n;
    [deck[n - 1], deck[j]] = [deck[j], deck[n - 1]];
  }
  return deck;
}

export function deal(g) {
  const deck = shuffle(Array.from({ length: 52 }, (_, i) => i)
    .filter(c => !g.quick || c % 13 >= 6));
  g.handNumber++;
  Object.assign(g, {
    phase: "bid", turn: g.handNumber % 4, bids: four(-1), tricks: four(0),
    broken: false, trick: [], trickNumber: 0,
    hands: four(0).map((_, seat) => deck.filter((_, i) => i % 4 === seat).sort((a,b) => a-b))
  });
}

export function start(g) {
  Object.assign(g, { match: crypto.randomUUID(), handNumber: 0, history: [],
    scores: [0,0], bags: [0,0], winner: -1, votes: [], saved: false });
  deal(g);
}

export function legal(g) {
  const hand = g.hands[g.turn];
  const options = g.trick.length
    ? hand.filter(c => suit(c) === suit(g.trick[0].card))
    : hand.filter(c => g.broken || suit(c) !== 3);
  return options.length ? options : hand;
}

function strength(card, lead) {
  return (suit(card) === 3 ? 26 : suit(card) === lead ? 13 : 0) + card % 13;
}

export function winningPlay(trick) {
  const lead = suit(trick[0].card);
  return trick.reduce((a,b) => strength(a.card,lead) > strength(b.card,lead) ? a : b);
}

function maxBid(g) {
  return g.quick ? 7 - Math.max(1, g.bids[g.turn ^ 2]) : 13;
}

export function move(g, seat, kind, value) {
  if (seat !== g.turn || !Number.isInteger(value)) return false;
  if (kind === "bid" && g.phase === "bid") {
    if (value < (g.quick ? 1 : 0) || value > maxBid(g)) return false;
    g.bids[seat] = value;
    if (!g.bids.includes(-1)) g.phase = "play";
  } else if (kind === "play" && g.phase === "play") {
    if (!legal(g).includes(value)) return false;
    g.hands[seat].splice(g.hands[seat].indexOf(value), 1);
    g.trick.push({seat, card:value});
    if (suit(value) === 3) g.broken = true;
    if (g.trick.length === 4) {
      g.phase = "collect";
      g.turn = winningPlay(g.trick).seat;
      return true;
    }
  } else return false;
  g.turn = (seat + 1) % 4;
  return true;
}

export function score(g, team) {
  let bid = 0, tricks = 0, nil = 0, total = 0;
  for (const seat of [team, team + 2]) {
    total += g.tricks[seat];
    if (g.bids[seat] === 0) nil += g.tricks[seat] ? -100 : 100;
    else {
      bid += g.bids[seat];
      tricks += g.tricks[seat];
    }
  }
  const extras = bid ? Math.max(0, tricks - bid) : total;
  const contract = bid ? (tricks >= bid ? 10 * bid + extras : -10 * bid) : 0;
  const bags = g.bags[team] + extras;
  const penalty = Math.floor(bags / 10) * 100;
  return { bid, tricks, contract, nil, extras, penalty, bags: bags % 10,
    net: contract + nil - penalty };
}

export function collect(g) {
  g.tricks[g.turn]++;
  g.trickNumber++;
  g.trick = [];
  if (g.trickNumber < (g.quick ? 7 : 13)) {
    g.phase = "play";
    return;
  }
  const teams = [score(g,0), score(g,1)];
  g.history.push({teams});
  teams.forEach((t,i) => { g.scores[i] += t.net; g.bags[i] = t.bags; });
  const [a,b] = g.scores;
  if (g.quick || (Math.max(a,b) >= 250 && a !== b)) {
    g.phase = "done";
    g.winner = a === b ? -2 : a > b ? 0 : 1;
  } else g.phase = "between";
}

// Decisions depend only on the active hand and public trick.
export function autoMove(g) {
  const seat = g.turn;
  if (g.phase === "bid") {
    const estimate = g.hands[seat].reduce((n,c) =>
      n + (c % 13 === 12 ? 0.95 : c % 13 === 11 ? 0.5 : 0) + (suit(c) === 3 ? 0.35 : 0), 0);
    return move(g,seat,"bid",Math.min(maxBid(g),Math.max(1,Math.round(estimate * (g.quick ? 0.82 : 1)))));
  }
  const cards = legal(g);
  let card = cards[0];
  if (g.trick.length) {
    const best = winningPlay(g.trick);
    const lead = suit(g.trick[0].card);
    const wins = c => strength(c,lead) > strength(best.card,lead);
    if (g.bids[seat] === 0) card = cards.filter(c => !wins(c)).at(-1) ?? card;
    else if (best.seat !== (seat ^ 2) || g.bids[best.seat] === 0) card = cards.find(wins) ?? card;
  }
  return move(g,seat,"play",card);
}
