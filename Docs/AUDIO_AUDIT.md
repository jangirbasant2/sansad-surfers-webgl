# Audio Quality Audit Report (`audio-mcp`)

All 22 audio assets in `Assets/Audio/` were synthesized locally via our zero-key Python/SciPy/SoundFile pipeline (`44.1 kHz`, `PCM_16`), audited with `audio-mcp` (`audio_batch_survey`, `audio_analyze`, `audio_view`, `audio_check_delivery`), refined in-loop via `audio_batch_process` / `audio_process`, and re-verified until zero QA issues remained.

## Global Survey Summary (Final Pass)
- **Total Files:** 22 (`27.2 s` total audio, all `44,100 Hz`, `WAV PCM_16`)
- **Loudness Spread (`P10–P90`):** `0.9 dB` (`median = -16.0 LUFS momentary max`, down from `8.0 dB` initial spread)
- **True Peak Ceiling:** All clips `<= -1.28 dBTP` (`0` clipped samples across entire project)
- **DC Offset & Leading Silence:** `<= 0.0034` DC, `0.0 ms` dead leading silence on SFX (`0.1–2.3 ms` verified by `audio_check_delivery`)
- **Loop Continuity:** `bgm_sansad_express.wav` (`sample_jump = 0.0006`, `likely_click = false`); `sfx_track_clack.wav` (`sample_jump = 0.0006`, `likely_click = false`)

## Asset Audit Table

| Asset | Ch | Dur (s) | Int. LUFS | Mom. Max LUFS | True Peak (dBTP) | Small Spk Loss (dB) | Pass Status & QA Notes |
|---|---|---|---|---|---|---|---|
| `bgm_sansad_express.wav` | 2 | 15.360 | -16.45 | -13.82 | -2.91 | 5.5 | PASS — 125 BPM tabla/dholak + sitar + brass stabs; seamless 30ms crossfade wrap |
| `sfx_track_clack.wav` | 1 | 1.595 | -19.76 | -18.04 | -1.28 | 4.6 | PASS — Rhythmic rail-joint clack bed; seamless loop seam |
| `sfx_train_horn.wav` | 1 | 1.250 | -16.72 | -16.00 | -3.45 | 2.8 | PASS (`game_sfx`) — Authentic WDM/WAP C#4+F4 dual horn |
| `sfx_guard_whistle.wav` | 1 | 0.560 | -16.15 | -16.00 | -8.76 | 0.0 | PASS — 38Hz pea-trill brass RPF whistle (~2.8–3.1 kHz) |
| `sfx_coin_pickup.wav` | 1 | 0.200 | — | -16.00 | -1.72 | 0.0 | PASS (`game_sfx`) — Bright E6->A6 chime with zero small-speaker loss |
| `sfx_jump.wav` | 1 | 0.220 | — | -16.07 | -1.30 | 4.6 | PASS — Spring boing pitch sweep + breath whoosh |
| `sfx_land.wav` | 1 | 0.180 | — | -17.00 | -4.44 | 6.4 | PASS (`game_sfx`) — Re-balanced transient + gravel crunch without limiter squash |
| `sfx_roll.wav` | 1 | 0.280 | — | -16.00 | -3.23 | 0.5 | PASS — Downward zip + filtered slide whoosh |
| `sfx_lane_switch.wav` | 1 | 0.130 | — | -16.17 | -1.30 | 0.2 | PASS — Crisp lateral dash whoosh |
| `sfx_stumble_bonk.wav` | 1 | 0.440 | -16.00 | -16.00 | -2.02 | 3.1 | PASS — Boosted mid-punch coconut bonk + metallic clang |
| `sfx_powerup_activate.wav` | 1 | 0.680 | -17.25 | -16.00 | -4.24 | 1.0 | PASS — Ascending shehnai/brass triad + dhol downbeat |
| `sfx_powerup_expire.wav` | 1 | 0.400 | -16.00 | -16.00 | -4.88 | 0.8 | PASS — Descending G5->E5->C5 chime cue |
| `sfx_auto_horn.wav` | 1 | 0.430 | -16.04 | -16.00 | -6.40 | 0.9 | PASS (`game_sfx`) — Nasal 425Hz staccato auto-rickshaw *peep-peep* |
| `sfx_auto_break.wav` | 1 | 0.520 | -17.63 | -16.00 | -5.11 | 1.2 | PASS — Comic pop + downward horn squeak |
| `sfx_gameover_stinger.wav` | 1 | 1.480 | -20.75 | -16.00 | -5.04 | 3.9 | PASS (`game_sfx`) — Breaking-news fanfare into sad-trombone glide |
| `sfx_ui_click.wav` | 1 | 0.085 | — | -18.00 | -2.95 | 0.0 | PASS (`game_sfx`) — Rescaled & deepened tactile kulhad pop (+5.9 dB fix) |
| `vo_bark_mitra_0.wav` | 1 | 0.418 | -16.00 | -16.00 | -5.26 | 1.1 | PASS (`game_sfx`) — Playful Simlish formant bark (zero real voice likeness) |
| `vo_bark_mitra_1.wav` | 1 | 0.513 | -16.52 | -16.00 | -4.75 | 1.4 | PASS — Playful 3-syllable comic bark |
| `vo_bark_mitra_2.wav` | 1 | 0.378 | — | -16.00 | -6.48 | 5.1 | PASS — Upbeat exclamation bark |
| `vo_bark_chai_0.wav` | 1 | 0.483 | -16.14 | -16.00 | -6.63 | 1.7 | PASS — Energetic rapid vendor-style cartoon bark |
| `amb_chai_bell.wav` | 1 | 0.720 | -17.63 | -16.00 | -6.37 | 0.0 | PASS — Bright brass handbell pass-by cue |
| `amb_cow_moo.wav` | 1 | 0.920 | -16.69 | -16.00 | -6.56 | 1.9 | PASS — Formant-boosted Gaiyya cow moo Easter egg |
