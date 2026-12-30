"""Fetch CC0 PBR texture sets & sky panorama from Poly Haven and ambientCG, pack ORM maps, and generate signage textures."""
import io
import json
import os
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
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


def make_contact_shadow_texture():
    size = 128
    half = (size - 1) * 0.5
    yy, xx = np.mgrid[0:size, 0:size]
    dx = (xx - half) / half
    dy = (yy - half) / half
    r2 = dx * dx + dy * dy
    edge = np.clip(1.0 - r2, 0.0, 1.0)
    alpha = np.exp(-3.4 * r2) * (edge * edge)
    rgba = np.zeros((size, size, 4), dtype=np.uint8)
    rgba[..., 0] = 12
    rgba[..., 1] = 12
    rgba[..., 2] = 18
    rgba[..., 3] = np.clip(alpha * 255.0, 0.0, 255.0).astype(np.uint8)
    Image.fromarray(rgba, "RGBA").save(OUT_PBR / "contact_shadow.png", optimize=True)


def generate_sign_atlases():
    OUT_SIGNS.mkdir(parents=True, exist_ok=True)
    import base64
    from playwright.sync_api import sync_playwright

    noto_path = Path("Assets/Fonts/NotoSansDevanagari-Bold.ttf")
    font_face_css = ""
    if noto_path.exists():
        b64 = base64.b64encode(noto_path.read_bytes()).decode("ascii")
        font_face_css = f"@font-face {{ font-family: 'NotoDevaLocal'; src: url(data:font/ttf;base64,{b64}) format('truetype'); font-weight: 700; }}"

    html = f"""<!DOCTYPE html>
<html>
<head>
<meta charset="UTF-8">
<style>
  {font_face_css}
  * {{ box-sizing: border-box; margin: 0; padding: 0; }}
  body {{ width: 1024px; height: 1024px; overflow: hidden; background: #1c1f2e; }}
  .atlas {{ width: 1024px; height: 1024px; display: flex; flex-direction: column; }}
  .board {{
    position: relative;
    width: 1024px;
    height: 256px;
    padding: 14px;
    background: linear-gradient(180deg, #252836 0%, #171923 100%);
  }}
  .enamel {{
    position: relative;
    width: 100%;
    height: 100%;
    border: 6px solid #161822;
    border-radius: 8px;
    background:
      radial-gradient(ellipse at 50% 35%, rgba(255,232,120,0.22) 0%, rgba(0,0,0,0.0) 65%),
      linear-gradient(180deg, #F6BC08 0%, #EDA900 58%, #DC9600 100%);
    box-shadow: inset 0 0 26px rgba(45, 28, 6, 0.24), inset 0 4px 0 rgba(255, 248, 210, 0.35);
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    overflow: hidden;
  }}
  /* Subtle weathered paint smudge & horizontal grime near bottom border */
  .enamel::after {{
    content: "";
    position: absolute;
    inset: 0;
    background:
      repeating-linear-gradient(90deg, rgba(80,45,10,0.02) 0px, rgba(80,45,10,0.02) 6px, transparent 6px, transparent 22px),
      linear-gradient(180deg, rgba(35,24,10,0.06) 0%, transparent 18%, transparent 80%, rgba(30,22,8,0.14) 100%);
    pointer-events: none;
  }}
  .rivet {{
    position: absolute; width: 12px; height: 12px; border-radius: 50%;
    background: radial-gradient(circle at 35% 35%, #8f96a4, #2b2f3d);
    border: 1px solid #11131b;
    z-index: 2;
  }}
  .r-tl {{ top: 10px; left: 10px; }} .r-tr {{ top: 10px; right: 10px; }}
  .r-bl {{ bottom: 10px; left: 10px; }} .r-br {{ bottom: 10px; right: 10px; }}
  .hi {{
    position: relative; z-index: 1;
    font-family: 'NotoDevaLocal', 'Nirmala UI', sans-serif;
    font-weight: 700;
    font-size: 54px;
    line-height: 1.15;
    color: #13151e;
    letter-spacing: 0px;
    margin-bottom: 2px;
  }}
  .en {{
    position: relative; z-index: 1;
    font-family: 'Bahnschrift SemiCondensed', 'Arial Narrow', 'Impact', 'Arial', sans-serif;
    font-weight: 800;
    font-size: 58px;
    line-height: 1.05;
    color: #141620;
    letter-spacing: 2.2px;
  }}
  .meta {{
    position: relative; z-index: 1;
    font-family: 'Arial', sans-serif;
    font-weight: 700;
    font-size: 24px;
    letter-spacing: 1.6px;
    color: #5c192a;
    margin-top: 6px;
  }}
</style>
</head>
<body>
<div class="atlas">
  <div class="board"><div class="enamel"><div class="rivet r-tl"></div><div class="rivet r-tr"></div><div class="rivet r-bl"></div><div class="rivet r-br"></div><div class="hi">संसद जंक्शन</div><div class="en">SANSAD JUNCTION</div><div class="meta">MSL 216m &nbsp;|&nbsp; PLATFORM 1</div></div></div>
  <div class="board"><div class="enamel"><div class="rivet r-tl"></div><div class="rivet r-tr"></div><div class="rivet r-bl"></div><div class="rivet r-br"></div><div class="hi">जुमला नगर</div><div class="en">JUMLA NAGAR</div><div class="meta">MSL 204m &nbsp;|&nbsp; EXPRESS STOP</div></div></div>
  <div class="board"><div class="enamel"><div class="rivet r-tl"></div><div class="rivet r-tr"></div><div class="rivet r-bl"></div><div class="rivet r-br"></div><div class="hi">चाय चौक</div><div class="en">CHAI CHOWK</div><div class="meta">MSL 210m &nbsp;|&nbsp; KULHAD SPECIAL</div></div></div>
  <div class="board"><div class="enamel"><div class="rivet r-tl"></div><div class="rivet r-tr"></div><div class="rivet r-bl"></div><div class="rivet r-br"></div><div class="hi">समोसा हॉल्ट</div><div class="en">SAMOSA HALT</div><div class="meta">MSL 198m &nbsp;|&nbsp; LOKTANTRA LINE</div></div></div>
</div>
</body>
</html>"""

    shop_html = """<!DOCTYPE html>
<html>
<head>
<meta charset="UTF-8">
<style>
  * { box-sizing: border-box; margin: 0; padding: 0; }
  body { width: 1024px; height: 1024px; overflow: hidden; background: #1d2036; }
  .atlas { width: 1024px; height: 1024px; display: flex; flex-direction: column; }
  .row {
    width: 1024px; height: 256px; padding: 14px;
    display: flex; align-items: center; justify-content: center;
  }
  .plate {
    width: 100%; height: 100%;
    border: 8px solid #161822; border-radius: 10px;
    display: flex; flex-direction: column; align-items: center; justify-content: center;
    box-shadow: inset 0 0 22px rgba(0,0,0,0.22);
    font-family: 'Bahnschrift SemiCondensed', 'Arial Narrow', 'Arial Black', sans-serif;
    font-weight: 800; letter-spacing: 3px;
  }
  .r0 { background: linear-gradient(180deg, #E8621E, #C94D14); color: #FFF5E0; }
  .r1 { background: linear-gradient(180deg, #F4BA08, #D99B00); color: #181A28; }
  .r2 { background: linear-gradient(180deg, #1E4C8F, #14366A); color: #FFF5E0; }
  .r3 { background: linear-gradient(180deg, #217A42, #175C30); color: #FFD954; }
  .main { font-size: 76px; line-height: 1.05; }
  .sub { font-size: 28px; opacity: 0.92; margin-top: 8px; letter-spacing: 4px; }
</style>
</head>
<body>
<div class="atlas">
  <div class="row"><div class="plate r0"><div class="main">CHAI TAPRI</div><div class="sub">GARAM KULHAD CHAI &bull; PARLE-G</div></div></div>
  <div class="row"><div class="plate r1"><div class="main">SAMOSA POINT</div><div class="sub">HOT KACHORI &bull; CHUTNEY</div></div></div>
  <div class="row"><div class="plate r2"><div class="main">PAN PARLOUR</div><div class="sub">MEETHA &bull; COLD DRINKS</div></div></div>
  <div class="row"><div class="plate r3"><div class="main">HORN OK PLEASE</div><div class="sub">BHARAT PARODY EXPRESS</div></div></div>
</div>
</body>
</html>"""

    with sync_playwright() as p:
        browser = p.chromium.launch(headless=True)
        page = browser.new_page(viewport={"width": 1024, "height": 1024})
        page.set_content(html, wait_until="load")
        page.screenshot(path=str(OUT_SIGNS / "station_boards_albedo.png"))
        page.set_content(shop_html, wait_until="load")
        page.screenshot(path=str(OUT_SIGNS / "shop_signs_albedo.png"))
        browser.close()

    # Save a close-up verification crop of Row 0 (SANSAD JUNCTION)
    full = Image.open(OUT_SIGNS / "station_boards_albedo.png")
    crop_dir = Path("Docs/Screenshots/Overhaul")
    crop_dir.mkdir(parents=True, exist_ok=True)
    full.crop((0, 0, 1024, 256)).save(crop_dir / "sign_sansad_junction_closeup.png", optimize=True)


def soften_ballast_texture():
    """Smooth harsh sub-pixel gravel grain slightly to prevent shimmer on WebGL while keeping macro depth."""
    raw_dir = CACHE / "ballast"
    cand = sorted(raw_dir.glob("*diff*")) or sorted(raw_dir.glob("*albedo*"))
    src_path = cand[0] if cand else (OUT_PBR / "ballast_albedo.png")
    img = Image.open(src_path).convert("RGB").resize((512, 512), Image.Resampling.LANCZOS)
    soft = img.filter(ImageFilter.GaussianBlur(radius=0.65))
    arr = np.asarray(img, dtype=np.float32) * 0.55 + np.asarray(soft, dtype=np.float32) * 0.45
    Image.fromarray(arr.clip(0, 255).astype(np.uint8), "RGB").save(OUT_PBR / "ballast_albedo.png", optimize=True)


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
