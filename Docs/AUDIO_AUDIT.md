# Audio Audit (Phase 2 Real Recordings + Mastering)

All 27 replaced audio clips are real web-sourced recordings from verified CC0, Public Domain, or CC-BY open repositories, mastered offline with FFmpeg / SciPy / SoundFile and audited via `audio-mcp` (`audio_batch_survey` + `audio_analyze`) and `Tools/audit_audio.py` (`4×` oversampled true-peak and ITU-R BS.1770 K-weighted loudness). One clip (`amb_cow_moo.wav`) is kept untouched as fallback and flagged under **Needs Manual Clip** in [ASSET_CREDITS.md](ASSET_CREDITS.md).

## Global Summary Metrics

| Measure | Result |
|---|---|
| Total Audited Clips | 28 |
| Real Open-Licensed Web Recordings | 27 |
| Flagged Needs Manual Clip | 1 (`amb_cow_moo.wav`) |
| Highest True Peak | -1.80 dBTP |
| Maximum Absolute DC Offset | 0.000065 |
| Total Clipped Samples | 0 |
| Lane-Switch Cue (`sfx_lane_switch.wav`) | -24.00 LUFS (mom max), -6.91 dBTP (2.8 kHz LP, 12/35 ms fades, 0.26 source gain, 120 ms cooldown) |
| Seamless Loop Seam Jumps (`bgm` / `clack`) | 0.0 / 0.0 (`likely_click: false`) |

## Per-Clip Audit Table

| Clip | Source Type | URL & License | Duration | LUFS (Int / Mom Max) | True Peak dBTP | Clipped Samples |
|---|---|---|---:|---:|---:|---:|
| `bgm_sansad_express.wav` | Real Web Recording | OpenGameArt (CC BY 3.0): https://opengameart.org/content/india-rythm | 27.395s | -17.61 / -13.38 | -1.80 | 0 |
| `sfx_track_clack.wav` | Real Web Recording | Wikimedia Commons (CC0 1.0): https://commons.wikimedia.org/wiki/File:Northern_Trains_323239_DMSO_A,_on_the_Crewe_to_Manchester_line,_Jan_2022.ogg | 7.950s | -20.00 / -18.63 | -5.72 | 0 |
| `sfx_train_horn.wav` | Real Web Recording | Wikimedia Commons (CC BY 4.0): https://commons.wikimedia.org/wiki/File:Sound_of_American_Train_Horn_Nathan_Airchime_K5LA.ogg | 2.230s | -14.50 / -13.45 | -2.82 | 0 |
| `sfx_guard_whistle.wav` | Real Web Recording | Wikimedia Commons (CC0 1.0): https://commons.wikimedia.org/wiki/File:218318_splicesound_referee-whistle-blow-gymnasium.wav | 1.372s | -16.91 / -15.00 | -12.28 | 0 |
| `sfx_coin_pickup.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/level-up-power-up-coin-get-13-sounds | 0.480s | -17.72 / -17.72 | -2.00 | 0 |
| `sfx_jump.wav` | Real Web Recording | OpenGameArt (CC BY 3.0): https://opengameart.org/content/funny-comic-cartoon-bounce-sound | 0.297s | -16.50 / -16.50 | -2.30 | 0 |
| `sfx_land.wav` | Real Web Recording | Wikimedia Commons (CC BY 4.0): https://commons.wikimedia.org/wiki/File:Footstep_on_Gravel_(Gravity_Sound).mp3 | 0.397s | -20.21 / -20.21 | -1.80 | 0 |
| `sfx_roll.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/rpg-sound-pack | 0.332s | -21.72 / -21.72 | -2.00 | 0 |
| `sfx_lane_switch.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/swishes-sound-pack | 0.171s | -24.00 / -24.00 | -6.91 | 0 |
| `sfx_stumble_bonk.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/100-cc0-sfx | 0.520s | -22.45 / -20.56 | -2.00 | 0 |
| `sfx_powerup_activate.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/level-up-power-up-coin-get-13-sounds | 0.800s | -20.88 / -18.33 | -2.00 | 0 |
| `sfx_powerup_expire.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/level-up-power-up-coin-get-13-sounds | 0.632s | -19.01 / -17.53 | -2.00 | 0 |
| `sfx_auto_horn.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/bicycle-horn | 0.620s | -15.04 / -15.00 | -6.41 | 0 |
| `sfx_auto_break.wav` | Real Web Recording | Wikimedia Commons (CC0 1.0): https://commons.wikimedia.org/wiki/File:Crash_(1)_Sample.wav | 1.100s | -19.63 / -14.50 | -2.66 | 0 |
| `sfx_gameover_stinger.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/childrens-march-theme | 3.950s | -18.11 / -15.26 | -2.00 | 0 |
| `sfx_ui_click.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks | 0.080s | -30.94 / -30.94 | -1.80 | 0 |
| `amb_chai_bell.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/100-cc0-sfx | 1.200s | -24.14 / -18.24 | -2.00 | 0 |
| `vo_bark_mitra_0.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/voiceover-pack-40-lines | 0.622s | -16.52 / -15.50 | -3.88 | 0 |
| `vo_bark_mitra_1.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/voiceover-pack-40-lines | 0.471s | -16.88 / -16.88 | -2.00 | 0 |
| `vo_bark_mitra_2.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/voiceover-pack-40-lines | 0.717s | -16.65 / -15.50 | -2.79 | 0 |
| `vo_bark_chai_0.wav` | Real Web Recording | Wikimedia Commons (CC0 1.0): https://commons.wikimedia.org/wiki/File:LL-Q1860_(eng)-Wodencafe-gasps.wav | 0.608s | -22.93 / -21.28 | -2.00 | 0 |
| `low_trip.wav` | Real Web Recording | Wikimedia Commons (CC BY 4.0): https://commons.wikimedia.org/wiki/File:Boing_raw.ogg | 1.082s | -17.94 / -14.50 | -3.99 | 0 |
| `overhead_bonk.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/100-cc0-sfx | 0.283s | -18.18 / -18.18 | -2.00 | 0 |
| `ko_stinger.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/100-cc0-sfx | 1.350s | -20.91 / -15.51 | -2.00 | 0 |
| `voice_0.wav` | Real Web Recording | Wikimedia Commons (CC0 1.0): https://commons.wikimedia.org/wiki/File:LL-Q1860_(eng)-Grendelkhan-gasping.wav | 0.670s | -20.78 / -19.13 | -2.00 | 0 |
| `voice_1.wav` | Real Web Recording | OpenGameArt (CC0 1.0): https://opengameart.org/content/voiceover-pack-40-lines | 0.685s | -16.24 / -15.50 | -3.79 | 0 |
| `voice_2.wav` | Real Web Recording | Wikimedia Commons (CC0 1.0): https://commons.wikimedia.org/wiki/File:Cartoon_Laugh.ogg | 1.460s | -17.32 / -15.50 | -4.31 | 0 |
| `amb_cow_moo.wav` | Needs Manual Clip (existing fallback kept) | N/A (Needs Manual Clip) — `Project fallback — Needs Manual Clip` | 0.920s | -16.69 / -16.04 | -6.56 | 0 |

Run `python Tools/audit_audio.py` to regenerate per-clip metrics into [audio_metrics.json](audio_metrics.json).
