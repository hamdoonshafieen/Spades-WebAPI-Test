# Quick Spades experiment

**Question:** Can a new player finish a meaningful partnership game in under three minutes and want to replay it?

Quick changes the deck, timer, Nil rule and match length together. This tests the whole format. A follow-up can change the timer alone if people feel rushed.

## Bot calibration

The first simulation exposed a team bidding more tricks than existed. Since every Quick player must bid at least one, we reserve one for a partner who has yet to bid. The picker, bots and engine share this limit. With only seven tricks a bag penalty cannot occur, so bots keep trying to take extra tricks.

[QuickTests](../Assets/Spades/Tests/EditMode/QuickTests.cs) runs seeds −500 through 499 twice. Four bots use identical card-play logic. The control clamps the Classic bid estimate to the legal Quick range. The candidate discounts side-suit strength and gives additional weight to spades.

| Bidding policy | Contracts missed out of 2,000 | Miss rate |
|---|---:|---:|
| Classic estimate | 1,168 | 58.4% |
| Quick estimate | 732 | 36.6% |

**Decision:** Keep the Quick estimate for the first playtest. The decrease of 21.8 percentage points makes it a useful starting point. Underbidding can also reduce misses. Observe whether people still have reasons to take bidding risks.

## Player decision

Provisional thresholds for a small pilot are median Quick duration below 180 seconds, at least 80% completion, 80% unaided bidding, 40% immediate replay and 60% willing to play again. Record raw counts. Progress to a larger test if these signals align and players can describe a meaningful decision. Iterate on the main point of confusion if people enjoy the format but struggle. Stop if the short deck consistently removes the decisions they value. No player results yet.
