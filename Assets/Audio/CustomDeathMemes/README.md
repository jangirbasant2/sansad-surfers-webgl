# Local comedy audio

Place one audio file per slot in this folder using these base names

- `low_trip`
- `overhead_bonk`
- `ko_stinger`
- `voice_0`, `voice_1`, `voice_2`

Use WAV, OGG or another format Unity imports as an AudioClip. Choose only one file per name. Use material you have permission to use and keep peaks below −1.5 dBTP. The bundled clips remain the fallback for any missing slot.

Run **Tools > Sansad Surfers > Refresh local comedy audio** after adding or removing files to hear changes in Play Mode. Builds refresh the mapping automatically. WebGL bundles the selected clips at build time, so rebuild to change a published game.

Local clips and the generated mapping are excluded from Git.
