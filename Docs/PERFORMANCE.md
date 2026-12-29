# WebGL performance

The browser samples used headless Chromium at 1280 × 720, with device scale factor 2 and software rendering. The final sample covered at least ten seconds. Results depend heavily on the machine and browser.

| Metric | Original | Final |
|---|---:|---:|
| Build bytes, including wrapper | 15,191,242 | 15,567,065 |
| Enabled renderers per chunk | 221 | 48 |
| Material slots per chunk | 221 | 85 |
| Triangles per chunk | 17,272 | 20,996 |
| Vertices per chunk | 9,524 | 16,398 |
| Average animation frames/s | 0.96 | 2.89 |
| Minimum instantaneous frames/s | 0.57 | 2.73 |
| 95th percentile frame time | 1,749.9 ms | 366.7 ms |
| Browser errors | 0 | 0 |

Renderer and material counts are prefab estimates before camera culling and GPU batching. Material slots provide an upper-bound draw estimate, and do not represent measured GPU draw calls. The final geometry includes the additional scenery. See [SCENE_METRICS.json](SCENE_METRICS.json).

The isolated Unity runner simulation allocated 0 managed bytes across 1,000 steps. A comparable original allocation measurement was unavailable. This does not measure the full frame, native allocations or the WebGL heap.

The Low setting uses a DPR cap of 1 and a URP render scale of 0.8. High permits a DPR of 1.5 and adds roadside detail. The browser sample remained slow in software rendering. Test on the target devices before drawing conclusions about hardware-accelerated performance.

Run `python Tools/measure_webgl.py --build Builds/FinalWebGL` after building the player. The script verifies movement, jumping, coin collection, game over and retry, then records frame times and screenshots.
