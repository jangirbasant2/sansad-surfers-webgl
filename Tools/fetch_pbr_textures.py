"""Fetch CC0 PBR texture sets & sky panorama from Poly Haven and ambientCG, pack ORM maps, and generate signage textures."""
import io
import json
import os
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import requests

OUT_PBR = Path("Assets/Textures/PBR")
OUT_SIGNS = Path("Assets/Textures/Signs")
OUT_SKY = Path("Assets/Textures/Sky")
CACHE = Path("scratch_cache/pbr_raw")
CREDITS_PATH = Path("Docs/ASSET_CREDITS.md")

HEADERS = {"User-Agent": "SansadSurfers-AssetPipeline/1.0 (+https://github.com/jangirbasant2/sansad-surfers-webgl)"}

POLYHAVEN_PACKS = [
    # (target_name, ph_id, mode, max_size)
    # mode = 'natural' keeps original albedo; 'neutral' normalizes diffuse brightness for color tinting
    ("ballast", "bicolour_gravel", "natural", 512),
    ("asphalt", "asphalt_02", "natural", 512),
    ("concrete", "concrete_floor_02", "natural", 512),
    ("sandstone", "large_sandstone_blocks", "natural", 512),
    ("sandstone_moss", "mossy_sandstone", "natural", 512),
    ("bark", "bark_brown_01", "natural", 512),
    ("wood", "planks_brown_10", "natural", 512),
    ("leather", "brown_leather", "natural", 512),
    ("rust_steel", "rusty_metal_02", "natural", 512),
    ("rubber", "rubber_tiles", "natural", 512),
    ("plaster", "painted_plaster_wall", "neutral", 512),
    ("metal_plate", "blue_metal_plate", "neutral_luma", 512),
    ("corrugated", "corrugated_iron", "neutral_luma", 512),
    ("cotton", "cotton_jersey", "neutral_luma", 512),
    ("wool", "caban", "neutral_luma", 512),
]

POLYHAVEN_SKY = ("sky_golden_hour", "citrus_orchard_puresky")
AMBIENTCG_LEAF = "LeafSet024"


def download_file(url: str, dest: Path) -> Path:
    dest.parent.mkdir(parents=True, exist_ok=True)
    if dest.exists() and dest.stat().st_size > 1024:
        return dest
    print(f"Downloading {url} -> {dest}")
    r = requests.get(url, headers=HEADERS, timeout=60)
    r.raise_for_status()
    dest.write_bytes(r.content)
    return dest


def resize_and_save(img: Image.Image, out_path: Path, size: int, is_normal: bool = False):
    if is_normal:
        arr = np.asarray(img.convert("RGB"), dtype=np.float32) / 255.0 * 2.0 - 1.0
        tmp = Image.fromarray(((arr * 0.5 + 0.5).clip(0, 1) * 255).astype(np.uint8), "RGB")
        tmp = tmp.resize((size, size), Image.Resampling.BILINEAR)
        n = np.asarray(tmp, dtype=np.float32) / 255.0 * 2.0 - 1.0
        length = np.sqrt(np.sum(n * n, axis=-1, keepdims=True)).clip(min=1e-6)
        n = n / length
        out = Image.fromarray(((n * 0.5 + 0.5).clip(0, 1) * 255).astype(np.uint8), "RGB")
        out.save(out_path, optimize=True)
    else:
        img.resize((size, size), Image.Resampling.LANCZOS).save(out_path, optimize=True)


def normalize_neutral_albedo(img: Image.Image, luma_only: bool) -> Image.Image:
    rgb = np.asarray(img.convert("RGB"), dtype=np.float32) / 255.0
    if luma_only:
        luma = 0.299 * rgb[..., 0] + 0.587 * rgb[..., 1] + 0.114 * rgb[..., 2]
        mean = float(np.mean(luma))
        # Center micro-variation gently around 0.88 so Shader tint colors stay faithful & crisp
        centered = np.clip(0.88 + (luma - mean) * 0.85, 0.35, 1.0)
        out = np.stack([centered, centered, centered], axis=-1)
    else:
        mean_rgb = np.mean(rgb, axis=(0, 1), keepdims=True).clip(min=0.1)
        out = np.clip(rgb / mean_rgb * 0.88, 0.25, 1.0)
    return Image.fromarray((out * 255.0).astype(np.uint8), "RGB")


def process_polyhaven():
    credits = []
    info_all = requests.get("https://api.polyhaven.com/assets?t=textures", headers=HEADERS, timeout=30).json()
    hdris_all = requests.get("https://api.polyhaven.com/assets?t=hdris", headers=HEADERS, timeout=30).json()

    for name, ph_id, mode, size in POLYHAVEN_PACKS:
        files = requests.get(f"https://api.polyhaven.com/files/{ph_id}", headers=HEADERS, timeout=30).json()
        meta = info_all.get(ph_id, {})
        authors = ", ".join(meta.get("authors", {}).keys()) or "Poly Haven"

        def pick_url(map_key):
            entry = files.get(map_key, {}).get("1k", {})
            for fmt in ("png", "jpg"):
                if fmt in entry:
                    return entry[fmt]["url"]
            raise RuntimeError(f"Missing 1k png/jpg for {ph_id}.{map_key}")

        diff_url = pick_url("Diffuse")
        norm_url = pick_url("nor_gl")
        arm_url = pick_url("arm")

        diff_raw = CACHE / f"{ph_id}_diff{Path(diff_url).suffix}"
        norm_raw = CACHE / f"{ph_id}_nor_gl{Path(norm_url).suffix}"
        arm_raw = CACHE / f"{ph_id}_arm{Path(arm_url).suffix}"

        download_file(diff_url, diff_raw)
        download_file(norm_url, norm_raw)
        download_file(arm_url, arm_raw)

        diff_img = Image.open(diff_raw).convert("RGB")
        if mode == "neutral":
            diff_img = normalize_neutral_albedo(diff_img, luma_only=False)
        elif mode == "neutral_luma":
            diff_img = normalize_neutral_albedo(diff_img, luma_only=True)

        resize_and_save(diff_img, OUT_PBR / f"{name}_albedo.png", size, is_normal=False)
        resize_and_save(Image.open(norm_raw), OUT_PBR / f"{name}_normal.png", size, is_normal=True)
        resize_and_save(Image.open(arm_raw).convert("RGB"), OUT_PBR / f"{name}_orm.png", size, is_normal=False)

        credits.append({
            "asset": name,
            "source_id": ph_id,
            "repo": "Poly Haven",
            "authors": authors,
            "license": "CC0 1.0",
            "url": f"https://polyhaven.com/a/{ph_id}",
            "files": [diff_url, norm_url, arm_url],
        })

    # Golden-hour sky panorama (tonemapped JPG -> equirectangular 1024x512 PNG)
    sky_name, sky_id = POLYHAVEN_SKY
    sky_files = requests.get(f"https://api.polyhaven.com/files/{sky_id}", headers=HEADERS, timeout=30).json()
    sky_meta = hdris_all.get(sky_id, {})
    sky_authors = ", ".join(sky_meta.get("authors", {}).keys()) or "Poly Haven"
    tonemapped_url = sky_files["tonemapped"]["url"]
    sky_raw = CACHE / f"{sky_id}_tonemapped.jpg"
    download_file(tonemapped_url, sky_raw)
    sky_img = Image.open(sky_raw).convert("RGB").resize((1024, 512), Image.Resampling.LANCZOS)
    OUT_SKY.mkdir(parents=True, exist_ok=True)
    sky_img.save(OUT_SKY / f"{sky_name}.png", optimize=True)
    credits.append({
        "asset": sky_name,
        "source_id": sky_id,
        "repo": "Poly Haven",
        "authors": sky_authors,
        "license": "CC0 1.0",
        "url": f"https://polyhaven.com/a/{sky_id}",
        "files": [tonemapped_url],
    })
    return credits


def process_ambientcg_foliage():
    import zipfile
    url = f"https://ambientcg.com/api/v2/full_json?id={AMBIENTCG_LEAF}&include=downloadData"
    data = requests.get(url, headers=HEADERS, timeout=30).json()
    asset = data["foundAssets"][0]
    dls = asset["downloadFolders"]["default"]["downloadFiletypeCategories"]["zip"]["downloads"]
    dl_1k = next((d for d in dls if "1K-PNG" in d["attribute"]), None) or next(d for d in dls if "1K-JPG" in d["attribute"])
    zip_url = dl_1k["downloadLink"]
    zip_path = CACHE / f"{AMBIENTCG_LEAF}.zip"
    download_file(zip_url, zip_path)

    with zipfile.ZipFile(zip_path, "r") as zf:
        names = zf.namelist()
        color_name = next(n for n in names if "_Color" in n)
        opacity_name = next(n for n in names if "_Opacity" in n)
        norm_name = next((n for n in names if "_NormalGL" in n), None)
        rough_name = next((n for n in names if "_Roughness" in n), None)

        color = Image.open(io.BytesIO(zf.read(color_name))).convert("RGB")
        alpha = Image.open(io.BytesIO(zf.read(opacity_name))).convert("L")
        rgba = Image.merge("RGBA", (*color.split(), alpha))
        rgba.resize((512, 512), Image.Resampling.LANCZOS).save(OUT_PBR / "foliage_albedo.png", optimize=True)

        if norm_name:
            n_img = Image.open(io.BytesIO(zf.read(norm_name)))
            resize_and_save(n_img, OUT_PBR / "foliage_normal.png", 512, is_normal=True)
        if rough_name:
            r_arr = np.asarray(Image.open(io.BytesIO(zf.read(rough_name))).convert("L").resize((512, 512), Image.Resampling.LANCZOS))
            ao_arr = np.full_like(r_arr, 230)
            met_arr = np.zeros_like(r_arr)
            Image.fromarray(np.stack([ao_arr, r_arr, met_arr], axis=-1), "RGB").save(OUT_PBR / "foliage_orm.png", optimize=True)

    return {
        "asset": "foliage",
        "source_id": AMBIENTCG_LEAF,
        "repo": "ambientCG",
        "authors": "Lennart Demes (ambientCG)",
        "license": "CC0 1.0",
        "url": f"https://ambientcg.com/view?id={AMBIENTCG_LEAF}",
        "files": [zip_url],
    }


def make_neutral_skin_maps():
    # Derive subtle fine micro-grain normal + ORM directly from Poly Haven painted_plaster / cotton subtle pores (no muddy colors)
    cotton_n = Image.open(OUT_PBR / "cotton_normal.png").convert("RGB")
    arr = np.asarray(cotton_n, dtype=np.float32)
    # Soften tangent perturbation by 75% so caricature skin keeps smooth warm tone without harsh bumps
    arr = 128.0 + (arr - 128.0) * 0.25
    Image.fromarray(arr.clip(0, 255).astype(np.uint8), "RGB").resize((256, 256)).save(OUT_PBR / "skin_normal.png", optimize=True)
    # Subtle matte-satin skin ORM: AO=245, Roughness=155 (~0.39 smoothness), Metallic=0
    orm = np.zeros((256, 256, 3), dtype=np.uint8)
    orm[..., 0] = 245
    orm[..., 1] = 155
    orm[..., 2] = 0
    Image.fromarray(orm, "RGB").save(OUT_PBR / "skin_orm.png", optimize=True)


def generate_sign_atlases():
    OUT_SIGNS.mkdir(parents=True, exist_ok=True)
    deva_font_path = Path("Assets/Fonts/NotoSansDevanagari-Bold.ttf")
    nirmala_path = Path("C:/Windows/Fonts/Nirmala.ttc")
    latin_paths = [
        Path("C:/Windows/Fonts/arialbd.ttf"),
        Path("C:/Windows/Fonts/calibrib.ttf"),
        deva_font_path,
    ]
    latin_path = next(p for p in latin_paths if p.exists())

    # 1. Station Board Atlas (512x512, 4 stacked station boards UV rows 0..3)
    board_img = Image.new("RGB", (512, 512), (245, 196, 12))
    draw = ImageDraw.Draw(board_img)
    font_en = ImageFont.truetype(str(latin_path), 36)
    if nirmala_path.exists():
        # Nirmala UI Bold supports both Devanagari and Latin punctuation cleanly
        font_hi = ImageFont.truetype(str(nirmala_path), 27, index=1)
    elif deva_font_path.exists():
        font_hi = ImageFont.truetype(str(deva_font_path), 27)
    else:
        font_hi = font_en
    stations = [
        ("SANSAD JUNCTION", "संसद जंक्शन  |  MSL 216m"),
        ("JUMLA NAGAR", "जुमला नगर  |  PLATFORM 1"),
        ("CHAI CHOWK", "चाय चौक  |  EXPRESS HALT"),
        ("SAMOSA HALT", "समोसा हॉल्ट  |  LOKTANTRA"),
    ]
    for idx, (en, hi) in enumerate(stations):
        y0 = idx * 128
        draw.rectangle([10, y0 + 10, 502, y0 + 118], fill=(247, 198, 0), outline=(29, 32, 54), width=8)
        draw.text((256, y0 + 46), en, fill=(24, 26, 44), font=font_en, anchor="mm")
        draw.text((256, y0 + 88), hi, fill=(124, 34, 59), font=font_hi, anchor="mm")
    board_img.save(OUT_SIGNS / "station_boards_albedo.png", optimize=True)

    # 2. Mohalla Shop & Roadside Sign Atlas (512x512, 4 stacked strips)
    shop_img = Image.new("RGB", (512, 512), (255, 245, 224))
    sdraw = ImageDraw.Draw(shop_img)
    shops = [
        ("CHAI TAPRI", (255, 109, 31), (255, 247, 230)),
        ("SAMOSA POINT", (247, 198, 0), (29, 32, 54)),
        ("PAN PARLOUR", (29, 86, 163), (255, 247, 230)),
        ("HORN OK PLEASE", (30, 148, 72), (255, 210, 63)),
    ]
    for idx, (txt, bg, fg) in enumerate(shops):
        y0 = idx * 128
        sdraw.rectangle([8, y0 + 8, 504, y0 + 120], fill=bg, outline=(29, 32, 54), width=8)
        sdraw.text((256, y0 + 64), txt, fill=fg, font=font_en, anchor="mm")
    shop_img.save(OUT_SIGNS / "shop_signs_albedo.png", optimize=True)


def write_credits(credits):
    lines = [
        "# Asset Credits & Open Licenses",
        "",
        "All PBR materials, sky panoramas, and audio recordings used in **Sansad Surfers: Rail Se Sansad** are sourced from verified CC0 or permissive open-license archives.",
        "",
        "## PBR Textures & Sky Panorama (Phase 1)",
        "",
        "| Game Material / Slot | Source Asset ID | Repository | Author(s) | License | Source Page |",
        "|---|---|---|---|---|---|",
    ]
    for c in credits:
        lines.append(f"| `{c['asset']}` | `{c['source_id']}` | {c['repo']} | {c['authors']} | {c['license']} | {c['url']} |")
    CREDITS_PATH.parent.mkdir(parents=True, exist_ok=True)
    CREDITS_PATH.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main():
    OUT_PBR.mkdir(parents=True, exist_ok=True)
    credits = process_polyhaven()
    credits.append(process_ambientcg_foliage())
    make_neutral_skin_maps()
    generate_sign_atlases()
    write_credits(credits)
    print(f"Prepared {len(credits)} CC0 PBR texture packs + sky + signage in Assets/Textures/.")


if __name__ == "__main__":
    main()
