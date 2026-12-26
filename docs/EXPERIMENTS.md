# Calibrating bids for a seven-trick game

Could the Classic bidding policy work with a shorter deck? I compared two policies on the same 1,000 Quick deals. Only the bid estimate changed.

## Why the bid limit matters

The first simulation exposed a team bidding more tricks than existed. Every Quick player must bid at least one, so the rules reserve one trick for a partner who has yet to bid. The picker, bots and engine share this limit. With only seven tricks, the ten-bag penalty cannot occur.

## Paired simulation

[QuickTests](../Assets/Spades/Tests/EditMode/QuickTests.cs) runs seeds −500 through 499 twice. Four bots use identical card-play logic. The control clamps the Classic bid estimate to the legal Quick range. The candidate discounts side-suit strength and gives additional weight to spades.

| Bidding policy | Contracts missed out of 2,000 | Miss rate |
|---|---:|---:|
| Classic estimate | 1,168 | 58.4% |
| Quick estimate | 732 | 36.6% |

## Decision

I kept the Quick estimate. It produced **436 fewer missed contracts** across the same 2,000 team bids, a reduction of **21.8 percentage points**.

A conservative bot can also miss fewer contracts by bidding too low. This result measures contract failure frequency in simulated play. The [player experience measures](PLAYTESTS.md) cover session length, comprehension and voluntary replay.

[Design case study](CASE_STUDY.md) · [Back to the project](../README.md)
