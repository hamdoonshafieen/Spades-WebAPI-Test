# Mobile profiling record

The mobile target is 60 fps, a 16.7 ms frame budget. No phone measurements have been collected. Pooled card views, cached waits, reusable bot buffers and a shared portrait atlas are implementation choices to verify.

Use a Development Build with Unity Profiler connected and Deep Profiling off. Record device, OS, build revision, resolution and refresh rate. Warm up one match. Capture the menu, opening deal, fourth-card collection, score overlay and celebration. Repeat ten rematches and compare memory snapshots after returning to the menu.

| Capture | CPU p95 ms | GPU p95 ms | GC bytes/frame | Batches | Peak memory |
|---|---|---|---|---|---|
| Menu | | | | | |
| Deal and play | | | | | |
| Results and rematch | | | | | |

Check notches and bottom gestures, pause during a bid, resume after 30 seconds and verify time remains. Inspect allocations from text updates and UI mesh rebuilds. Repeat on a lower-end phone. Compare battery and frame pacing over 15 minutes at fixed brightness, then record the release APK size. Attach before/after captures for any performance claim.
