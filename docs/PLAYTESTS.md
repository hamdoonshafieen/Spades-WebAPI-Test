# Measuring the first hand

**Status** — This is a study plan. No human completion or replay rates are reported here.

Quick Spades aims to deliver a meaningful partnership decision and a result in under three minutes. The [local session recorder](../Assets/Spades/Scripts/Runtime/Networking/PlaytestMetrics.cs) and [aggregate report](../worker/src/report.js) track each mode separately.

| Question | Measure | Interpretation |
|---|---|---|
| How quickly do players act? | Median time to first manual action, bid and card | First action and first card use time since match start. First bid uses time on the player’s bidding clock. Automatic moves are excluded. |
| Do players reach a result? | Completed matches divided by starts | Confirming **Leave** during a match records abandonment. Opening **Menu** and choosing **Keep Playing** does not. Interrupted sessions remain separate. |
| Does Quick fit a short session? | Median duration of completed games | The local clock excludes app pauses and time spent in the leave prompt. |
| Do players choose another hand? | Immediate rematches divided by completions | Returning to the menu ends the immediate replay opportunity. |

## Decision criteria

The design targets are a median Quick duration under 180 seconds, at least 80% completion and 40% immediate replay. These are decision thresholds. The [bot experiment](EXPERIMENTS.md) reports the measured simulation results separately.

A short session can still feel arbitrary. Two questions help interpret the numbers. What did the bid commit the team to? Which card changed the outcome? If players understand the tradeoff and replay, the format merits expansion. Confusion around bidding points toward clearer feedback. A lack of meaningful decisions points toward reconsidering the deck size.

## Reproduce the report

With the [local Worker database](../worker/README.md#run-locally) initialized, run the following from `worker/`. Use consented local test data. An empty table produces zero starts and unavailable medians.

```sh
npx wrangler d1 execute spades_db --local --command "SELECT * FROM playtests" --json | node report.js
```

The [report](../worker/src/report.js) calculates first-action medians over closed matches with a recorded value. Duration uses completed matches only. Completion includes unresolved starts in the denominator, so a dropped terminal message can lower the observed rate. A session ID identifies an app session, not a unique person.

## Data boundaries

Recording defaults to off. With participant consent, **Record Playtests** enables summaries keyed by random session and match IDs. The payload excludes nicknames, seeds and device identifiers. Leaderboard submissions are independent. A missing final message leaves a start unresolved, so the report keeps that count visible.

[Backend](../worker/README.md) · [Back to the project](../README.md)
