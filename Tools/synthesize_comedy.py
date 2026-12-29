"""Create original, short cartoon effects and stylize local system TTS."""
from pathlib import Path
import subprocess
import tempfile

import numpy as np
import soundfile as sf
from scipy import signal

RATE = 44100
OUT = Path("Assets/Audio/Resources/Comedy")
RNG = np.random.default_rng(31)


def save(name, x, rate=RATE, ceiling=-3.0):
    x = np.asarray(x, dtype=np.float64)
    fade = min(int(rate * 0.012), len(x) // 4)
    x[:fade] *= np.linspace(0, 1, fade)
    x[-fade:] *= np.linspace(1, 0, fade)
    peak = np.max(np.abs(signal.resample_poly(x, 4, 1)))
    x *= 10 ** (ceiling / 20) / max(peak, 1e-9)
    sf.write(OUT / (name + ".wav"), x, rate, subtype="PCM_16")


def sweep(t, start, end):
    phase = 2 * np.pi * (start * t + (end - start) * t * t / (2 * t[-1]))
    return np.sin(phase)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    t = np.arange(int(RATE * 0.65)) / RATE
    spring = sweep(t, 470, 95) * np.exp(-5.5 * t)
    spring += 0.24 * sweep(t, 880, 190) * np.exp(-8 * t)
    scratch = signal.sosfilt(signal.butter(2, [800, 2800], fs=RATE, btype="bandpass", output="sos"), RNG.normal(size=len(t)))
    spring += 0.13 * scratch * np.exp(-22 * (t - 0.35) ** 2) * np.exp(-2 * t)
    save("low_trip", spring)
    t = np.arange(int(RATE * 0.55)) / RATE
    clang = sum(np.sin(2 * np.pi * f * t) * np.exp(-d * t) for f, d in
                [(310, 9), (497, 12), (785, 15), (1124, 20), (1631, 24)])
    save("overhead_bonk", clang)
    t = np.arange(int(RATE * 0.48)) / RATE
    stinger = sweep(t, 580, 115) * np.exp(-5 * t)
    stinger += 0.20 * sweep(t, 880, 880) * np.exp(-35 * (t - 0.20) ** 2) * (t > 0.18) * np.exp(-5 * t)
    save("ko_stinger", stinger, ceiling=-3.2)
    with tempfile.TemporaryDirectory() as tmp:
        subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
                        "Tools/synthesize_voices.ps1", "-OutputDirectory", tmp], check=True)
        for i in range(3):
            x, rate = sf.read(Path(tmp) / f"voice_{i}.wav", always_2d=True)
            x = x.mean(axis=1)
            # Slightly raised cartoon pitch and a narrow, radio-like bandwidth.
            x = signal.resample_poly(x, 93, 100)
            x = signal.sosfilt(signal.butter(2, [180, 3600], fs=rate, btype="bandpass", output="sos"), x)
            save(f"voice_{i}", x, rate, ceiling=-4.0)


if __name__ == "__main__":
    main()
