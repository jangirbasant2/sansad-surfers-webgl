# WebGL performance

The browser samples used headless Chromium at 1280 × 720, with device scale factor 2 and software rendering. The final sample covered at least ten seconds. Results depend heavily on the machine and browser.

| Metric | Original | Baseline (`e86d793`) | Realism + Real Audio |
|---|---:|---:|---:|
| Build bytes, including wrapper | 15,191,242 | 15,567,065 | 23,342,527 |
| `FinalWebGL.data.unityweb` | — | 6,331,457 | 13,869,903 |
| `FinalWebGL.wasm.unityweb` | — | — | 9,329,031 |
| Enabled renderers per chunk | 221 | 48 | 45 |
| Material slots per chunk | 221 | 85 | 84 |
| Triangles per chunk | 17,272 | 20,996 | 21,406 |
| Vertices per chunk | 9,524 | 16,398 | 28,722 |
| Average animation frames/s | 0.96 | 2.89 | 2.71 |
| Minimum instantaneous frames/s | 0.57 | 2.73 | 2.40 |
| 95th percentile frame time | 1,749.9 ms | 366.7 ms | 383.3 ms |
| Browser errors | 0 | 0 | 0 |

Renderer and material counts are prefab estimates before camera culling and GPU batching. Material slots provide an upper-bound draw estimate, and do not represent measured GPU draw calls. The current geometry includes the PBR-upgraded trains, track ballast, mohalla buildings, sandstone arches, vehicles, and signage. See [SCENE_METRICS.json](SCENE_METRICS.json).

The isolated Unity runner simulation allocated 0 managed bytes across 1,000 steps. This does not measure the full frame, native allocations or the WebGL heap.

The Low setting uses a DPR cap of 1, a URP render scale of 0.8, and activates the `SANSAD_LOW_QUALITY` shader branch in `SansadPBRCurved.shader`. High permits a DPR of 1.5 and full PBR detail. The browser sample remained slow in software rendering; test on target hardware for real GPU frame pacing.

Run `python Tools/measure_webgl.py --build Builds/FinalWebGL --out Logs/webgl-measure` after building the player. The script verifies movement, jumping, coin collection, game over and retry, then records frame times and screenshots.
