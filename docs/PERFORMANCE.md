# Mobile rendering and memory

The [game controller](../Assets/Spades/Scripts/Runtime/SpadesGameController.cs) targets 60 fps on mobile, a frame budget of approximately 16.7 ms. Sustained device frame rates still need measurement during the opening deal, trick collection and rematches.

| Area | Implementation | Purpose |
|---|---|---|
| Cards | [CardTablePresenter](../Assets/Spades/Scripts/Runtime/Cards/CardTablePresenter.cs) returns collected cards to a pool | Reuse views across tricks and hands |
| Card effects | [TableEffects](../Assets/Spades/Scripts/Runtime/Effects/TableEffects.cs) shares one shadow mesh across the hand and samples the throw curve for the trail | Keep the trail independent of frame rate and reuse mesh buffers across plays |
| Portraits | [Portrait styles](../Assets/Spades/UI/Spades.uss) sample a shared 6×6 atlas | Draw one circular portrait or the full picker from the same texture |
| Rankings | [Rankings.uxml](../Assets/Spades/UI/Rankings.uxml) defines ten reusable rows | Refresh text and portraits without rebuilding the hierarchy |
| Bots | [SpadesBot](../Assets/Spades/Scripts/Core/SpadesBot.cs) works with reusable player views | Limit temporary allocations during repeated decisions |
| Rendering | URP mobile settings disable HDR, 3D shadows, post-processing and camera texture copies | Avoid rendering work that adds little to a flat card table |

## Android imports

| Assets | Import settings |
|---|---|
| Four deck sheets | ETC2 RGB, max size 1008, mipmaps off |
| Portrait atlas | ETC2 RGB, max size 1024 |
| Suit atlas and chip stack | ETC2 RGBA, max sizes 512 and 256 respectively, mipmaps on |
| Deck unlock, match win and loss, spades broken and trick win | Vorbis quality 0.82, decompressed on load |

The deck sheets have a 5:7 aspect ratio. A 1008-pixel limit produces 720 × 1008 textures with both axes divisible by four. At 1024 Unity rounded the width to 731 and imported uncompressed RGB24. Keep mipmaps off on these non-power-of-two sheets and check the actual imported format after changing the artwork or importer settings.

## Texture memory check

With Android selected in Unity 6000.7.0f1, I summed `Profiler.GetRuntimeMemorySizeLong` for the seven imported textures. Each row includes Editor overhead. The figures describe this set of assets only.

| Texture group | Earlier imports | Current imports |
|---|---:|---:|
| Four deck sheets | 22.83 MiB | 2.77 MiB |
| Portrait atlas | 9.00 MiB | 1.00 MiB |
| Suit atlas | 2.67 MiB | 0.67 MiB |
| Chip stack | 0.67 MiB | 0.17 MiB |
| **Total** | **≈35.2 MiB** | **≈4.6 MiB** |

To repeat the current measurement, load the five PNGs in [Decks](../Assets/Spades/Art/Decks), [Profiles.png](../Assets/Spades/Art/Profiles.png) and [chip_stack.png](../Assets/Spades/Art/UI/chip_stack.png) as Texture2D assets. Sum the byte counts before rounding and divide by 1,048,576. The next check is to profile a physical device during a full deal, trick collection and a rematch.

## Android packaging

The [Android build](HANDOFF.md) uses lossless LZ4HC compression for player data. This changes how the build stores data without reducing texture resolution or audio fidelity. The APK supports direct installation. The Android App Bundle supports device-specific delivery.

[Architecture](ARCHITECTURE.md) · [Back to the project](../README.md)
