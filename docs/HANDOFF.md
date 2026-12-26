# Technical handoff

- Open the saved scene first. Tools → Spades → Build Demo Scene rewrites the scene, card prefab and sprite library. It resets the API URL and disables playtest recording. Save custom changes separately.
- Install Android Build Support, SDK, NDK and OpenJDK. With the editor closed run `bash scripts/build-android.sh` on Linux. Set UNITY_EDITOR for a nonstandard path. The script requires Python 3 and runs EditMode before building Builds/Spades.apk. Use `bash scripts/build-android.sh aab` for a Play Store bundle that allows device-specific delivery of native libraries. Both outputs use lossless LZ4HC player data compression.
- Smoke-test Quick → rematch → menu → Classic. Verify bid limits, timer pause, legal highlights, trick collection, score details, portraits and audio. Check draw handling and leaderboard retry on a test instance. Confirm Quick never posts to /api/matches.
- Apply [Worker setup](../worker/README.md) before a recorded pilot. Test network loss. Check [profiling](PERFORMANCE.md) and [playtest](PLAYTESTS.md) records before making a release decision.
- Run `python3 scripts/package-demo.py` with Python 3.10+ for a source-only Builds/Spades-Demo.zip. The archive includes the public demo URL and Worker template. It excludes credentials, caches and Git history.

## Before wider distribution

Scores and samples are client claims. Competitive play needs authenticated identity, submission limits and server-verified results. A multiplayer implementation must protect hidden hands and validate moves on the authority. The current room model is a local experiment.

Keep the [DOTween notice](../Assets/Plugins/Demigiant/DOTween/readme.txt) with the dependency and confirm redistribution terms before publishing. The removed Cartoon FX pack is still present in earlier Git commits. Use a reviewed clean export for a new public repository if history should stay private.
