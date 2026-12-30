"""Measure a locally built WebGL player using a browser animation-frame sample."""
import argparse
import functools
import json
import math
import os
import statistics
import threading
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

from playwright.sync_api import sync_playwright

browser_cache = Path.home() / "AppData/Local/ms-playwright"
if browser_cache.is_dir():
    os.environ.setdefault("PLAYWRIGHT_BROWSERS_PATH", str(browser_cache))


class Handler(SimpleHTTPRequestHandler):
    extensions_map = {**SimpleHTTPRequestHandler.extensions_map,
                      ".wasm": "application/wasm", ".unityweb": "application/octet-stream"}

    def log_message(self, *_):
        pass


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", default="Builds/FinalWebGL")
    parser.add_argument("--out", default="Logs/webgl-measure")
    args = parser.parse_args()
    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    handler = functools.partial(Handler, directory=str(Path(args.build).resolve()))
    server = ThreadingHTTPServer(("127.0.0.1", 0), handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    errors = []
    try:
        with sync_playwright() as playwright:
            browser = playwright.chromium.launch(headless=True, args=["--enable-unsafe-swiftshader"])
            page = browser.new_page(viewport={"width": 1280, "height": 720}, device_scale_factor=2)
            page.on("pageerror", lambda error: errors.append(str(error)))
            page.on("console", lambda msg: errors.append(msg.text) if msg.type == "error" else None)
            page.on("requestfailed", lambda req: errors.append(f"{req.url}: {req.failure}"))
            page.on("response", lambda res: errors.append(f"HTTP {res.status}: {res.url}") if res.status >= 400 else None)
            page.goto(f"http://127.0.0.1:{server.server_port}/?verify=1", wait_until="domcontentloaded")
            page.wait_for_function("() => { const b = document.querySelector('#board-train'); return b && !b.disabled; }", timeout=240000)
            page.screenshot(path=str(out / "title.png"))
            page.locator("#board-train").click()
            page.wait_for_function("() => window.sansadTelemetry && window.sansadTelemetry.state === 1", timeout=60000)
            def hold_key(key):
                page.keyboard.down(key)
                page.wait_for_timeout(650)
                page.keyboard.up(key)
            hold_key("ArrowRight")
            page.wait_for_function("() => window.sansadTelemetry.lane === 1 || window.sansadTelemetry.state === 3", timeout=30000)
            hold_key("ArrowUp")
            page.wait_for_function("() => window.sansadTelemetry.jump > 0 || window.sansadTelemetry.state === 3", timeout=30000)
            hold_key("ArrowLeft")
            page.wait_for_function("() => window.sansadTelemetry.state === 3", timeout=180000)
            page.keyboard.press("Enter")
            page.wait_for_function("() => window.sansadTelemetry.state === 1", timeout=30000)
            page.wait_for_timeout(700)
            page.screenshot(path=str(out / "gameplay.png"))
            page.wait_for_function("() => window.sansadTelemetry.coins > 0 || window.sansadTelemetry.state === 3", timeout=60000)
            frames = page.evaluate("""() => new Promise(resolve => {
                const samples = []; let first, last;
                function tick(t) {
                    if (first === undefined) first = t;
                    if (last !== undefined) samples.push(t - last);
                    last = t;
                    if (t - first >= 10000) resolve(samples);
                    else requestAnimationFrame(tick);
                }
                requestAnimationFrame(tick);
            })""")
            page.screenshot(path=str(out / "after-sample.png"))
            page.wait_for_function("() => window.sansadTelemetry.state === 3", timeout=180000)
            page.wait_for_timeout(800)
            page.screenshot(path=str(out / "game-over.png"))
            page.keyboard.press("Enter")
            page.wait_for_function("() => window.sansadTelemetry.state === 1", timeout=30000)
            telemetry = page.evaluate("() => window.sansadTelemetry")
            ordered = sorted(frames)
            report = {
                "frames": len(frames),
                "average_fps": round(1000 / statistics.mean(frames), 2),
                "minimum_instantaneous_fps": round(1000 / max(frames), 2),
                "p95_frame_ms": round(ordered[math.ceil(len(ordered) * .95) - 1], 2),
                "errors": errors,
                "telemetry": telemetry,
                "canvas": page.locator("canvas").evaluate("(c) => ({width: c.width, height: c.height, cssWidth: c.clientWidth, cssHeight: c.clientHeight})"),
                "measurement": "Headless Chromium requestAnimationFrame, 1280x720, DPR 2",
            }
            (out / "report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
            print(json.dumps(report, indent=2))
            events = telemetry["events"]
            assert ["lane", 1] in events, "Lane input was not observed"
            assert ["jump", 1] in events, "Jump input was not observed"
            assert any(kind == "coins" for kind, _ in events), "Coin pickup was not observed"
            state_events = [e for e in events if e[0] == "state"]
            assert ["state", 3] in state_events and state_events[-1] == ["state", 1], "Crash and retry were not observed"
            assert not errors, "Browser errors were recorded"
            browser.close()
    finally:
        server.shutdown()


if __name__ == "__main__":
    main()
