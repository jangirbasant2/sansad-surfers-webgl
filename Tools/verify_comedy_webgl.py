"""Check pacing, device hints and all five collision reactions in WebGL."""
import argparse
import functools
import json
import os
import threading
from http.server import ThreadingHTTPServer
from pathlib import Path

from playwright.sync_api import sync_playwright
from measure_webgl import Handler


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", default="Builds/FinalWebGL")
    parser.add_argument("--out", default="Logs/comedy-webgl")
    args = parser.parse_args()
    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    cache = Path.home() / "AppData/Local/ms-playwright"
    if cache.is_dir():
        os.environ.setdefault("PLAYWRIGHT_BROWSERS_PATH", str(cache))
    server = ThreadingHTTPServer(("127.0.0.1", 0), functools.partial(
        Handler, directory=str(Path(args.build).resolve())))
    threading.Thread(target=server.serve_forever, daemon=True).start()
    url = f"http://127.0.0.1:{server.server_port}/?verify=1"
    errors = []
    report = {}
    try:
        with sync_playwright() as playwright:
            browser = playwright.chromium.launch(headless=True, args=["--enable-unsafe-swiftshader"])

            def board(context, name, expected):
                page = context.new_page()
                page.on("pageerror", lambda error: errors.append(str(error)))
                page.on("console", lambda msg: errors.append(msg.text) if msg.type == "error" else None)
                page.goto(url, wait_until="domcontentloaded")
                page.wait_for_function("() => !document.querySelector('#board-train').disabled", timeout=240000)
                page.locator("#board-train").click()
                page.wait_for_function(
                    f"() => window.sansadTelemetry.guide === {expected}", timeout=60000)
                page.screenshot(path=str(out / f"{name}-guide.png"))
                return page

            desktop = browser.new_context(viewport={"width": 1280, "height": 720})
            page = board(desktop, "desktop", 1)
            page.keyboard.down("w")
            page.wait_for_timeout(350)
            page.keyboard.up("w")
            page.wait_for_function("() => window.sansadTelemetry.hintDismiss === 1", timeout=30000)
            page.keyboard.down("d")
            page.wait_for_timeout(350)
            page.keyboard.up("d")
            page.wait_for_function("() => window.sansadTelemetry.lane === 1", timeout=30000)
            page.wait_for_function("() => window.sansadTelemetry.pace > 800", timeout=150000)
            paces = page.evaluate("() => window.sansadTelemetry.events.filter(e => e[0] === 'pace').map(e => e[1])")
            assert paces[0] == 800 and all(800 <= p <= 2400 for p in paces), paces
            report["desktop_paces_cm_per_second"] = paces
            report["desktop_hint_dismissed"] = True

            # These scenarios use real swept collision checks in the game.
            reactions = []
            for cause, pose in [(0, 8), (1, 9), (2, 10), (3, 11), (4, 13)]:
                start = page.evaluate("() => window.sansadTelemetry.events.length")
                page.evaluate("(cause) => window.sansadUnity.SendMessage('GameManager', 'VerifyDeathReaction', cause)", cause)
                page.wait_for_function("""([start, cause, pose]) => {
                    const e = window.sansadTelemetry.events.slice(start);
                    return e.some(x => x[0] === 'death' && x[1] === cause) &&
                           e.some(x => x[0] === 'audio' && x[1] === cause) &&
                           e.some(x => x[0] === 'pose' && x[1] === pose) &&
                           e.some(x => x[0] === 'clipReady' && x[1] === 1) &&
                           e.some(x => x[0] === 'playback' && x[1] === cause * 2 + 1);
                }""", arg=[start, cause, pose], timeout=30000)
                reactions.append({"cause": cause, "pose": pose, "clip_ready": True, "playback": True})
            report["reactions"] = reactions
            desktop.close()

            mobile = browser.new_context(viewport={"width": 390, "height": 844},
                                         device_scale_factor=2, is_mobile=True, has_touch=True)
            phone = board(mobile, "mobile", 2)
            canvas = phone.locator("canvas").bounding_box()
            x = canvas["x"] + canvas["width"] * 0.45
            y = canvas["y"] + canvas["height"] * 0.45
            session = mobile.new_cdp_session(phone)
            session.send("Input.dispatchTouchEvent", {"type": "touchStart", "touchPoints": [{"x": x, "y": y}]})
            for step in range(1, 6):
                session.send("Input.dispatchTouchEvent", {"type": "touchMove",
                             "touchPoints": [{"x": x + step * 14, "y": y}]})
                phone.wait_for_timeout(60)
            session.send("Input.dispatchTouchEvent", {"type": "touchEnd", "touchPoints": []})
            phone.wait_for_function("() => window.sansadTelemetry.hintDismiss === 0", timeout=30000)
            report["mobile_hint_dismissed"] = True
            mobile.close()
            browser.close()
        report["errors"] = errors
        (out / "report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
        print(json.dumps(report, indent=2))
        assert not errors, errors
    finally:
        server.shutdown()


if __name__ == "__main__":
    main()
