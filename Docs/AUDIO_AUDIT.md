# Audio audit

Measured with `Tools/audit_audio.py` using 4× oversampling for true peak and 400 ms K-weighted windows for momentary loudness. Short clips are zero-padded to 400 ms. Full per-clip results are in [audio_metrics.json](audio_metrics.json).

| Measure | Result |
|---|---|
| Clips | 28 |
| Highest true peak | -1.28 dBTP |
| Maximum absolute DC offset | 0.001409 |
| Clipped samples | 0 |
| Lane cue | -24.00 LUFS, -8.62 dBTP |

The lane cue was -16.17 LUFS before mastering and is now -24.00 LUFS. A 3 kHz low-pass and 12/35 ms fades are baked into the WAV. The dedicated lane source uses a 0.26 gain and 120 ms cooldown. Relative to the 0.72 coin cue, the combined reduction is approximately 17.8 dB.

Loop seam sample jumps are 0.00058 for music and 3.1e-05 for track ambience. Import normalization is disabled to preserve the masters.

Run `python Tools/audit_audio.py` to audit the current WAV files. The `--master` option filters the lane source and trims any clips above the peak ceiling.

# Comedy audio additions

The six bundled comedy clips are included in [audio_metrics.json](audio_metrics.json). The KO stinger measured −3.2 dBTP, the trip and gantry effects −3.0 dBTP, and the three stylized system voices −4.0 dBTP. All are original generated effects or fictional TTS lines. See [Pacing and comedy](PACING_AND_COMEDY.md) for the local override workflow.
