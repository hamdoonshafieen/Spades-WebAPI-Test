# Calibrating bids for a seven-trick game

In Quick, an opponent can run out of a side suit early and trump an otherwise strong card. I tested whether changing the bid estimate would help bot partnerships meet their contracts.

## Method

[QuickTests](../Assets/Spades/Tests/EditMode/QuickTests.cs) plays 1,000 seeded hands twice, once per policy. Both runs use four bots, the same seeds (−500 through 499), the same Quick rules and the same card-selection algorithm. A deal contributes two team contracts per policy. A miss means the team took fewer tricks than it promised.

The control uses the Classic estimate clamped to the legal Quick range. The [Quick policy](../Assets/Spades/Scripts/Core/SpadesBot.cs) multiplies the initial estimate by 0.74 and adds 0.15 per spade before rounding and applying the bid limit. Both policies leave at least one trick for a partner who has yet to bid.

## Result

| Policy | Misses | Team contracts | Miss rate |
|---|---:|---:|---:|
| Classic estimate, Quick limits | 1,139 | 2,000 | 56.95% |
| Quick estimate | 732 | 2,000 | 36.60% |

The Quick estimate produced **407 fewer misses**, a **20.35 percentage point** reduction. I kept the adjustment for Quick. The Classic bidding policy is unchanged.

## Reproduce

In Unity 6000.7.0f1, open **Window → General → Test Runner**, select **EditMode** and run `QuickTests.BotsCompleteOneHandAcrossThousandSeeds`. Look for `Missed contracts per 2000` in the Editor log. The table reports the Unity Editor result, reproduced twice during this review.

For a standalone run with .NET 8, use the repository root.

```sh
dotnet test scripts/CoreTests.csproj --filter FullyQualifiedName~BotsCompleteOneHandAcrossThousandSeeds --logger "console;verbosity=detailed"
```

The test checks that the Quick policy misses fewer contracts. It also checks move legality, hand completion, trick count and the winner. It does not require the exact counts above.

## Limits

More conservative bidding can reduce misses while giving up points. This experiment measures contract failures, not score maximization or human enjoyment. It exercises the local C# bots. The [online bots](../worker/src/game.js) run separate JavaScript logic. A useful follow-up would compare team scores and overtricks on the same seeds, then examine [human playtests](PLAYTESTS.md).

[Design case study](CASE_STUDY.md) · [Back to the project](../README.md)
