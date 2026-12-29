"""Audit WAV loudness and optionally master the lane cue and over-ceiling clips."""
import argparse
import json
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy import signal

K_SOS = np.array([
    [1.53512485958697, -2.69169618940638, 1.19839281085285, 1, -1.69065929318241, 0.73248077421585],
    [1, -2, 1, 1, -1.99004745483398, 0.99007225036621],
])


def db(value):
    return float(20 * np.log10(max(float(value), 1e-10)))


def measure(data, rate):
    x = np.asarray(data, dtype=np.float64).reshape(len(data), -1)
    peak = db(np.max(np.abs(signal.resample_poly(x, 4, 1, axis=0))))
    y = signal.resample_poly(x, 48000, rate, axis=0) if rate != 48000 else x
    weighted = signal.sosfilt(K_SOS, y, axis=0)
    energy = np.sum(weighted * weighted, axis=1)
    block, hop = 19200, 4800
    if len(energy) < block:
        energy = np.pad(energy, (0, block - len(energy)))
    cumulative = np.concatenate(([0.0], np.cumsum(energy)))
    starts = np.arange(0, len(energy) - block + 1, hop)
    powers = (cumulative[starts + block] - cumulative[starts]) / block
    loud = -0.691 + 10 * np.log10(np.maximum(powers, 1e-12))
    gated = powers[loud > -70]
    if len(gated):
        relative_gate = -0.691 + 10 * np.log10(np.mean(gated)) - 10
        gated = powers[(loud > -70) & (loud > relative_gate)]
    integrated = float(-0.691 + 10 * np.log10(np.mean(gated))) if len(gated) else None
    quiet = np.max(np.abs(x), axis=1) < 0.001
    nonquiet = np.flatnonzero(~quiet)
    leading = int(nonquiet[0]) / rate if len(nonquiet) else len(x) / rate
    trailing = (len(x) - 1 - int(nonquiet[-1])) / rate if len(nonquiet) else len(x) / rate
    inner = quiet[int(nonquiet[0]):int(nonquiet[-1]) + 1] if len(nonquiet) else quiet
    changes = np.diff(np.r_[False, inner, False].astype(int))
    gap = max((b - a for a, b in zip(np.flatnonzero(changes == 1), np.flatnonzero(changes == -1))), default=0)
    return {
        "seconds": round(len(x) / rate, 3), "channels": x.shape[1],
        "true_peak_dbtp": round(peak, 2), "rms_dbfs": round(db(np.sqrt(np.mean(x * x))), 2),
        "momentary_max_lufs": round(float(np.max(loud)), 2),
        "integrated_lufs": round(integrated, 2) if integrated is not None else None,
        "dc": round(float(np.max(np.abs(np.mean(x, axis=0)))), 6),
        "clipped_samples": int(np.sum(np.abs(x) >= 0.9999)),
        "leading_silence_ms": round(leading * 1000, 1),
        "trailing_silence_ms": round(trailing * 1000, 1),
        "internal_silence_max_ms": round(gap / rate * 1000, 1),
        "loop_sample_jump": round(float(np.max(np.abs(x[0] - x[-1]))), 6),
    }


def master_lane(path):
    x, rate = sf.read(path, always_2d=True)
    sos = signal.butter(2, 3000, fs=rate, btype="lowpass", output="sos")
    x = signal.sosfilt(sos, x, axis=0)
    fade_in, fade_out = int(rate * 0.012), int(rate * 0.035)
    x[:fade_in] *= np.linspace(0, 1, fade_in)[:, None]
    x[-fade_out:] *= np.linspace(1, 0, fade_out)[:, None]
    current = measure(x, rate)
    x *= 10 ** ((-24 - current["momentary_max_lufs"]) / 20)
    peak = measure(x, rate)["true_peak_dbtp"]
    if peak > -3.1:
        x *= 10 ** ((-3.1 - peak) / 20)
    sf.write(path, x, rate, subtype="PCM_16")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--master", action="store_true", help="Apply lane filter and trim clips above -1.1 dBTP")
    parser.add_argument("--out", default="Docs/audio_metrics.json")
    args = parser.parse_args()
    files = sorted(Path("Assets/Audio").rglob("*.wav"))
    if args.master:
        master_lane(Path("Assets/Audio/sfx_lane_switch.wav"))
        for path in files:
            x, rate = sf.read(path, always_2d=True)
            peak = measure(x, rate)["true_peak_dbtp"]
            if peak > -1.1:
                sf.write(path, x * 10 ** ((-1.2 - peak) / 20), rate, subtype="PCM_16")
    report = {}
    for path in files:
        x, rate = sf.read(path, always_2d=True)
        report[path.name] = measure(x, rate)
    Path(args.out).write_text(json.dumps(report, indent=2), encoding="utf-8")
    for name, values in report.items():
        print(name, "momentary", values["momentary_max_lufs"], "dBTP", values["true_peak_dbtp"],
              "RMS", values["rms_dbfs"], "DC", values["dc"])


if __name__ == "__main__":
    main()
