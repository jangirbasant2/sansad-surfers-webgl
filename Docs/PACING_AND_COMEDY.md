# Pacing, controls and reactions

Runs begin at 8 m/s. The normal pace follows a smoothstep curve over 110 seconds of simulation, capped at 24 m/s. Stumbles temporarily reduce speed and the Chai-Kettle has its own speed multiplier. The opening teaches a jump and a slide in separate chunks. At low speeds, alternating later chunks provide recovery space. Slalom spacing grows with speed, and longer gaps use fewer barriers per chunk.

The first run shows four non-blocking prompts. Each fades after its input or seven seconds. In Settings, enable **Guide next run** to replay it once. Keyboard and touch devices receive different prompts. The auto button also dismisses its prompt.

| Cause | Pose and effects | Sound |
|---|---|---|
| Front train | Recoil, airborne arc, flying glasses and chappal | Dual-tone horn and metallic bonk |
| Low barrier | Forward tumble and ballast dust | Spring and scratch |
| Overhead gantry | Backward head bonk and orbiting stars | Hollow clang |
| Second side scrape | Guard lunge and raised hands | Whistle |
| Auto shield | Seated hop-out and marigold confetti, with brief invulnerability | Auto horn and shield break |

The separate **Comedy Voices / SFX** setting controls the KO stinger and fictional, stylized system-TTS voices. Core impact sounds remain governed by SFX. Comedy playback has a 3.5-second cooldown. The bundled KO stinger measures approximately −3.2 dBTP before game gain and WebGL encoding.

## Local audio

See [CustomDeathMemes](../Assets/Audio/CustomDeathMemes/README.md) for slot names and the refresh command. The loader falls back to bundled clips individually. The Unity build includes the selected files, including for WebGL.

The bundled effects are generated with [synthesize_comedy.py](../Tools/synthesize_comedy.py). Voice generation uses the local Windows speech synthesizer and [synthesize_voices.ps1](../Tools/synthesize_voices.ps1). The generated voices are stylized, fictional lines.

## Verification

Run the Unity PlayMode suite and build WebGL. Then run `python Tools/verify_comedy_webgl.py --build Builds/FinalWebGL` for desktop and touch guide checks, pace telemetry and the five swept-collision scenarios. The browser scenarios are enabled only on the local verification page with `?verify=1`. The test checks the requested pose and the presence of the assigned audio clips. Listening on a physical phone remains useful for speaker-level checks.

The final run passed 12/12 PlayMode tests and the [Chromium checks](COMEDY_WEBGL_RESULTS.json). Guide screenshots show the [desktop](Screenshots/WebGL/comedy-desktop-guide.png) and [mobile](Screenshots/WebGL/comedy-mobile-guide.png) layouts. Chromium also reported the impact audio source playing for each cause.
