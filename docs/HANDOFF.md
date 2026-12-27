# Running and building Spades

Open the repository root in Unity **6000.7.0f1**, load [Spades.unity](../Assets/Spades/Scenes/Spades.unity) and press **Play**. Quick provides the shortest route from bidding to a result. Local play works with **Base Url** cleared on **SpadesServices → SpadesApiClient**.

## Android

The [Linux build script](../scripts/build-android.sh) runs the Unity EditMode suite before invoking the Android build. It uses Python 3 and Unity Android Build Support with SDK, NDK and OpenJDK. With the Editor closed, run either command from the repository root.

| Command | Output |
|---|---|
| `bash scripts/build-android.sh` | `Builds/Spades.apk` |
| `bash scripts/build-android.sh aab` | `Builds/Spades.aab` |

Set `UNITY_EDITOR` to the Unity executable for a custom installation. The script otherwise uses the Unity Hub installation matching [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt).

## Reproducible checks

[GitHub Actions](../.github/workflows/checks.yml) runs the standalone C# suite with .NET 8, the [Worker checks](../worker/README.md) with Node 24 and a source archive check.

```sh
dotnet test scripts/CoreTests.csproj --configuration Release
python3 scripts/package-demo.py
```

The [packager](../scripts/package-demo.py) uses Python 3.10+ and verifies Unity metadata and ZIP integrity. Its output, `Builds/Spades-Demo.zip`, includes the Unity source, project settings, public demo URL, Worker template and [DOTween notice](../Assets/Plugins/Demigiant/DOTween/readme.txt). It excludes local credentials, caches and Git history.

## UI Toolkit workflow

Select **Spades UI** in the saved scene to inspect the UIDocument. Open a template directly in UI Builder to edit it without entering Play Mode.

| Screen | Source |
|---|---|
| Player header, play modes and navigation | [Home.uxml](../Assets/Spades/UI/Home.uxml) |
| Portrait picker and table collection | [Profiles.uxml](../Assets/Spades/UI/Profiles.uxml), [Shop.uxml](../Assets/Spades/UI/Shop.uxml) |
| Matchmaking and leaderboards | [Lobby.uxml](../Assets/Spades/UI/Lobby.uxml), [Rankings.uxml](../Assets/Spades/UI/Rankings.uxml) |
| HUD, seats, hand and bid controls | [Table.uxml](../Assets/Spades/UI/Table.uxml), [Card.uxml](../Assets/Spades/UI/Card.uxml), [Bid.uxml](../Assets/Spades/UI/Bid.uxml) |
| Between hands, results and exit prompt | [Scores.uxml](../Assets/Spades/UI/Scores.uxml), [Results.uxml](../Assets/Spades/UI/Results.uxml), [Leave.uxml](../Assets/Spades/UI/Leave.uxml) |

Keep element names in sync with the [presenters](../Assets/Spades/Scripts/Runtime/UI). The root template uses the `hidden` class for inactive screens. Shared styles live in [Spades.uss](../Assets/Spades/UI/Spades.uss). Check the live bindings, procedural artwork, countdown and card motion in Play Mode. Restart Play Mode after editing the document so all event handlers bind to the updated tree.

## UI checks before an Android build

- On a tall phone and a 16:9 portrait screen, check that the player header and bottom actions clear the safe area. Open the portrait picker and switch between all three leaderboard tabs.
- Preview a locked table, back out and verify that the balance and equipped table stay unchanged. On a test device, buy a table and restart the app to check persistence.
- Play Quick through the results screen and compare the balance change with the [reward table](../README.md#chips-and-table-skins). In Classic, review a completed hand and continue to the next deal.
- Watch a throw from each seat. Check that the trail stays behind the card, the rank stays readable and the winning stack travels to the correct seat. Open **Scores** during a throw to check that effects stay below the dialog.
- Try **Keep Playing** and **Leave** in separate turns. Verify that the solo timer pauses during the prompt and the online clock keeps running.

## Scene generation

The saved scene is ready to open directly. **Tools → Spades → Build Demo Scene** regenerates the scene and sprite library and reconnects the existing UXML assets from the [editor scripts](../Assets/Spades/Scripts/Editor). Regeneration replaces scene customizations, restores the demo URL and switches recording off.

[Multiplayer](MULTIPLAYER.md) · [Back to the project](../README.md)
