# Release report

| Area | Before | After |
|---|---|---|
| Collision | Interrupted layer and trigger changes | Aligned layers, swept checks, roof support and pooled collider reset |
| Performance | Heavy desktop rendering and many separate track renderers | Low WebGL quality, capped DPR, shared static meshes and cached HUD values |
| World | Sparse roadside decoration | Colorful streets, sandstone arches, traffic and golden-hour lighting |
| Characters | Rigid arms and clipping | Five humanoid avatars, wider arm clearance and blended poses |
| Audio | Loud lane cue | Filtered, faded and gain-limited lane cue with a dedicated cooldown |
| Web | Automatic launch and stale asset risk | Board Train gate, cache-busted assets, settings and resume countdown |

## Verification

The six collision cases passed, along with the full-loop and allocation tests. See [PlayMode results](PLAYMODE_TESTS.md).

The local Chromium check observed lane changes, a jump, coin collection, game over and retry. It recorded no uncaught browser errors. The [performance report](PERFORMANCE.md) includes the software-rendered frame sample and geometry estimates.

The audio audit measured the lane source at −24.00 LUFS and −8.62 dBTP. Runtime gain brings it approximately 17.8 dB below the coin cue. The highest clip peak was −1.28 dBTP. See [Audio audit](AUDIO_AUDIT.md).

## Screenshots

- [Title](Screenshots/WebGL/title.png)
- [Gameplay](Screenshots/WebGL/gameplay.png)
- [Game over](Screenshots/WebGL/game-over.png)
- [Character run](Screenshots/Character/run-three-quarter.png)
- [Auto-rickshaw](Screenshots/Character/auto-three-quarter.png)

Play at [Sansad Surfers on GitHub Pages](https://jangirbasant2.github.io/sansad-surfers-webgl/).
