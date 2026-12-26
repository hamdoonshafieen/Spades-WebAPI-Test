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

## Scene generation

The saved scene is ready to open directly. **Tools → Spades → Build Demo Scene** regenerates the scene, card prefab and sprite library from the [editor scripts](../Assets/Spades/Scripts/Editor). Regeneration replaces scene customizations, restores the demo URL and switches recording off.

[Multiplayer](MULTIPLAYER.md) · [Back to the project](../README.md)
