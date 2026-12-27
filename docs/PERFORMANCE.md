# Mobile rendering and memory

The [game controller](../Assets/Spades/Scripts/Runtime/SpadesGameController.cs) targets 60 fps on mobile, a frame budget of approximately 16.7 ms. The main bursts of table activity occur during the opening deal, trick collection and rematches.

| Area | Implementation | Purpose |
|---|---|---|
| Cards | [CardTablePresenter](../Assets/Spades/Scripts/Runtime/Cards/CardTablePresenter.cs) returns collected cards to a pool | Reuse views across tricks and hands |
| Card effects | [TableEffects](../Assets/Spades/Scripts/Runtime/Effects/TableEffects.cs) shares one shadow mesh across the hand and samples the throw curve for the trail | Keep the trail independent of frame rate and reuse mesh buffers across plays |
| Portraits | [Portrait styles](../Assets/Spades/UI/Spades.uss) sample a shared 6×6 atlas | Draw one circular portrait or the full picker from the same texture |
| Rankings | [Rankings.uxml](../Assets/Spades/UI/Rankings.uxml) defines ten reusable rows | Refresh text and portraits without rebuilding the hierarchy |
| Bots | [SpadesBot](../Assets/Spades/Scripts/Core/SpadesBot.cs) works with reusable player views | Limit temporary allocations during repeated decisions |
| Rendering | URP mobile settings disable HDR, 3D shadows, post-processing and camera texture copies | Avoid rendering work that adds little to a flat card table |

## Android packaging

The [Android build](HANDOFF.md) uses lossless LZ4HC compression for player data. This changes how the build stores data without reducing texture resolution or audio fidelity. The APK supports direct installation. The Android App Bundle supports device-specific delivery.

[Architecture](ARCHITECTURE.md) · [Back to the project](../README.md)
