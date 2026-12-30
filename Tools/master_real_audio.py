"""Replace synthetic audio clips with mastered real open-licensed web recordings.

Only processes real recorded audio files downloaded from verified CC0 / Public Domain / CC-BY sources.
Never synthesizes oscillators, noise, or TTS. Any slot without a verified open-licensed download
(e.g. amb_cow_moo.wav) is left untouched and flagged as 'Needs Manual Clip' in Docs/ASSET_CREDITS.md.
"""
import json
import subprocess
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy import signal

K_SOS = np.array([
    [1.53512485958697, -2.69169618940638, 1.19839281085285, 1, -1.69065929318241, 0.73248077421585],
    [1, -2, 1, 1, -1.99004745483398, 0.99007225036621],
])

RAW = Path("scratch_cache/audio_raw")
TMP = Path("scratch_cache/audio_tmp")
TMP.mkdir(parents=True, exist_ok=True)


def measure_lufs_and_tp(x, rate):
    x2 = np.asarray(x, dtype=np.float64).reshape(len(x), -1)
    peak = 20 * np.log10(max(float(np.max(np.abs(signal.resample_poly(x2, 4, 1, axis=0)))), 1e-10))
    y = signal.resample_poly(x2, 48000, rate, axis=0) if rate != 48000 else x2
    w = signal.sosfilt(K_SOS, y, axis=0)
    e = np.sum(w * w, axis=1)
    block, hop = 19200, 4800
    if len(e) < block:
        e = np.pad(e, (0, block - len(e)))
    c = np.concatenate(([0.0], np.cumsum(e)))
    starts = np.arange(0, len(e) - block + 1, hop)
    pw = (c[starts + block] - c[starts]) / block
    loud = -0.691 + 10 * np.log10(np.maximum(pw, 1e-12))
    mom_max = float(np.max(loud))
    gated = pw[loud > -70]
    integ = mom_max
    if len(gated):
        rel = -0.691 + 10 * np.log10(np.mean(gated)) - 10
        g2 = pw[(loud > -70) & (loud > rel)]
        if len(g2):
            integ = float(-0.691 + 10 * np.log10(np.mean(g2)))
    return integ, mom_max, float(peak)


def decode_with_ffmpeg(src: Path, channels: int, start: float = None, end: float = None, af: str = None):
    tmp = TMP / (src.stem.replace(" ", "_") + f"_{channels}ch.wav")
    cmd = ["ffmpeg", "-y"]
    if start is not None:
        cmd += ["-ss", f"{start:.4f}"]
    if end is not None:
        cmd += ["-to", f"{end:.4f}"]
    cmd += ["-i", str(src), "-ac", str(channels), "-ar", "44100"]
    if af:
        cmd += ["-af", af]
    cmd += ["-c:a", "pcm_f32le", str(tmp)]
    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode != 0:
        raise RuntimeError(f"ffmpeg failed on {src}: {res.stderr}")
    x, sr = sf.read(tmp, always_2d=True)
    return x.astype(np.float64), sr


def trim_edges(x, sr, thresh_db=-54.0, pad_in_ms=5.0, pad_out_ms=15.0):
    amp = 10 ** (thresh_db / 20.0)
    nz = np.flatnonzero(np.max(np.abs(x), axis=1) >= amp)
    if len(nz) == 0:
        return x
    i0 = max(0, int(nz[0]) - int(sr * pad_in_ms / 1000.0))
    i1 = min(len(x), int(nz[-1]) + 1 + int(sr * pad_out_ms / 1000.0))
    return x[i0:i1]


def crossfade_loop(x, sr, xfade_s=0.04):
    n = int(sr * xfade_s)
    if len(x) <= n * 4:
        return x
    body = x[:-n].copy()
    tail = x[-n:].copy()
    fade = np.linspace(0.0, 1.0, n)[:, None]
    w_in = np.sin(fade * np.pi * 0.5)
    w_out = np.cos(fade * np.pi * 0.5)
    body[:n] = body[:n] * w_in + tail * w_out
    # Taper wrap seam smoothly to zero across ~4ms so both loop playback and start-from-silence are 100% click-free
    k = min(192, n)
    ramp = np.linspace(0.0, 1.0, k)[:, None]
    body[:k] *= ramp
    body[-k:] *= (1.0 - ramp)
    return body


def finalize_and_save(dest: Path, x, sr, target_lufs: float, max_dbtp: float,
                      use_momentary=False, fade_in_ms=5.0, fade_out_ms=25.0, loop_xfade_s=0.0):
    # Remove DC offset
    x = x - np.mean(x, axis=0, keepdims=True)

    if loop_xfade_s > 0.0:
        x = crossfade_loop(x, sr, loop_xfade_s)
    else:
        fi = min(int(sr * fade_in_ms / 1000.0), len(x) // 4)
        fo = min(int(sr * fade_out_ms / 1000.0), len(x) // 3)
        if fi > 1:
            x[:fi] *= np.linspace(0.0, 1.0, fi)[:, None]
        if fo > 1:
            x[-fo:] *= np.linspace(1.0, 0.0, fo)[:, None]

    integ, mom_max, tp = measure_lufs_and_tp(x, sr)
    cur = mom_max if use_momentary else integ
    gain_db = target_lufs - cur
    x *= 10 ** (gain_db / 20.0)

    # True peak ceiling + soft brickwall trim on transient spikes if needed
    _, _, tp_after = measure_lufs_and_tp(x, sr)
    if tp_after > max_dbtp:
        x *= 10 ** ((max_dbtp - tp_after) / 20.0)

    dest.parent.mkdir(parents=True, exist_ok=True)
    sf.write(dest, np.clip(x, -0.999, 0.999), sr, subtype="PCM_16")


SPECS = [
    # Music & Ambience
    dict(
        out="Assets/Audio/bgm_sansad_express.wav",
        src="oga_extra/india_rythm.mp3",
        ch=2, start=0.032, end=27.462,
        af="highpass=f=70,lowshelf=g=-4.5:f=140:t=q:w=0.8,equalizer=f=900:t=q:w=1.2:g=3.5",
        trim=False, loop=0.035, lufs=-16.0, dbtp=-1.8, moment=False,
        repo="OpenGameArt", title="india rythm (northindianbeat.mp3)",
        author="SouljahdeShiva", license="CC BY 3.0",
        url="https://opengameart.org/content/india-rythm",
    ),
    dict(
        out="Assets/Audio/sfx_track_clack.wav",
        src="wikimedia/Northern_Trains_323239_DMSO_A__on_the_Crewe_to_Manchester_line__Jan_2022.ogg",
        ch=1, start=250.0, end=258.0,
        af="highpass=f=90,equalizer=f=100:t=q:w=30:g=-28,equalizer=f=950:t=q:w=1.1:g=4.5",
        trim=False, loop=0.05, lufs=-20.0, dbtp=-2.5, moment=False,
        repo="Wikimedia Commons", title="Northern Trains 323239 DMSO A (rail ambience)",
        author="TheFrog001", license="CC0 1.0",
        url="https://commons.wikimedia.org/wiki/File:Northern_Trains_323239_DMSO_A,_on_the_Crewe_to_Manchester_line,_Jan_2022.ogg",
    ),
    # Core Gameplay SFX
    dict(
        out="Assets/Audio/sfx_train_horn.wav",
        src="wikimedia/Sound_of_American_Train_Horn_Nathan_Airchime_K5LA.ogg",
        ch=1, start=0.12, end=2.35, af="highpass=f=90",
        trim=False, fi=15.0, fo=90.0, lufs=-14.5, dbtp=-2.0, moment=False,
        repo="Wikimedia Commons", title="Sound of American Train Horn Nathan Airchime K5LA",
        author="WeenyBeany", license="CC BY 4.0",
        url="https://commons.wikimedia.org/wiki/File:Sound_of_American_Train_Horn_Nathan_Airchime_K5LA.ogg",
    ),
    dict(
        out="Assets/Audio/sfx_guard_whistle.wav",
        src="wikimedia/218318_splicesound_referee-whistle-blow-gymnasium.wav",
        ch=1, start=0.06, end=1.45, af="highpass=f=400",
        trim=True, fi=6.0, fo=60.0, lufs=-15.0, dbtp=-2.0, moment=True,
        repo="Wikimedia Commons", title="218318 splicesound referee-whistle-blow-gymnasium.wav",
        author="SpliceSound", license="CC0 1.0",
        url="https://commons.wikimedia.org/wiki/File:218318_splicesound_referee-whistle-blow-gymnasium.wav",
    ),
    dict(
        out="Assets/Audio/sfx_coin_pickup.wav",
        src="oga_soundpack01/Coin01.aif",
        ch=1, start=0.0, end=0.48, af="highpass=f=180",
        trim=True, fi=2.0, fo=45.0, lufs=-15.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="Level up, power up, Coin get (Coin01.aif)",
        author="joaquinton", license="CC0 1.0",
        url="https://opengameart.org/content/level-up-power-up-coin-get-13-sounds",
    ),
    dict(
        out="Assets/Audio/sfx_jump.wav",
        src="oga_extra/bounce_frankie.flac",
        ch=1, start=0.0, end=0.30, af="highpass=f=90,equalizer=f=700:t=q:w=1.2:g=2.0",
        trim=False, fi=4.0, fo=25.0, lufs=-16.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="Funny Comic Cartoon Bounce Sound (BounceYoFrankie.flac)",
        author="Blender Foundation (submitted by Lamoot)", license="CC BY 3.0",
        url="https://opengameart.org/content/funny-comic-cartoon-bounce-sound",
    ),
    dict(
        out="Assets/Audio/sfx_land.wav",
        src="wikimedia/Footstep_on_Gravel__Gravity_Sound_.mp3",
        ch=1, start=0.08, end=0.48, af="highpass=f=110,acompressor=threshold=-22dB:ratio=4:attack=1:release=45",
        trim=True, fi=4.0, fo=30.0, lufs=-17.5, dbtp=-1.8, moment=True,
        repo="Wikimedia Commons", title="Footstep on Gravel (Gravity Sound)",
        author="Gravity Sound", license="CC BY 4.0",
        url="https://commons.wikimedia.org/wiki/File:Footstep_on_Gravel_(Gravity_Sound).mp3",
    ),
    dict(
        out="Assets/Audio/sfx_roll.wav",
        src="oga_rpg/RPG Sound Pack/inventory/cloth.wav",
        ch=1, start=0.0, end=0.34, af="highpass=f=90",
        trim=True, fi=5.0, fo=30.0, lufs=-17.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="RPG Sound Pack (cloth.wav)",
        author="HaelDB", license="CC0 1.0",
        url="https://opengameart.org/content/rpg-sound-pack",
    ),
    dict(
        out="Assets/Audio/sfx_lane_switch.wav",
        src="oga_swishes/swishes/swish-7.wav",
        ch=1, start=0.0, end=0.18, af="highpass=f=120,lowpass=f=2800",
        trim=True, fi=12.0, fo=35.0, lufs=-24.0, dbtp=-3.5, moment=True,
        repo="OpenGameArt", title="Swishes Sound Pack (swish-7.wav)",
        author="qubodup", license="CC0 1.0",
        url="https://opengameart.org/content/swishes-sound-pack",
    ),
    dict(
        out="Assets/Audio/sfx_stumble_bonk.wav",
        src="oga_100cc0/slam_02.ogg",
        ch=1, start=0.0, end=0.52, af="highpass=f=60,equalizer=f=500:t=q:w=1.2:g=2.5",
        trim=True, fi=3.0, fo=40.0, lufs=-14.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="100 CC0 SFX (slam_02.ogg)",
        author="aijikl", license="CC0 1.0",
        url="https://opengameart.org/content/100-cc0-sfx",
    ),
    dict(
        out="Assets/Audio/sfx_powerup_activate.wav",
        src="oga_soundpack01/Rise02.aif",
        ch=1, start=0.0, end=0.80, af="highpass=f=120",
        trim=True, fi=4.0, fo=50.0, lufs=-14.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="Level up, power up, Coin get (Rise02.aif)",
        author="joaquinton", license="CC0 1.0",
        url="https://opengameart.org/content/level-up-power-up-coin-get-13-sounds",
    ),
    dict(
        out="Assets/Audio/sfx_powerup_expire.wav",
        src="oga_soundpack01/Downer01.aif",
        ch=1, start=0.0, end=0.64, af="highpass=f=130,lowshelf=g=-3.0:f=200:t=q:w=0.8,equalizer=f=650:t=q:w=1.2:g=7.0",
        trim=True, fi=4.0, fo=45.0, lufs=-16.0, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="Level up, power up, Coin get (Downer01.aif)",
        author="joaquinton", license="CC0 1.0",
        url="https://opengameart.org/content/level-up-power-up-coin-get-13-sounds",
    ),
    dict(
        out="Assets/Audio/sfx_auto_horn.wav",
        src="oga_bikehorn/oga_bikehorn.wav",
        ch=1, start=0.0, end=0.62, af="highpass=f=180",
        trim=True, fi=4.0, fo=30.0, lufs=-15.0, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="Bicycle Horn (bicycle-horn-1.wav)",
        author="OpenGameArt contributor", license="CC0 1.0",
        url="https://opengameart.org/content/bicycle-horn",
    ),
    dict(
        out="Assets/Audio/sfx_auto_break.wav",
        src="wikimedia/Crash__1__Sample.wav",
        ch=1, start=0.0, end=1.10, af="highpass=f=70",
        trim=True, fi=3.0, fo=80.0, lufs=-14.5, dbtp=-2.0, moment=True,
        repo="Wikimedia Commons", title="Crash (1) Sample.wav",
        author="UnKnownrNone", license="CC0 1.0",
        url="https://commons.wikimedia.org/wiki/File:Crash_(1)_Sample.wav",
    ),
    dict(
        out="Assets/Audio/sfx_gameover_stinger.wav",
        src="oga_extra/childrens_march/Children's March Theme.wav",
        ch=1, start=60.0, end=63.95, af="highpass=f=70,equalizer=f=50:t=q:w=30:g=-28",
        trim=False, fi=12.0, fo=140.0, lufs=-15.5, dbtp=-2.0, moment=False,
        repo="OpenGameArt", title="Children's March Theme",
        author="Cleyton Kauffman", license="CC0 1.0",
        url="https://opengameart.org/content/childrens-march-theme",
    ),
    dict(
        out="Assets/Audio/sfx_ui_click.wav",
        src="oga_ui51/click3.wav",
        ch=1, start=0.0, end=0.08, af="highpass=f=160,acompressor=threshold=-22dB:ratio=4:attack=1:release=30",
        trim=True, fi=2.0, fo=12.0, lufs=-20.0, dbtp=-1.8, moment=True,
        repo="OpenGameArt", title="51 UI sound effects (click3.wav)",
        author="gopherapps", license="CC0 1.0",
        url="https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks",
    ),
    dict(
        out="Assets/Audio/amb_chai_bell.wav",
        src="oga_100cc0/bell_01.ogg",
        ch=1, start=0.0, end=1.20, af="highpass=f=220,highshelf=g=-3.5:f=5500:t=q:w=0.8",
        trim=True, fi=4.0, fo=60.0, lufs=-16.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="100 CC0 SFX (bell_01.ogg)",
        author="aijikl", license="CC0 1.0",
        url="https://opengameart.org/content/100-cc0-sfx",
    ),
    # Voiceover & Human Reactions
    dict(
        out="Assets/Audio/vo_bark_mitra_0.wav",
        src="oga_voiceover/Male/go.ogg",
        ch=1, start=0.0, end=0.65, af="highpass=f=85",
        trim=True, fi=4.0, fo=25.0, lufs=-15.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="Voiceover Pack 40+ lines (Male/go.ogg)",
        author="warrior1988", license="CC0 1.0",
        url="https://opengameart.org/content/voiceover-pack-40-lines",
    ),
    dict(
        out="Assets/Audio/vo_bark_mitra_1.wav",
        src="oga_voiceover/Female/ready.ogg",
        ch=1, start=0.0, end=0.50, af="highpass=f=85",
        trim=True, fi=4.0, fo=25.0, lufs=-15.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="Voiceover Pack 40+ lines (Female/ready.ogg)",
        author="warrior1988", license="CC0 1.0",
        url="https://opengameart.org/content/voiceover-pack-40-lines",
    ),
    dict(
        out="Assets/Audio/vo_bark_mitra_2.wav",
        src="oga_voiceover/Female/hurry_up.ogg",
        ch=1, start=0.0, end=0.72, af="highpass=f=85",
        trim=True, fi=4.0, fo=25.0, lufs=-15.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="Voiceover Pack 40+ lines (Female/hurry_up.ogg)",
        author="warrior1988", license="CC0 1.0",
        url="https://opengameart.org/content/voiceover-pack-40-lines",
    ),
    dict(
        out="Assets/Audio/vo_bark_chai_0.wav",
        src="wikimedia/LL-Q1860__eng_-Wodencafe-gasps.wav",
        ch=1, start=0.18, end=0.80, af="highpass=f=85",
        trim=True, fi=4.0, fo=25.0, lufs=-16.0, dbtp=-2.0, moment=True,
        repo="Wikimedia Commons", title="LL-Q1860 (eng)-Wodencafe-gasps.wav",
        author="Wodencafe", license="CC0 1.0",
        url="https://commons.wikimedia.org/wiki/File:LL-Q1860_(eng)-Wodencafe-gasps.wav",
    ),
    # Comedy Death Reactions (Resources/Comedy)
    dict(
        out="Assets/Audio/Resources/Comedy/low_trip.wav",
        src="wikimedia/Boing_raw.ogg",
        ch=1, start=0.0, end=1.10, af="highpass=f=90",
        trim=True, fi=4.0, fo=65.0, lufs=-14.5, dbtp=-2.0, moment=True,
        repo="Wikimedia Commons", title="Boing raw.ogg",
        author="cfork", license="CC BY 4.0",
        url="https://commons.wikimedia.org/wiki/File:Boing_raw.ogg",
    ),
    dict(
        out="Assets/Audio/Resources/Comedy/overhead_bonk.wav",
        src="oga_100cc0/pot_01.ogg",
        ch=1, start=0.0, end=0.38, af="highpass=f=90",
        trim=True, fi=3.0, fo=30.0, lufs=-14.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="100 CC0 SFX (pot_01.ogg)",
        author="aijikl", license="CC0 1.0",
        url="https://opengameart.org/content/100-cc0-sfx",
    ),
    dict(
        out="Assets/Audio/Resources/Comedy/ko_stinger.wav",
        src="oga_100cc0/gong_01.ogg",
        ch=1, start=0.0, end=1.35, af="highpass=f=90",
        trim=True, fi=3.0, fo=75.0, lufs=-14.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="100 CC0 SFX (gong_01.ogg)",
        author="aijikl", license="CC0 1.0",
        url="https://opengameart.org/content/100-cc0-sfx",
    ),
    dict(
        out="Assets/Audio/Resources/Comedy/voice_0.wav",
        src="wikimedia/LL-Q1860__eng_-Grendelkhan-gasping.wav",
        ch=1, start=0.20, end=0.92, af="highpass=f=85",
        trim=True, fi=4.0, fo=35.0, lufs=-15.5, dbtp=-2.0, moment=True,
        repo="Wikimedia Commons", title="LL-Q1860 (eng)-Grendelkhan-gasping.wav",
        author="Grendelkhan", license="CC0 1.0",
        url="https://commons.wikimedia.org/wiki/File:LL-Q1860_(eng)-Grendelkhan-gasping.wav",
    ),
    dict(
        out="Assets/Audio/Resources/Comedy/voice_1.wav",
        src="oga_voiceover/Male/wrong.ogg",
        ch=1, start=0.0, end=0.70, af="highpass=f=85",
        trim=True, fi=4.0, fo=25.0, lufs=-15.5, dbtp=-2.0, moment=True,
        repo="OpenGameArt", title="Voiceover Pack 40+ lines (Male/wrong.ogg)",
        author="warrior1988", license="CC0 1.0",
        url="https://opengameart.org/content/voiceover-pack-40-lines",
    ),
    dict(
        out="Assets/Audio/Resources/Comedy/voice_2.wav",
        src="wikimedia/Cartoon_Laugh.ogg",
        ch=1, start=0.32, end=1.78, af="highpass=f=90",
        trim=True, fi=10.0, fo=55.0, lufs=-15.5, dbtp=-2.0, moment=True,
        repo="Wikimedia Commons", title="Cartoon Laugh.ogg",
        author="JohnsonBrandEditing", license="CC0 1.0",
        url="https://commons.wikimedia.org/wiki/File:Cartoon_Laugh.ogg",
    ),
]


def main():
    records = []
    for sp in SPECS:
        src = RAW / sp["src"]
        if not src.exists():
            raise FileNotFoundError(f"Missing real recording source: {src}")
        dest = Path(sp["out"])
        x, sr = decode_with_ffmpeg(src, sp["ch"], sp.get("start"), sp.get("end"), sp.get("af"))
        if sp.get("trim"):
            x = trim_edges(x, sr)
        finalize_and_save(
            dest, x, sr,
            target_lufs=sp["lufs"],
            max_dbtp=sp["dbtp"],
            use_momentary=sp["moment"],
            fade_in_ms=sp.get("fi", 5.0),
            fade_out_ms=sp.get("fo", 25.0),
            loop_xfade_s=sp.get("loop", 0.0),
        )
        integ, mom_max, tp = measure_lufs_and_tp(*sf.read(dest, always_2d=True))
        records.append({
            "clip": dest.name,
            "path": sp["out"],
            "source_type": "Real Web Recording",
            "repo": sp["repo"],
            "title": sp["title"],
            "author": sp["author"],
            "license": sp["license"],
            "url": sp["url"],
            "duration_s": round(len(sf.read(dest)[0]) / sr, 3),
            "integrated_lufs": round(integ, 2),
            "momentary_max_lufs": round(mom_max, 2),
            "true_peak_dbtp": round(tp, 2),
        })
        print(f"OK {dest.name:28s} | dur={records[-1]['duration_s']:6.2f}s | LUFS={integ:6.2f} (mom {mom_max:6.2f}) | dBTP={tp:6.2f}")

    # Log the single untouched clip cleanly under Needs Manual Clip
    cow_p = Path("Assets/Audio/amb_cow_moo.wav")
    cow_x, cow_sr = sf.read(cow_p, always_2d=True)
    c_int, c_mom, c_tp = measure_lufs_and_tp(cow_x, cow_sr)
    records.append({
        "clip": "amb_cow_moo.wav",
        "path": "Assets/Audio/amb_cow_moo.wav",
        "source_type": "Needs Manual Clip (existing fallback kept)",
        "repo": "N/A (Needs Manual Clip)",
        "title": "Existing fallback cow moo (CC-BY-SA candidates skipped to preserve permissive licensing)",
        "author": "Sansad Surfers fallback",
        "license": "Project fallback — Needs Manual Clip",
        "url": "Needs Manual Clip",
        "duration_s": round(len(cow_x) / cow_sr, 3),
        "integrated_lufs": round(c_int, 2),
        "momentary_max_lufs": round(c_mom, 2),
        "true_peak_dbtp": round(c_tp, 2),
    })

    Path("scratch_cache/real_audio_mapping.json").write_text(json.dumps(records, indent=2), encoding="utf-8")
    print(f"\nMastered {len(records) - 1}/28 clips from real open-licensed web recordings; 1 flagged 'Needs Manual Clip' (amb_cow_moo.wav).")


if __name__ == "__main__":
    main()
