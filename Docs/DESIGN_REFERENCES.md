# Sansad Surfers: Rail Se Sansad — Visual & Satire Design References

> **Phase 1 Audit Document** — Grounded in web research on `fightkaro.com` (*Sansad Showdown*), Indian Railways rolling stock & station architecture, and stylized caricature proportions, aligned with the Unity 6.3 URP Art Direction floor.

---

## 1. Satire & Humor Reference (`fightkaro.com` — *Sansad Showdown*)

- **Core Tone & Guardrails:** Affectionate, cartoon political parody & meme culture (*The Great Kursi Fight* / *Sadak Se Sansad* vibe). Strictly **zero real politicians' names, zero real party logos, zero real slogans, and zero cloned voices**. Every character is an exaggerated, funny chubby caricature with an original fictional parody name.
- **Parody Naming Archetypes (from *FightKaro*):**
  -Punchy desi-English mashups & character tropes: *MitraMan*, *Yatra Boy*, *Crorepati Chacha*, *Checkmate Kid*, *Dozer Dada*, *Toll Man*, *Ghar Mantri*.
  - Our runner's original parody roster & world names follow the exact same rhythmic energy without copying FightKaro's characters directly:
    - **Title:** `SANSAD SURFERS: RAIL SE SANSAD` (with subtitle `THE GREAT KURSI RUN`)
    - **Stations:** `SANSAD JUNCTION`, `JUMLA NAGAR`, `CHAI CHOWK`, `KURSI NAGRI`, `LOKTANTRA TERMINUS`
- **Satirical UI & World Gags:**
  - ***The Daily Jumla* / *Aaj Ka Mudda* Newspaper UI:** Game-over and milestone popups styled as mock breaking-news front pages with bold sensational headlines and absurd "Sources say..." sub-decks.
  - **Chai & Stray Cow Cameos:** Kulhad chai tapri stalls on platforms, steam puffs, and a comical stubborn **stray cow** blocking the starting platform lane / cheering from platforms.
  - **Mandatory Satire Disclaimer:** Startup / Main Menu toggleable **English + Hindi** notice explicitly stating the game is fictional political satire and parody made purely for humor and creative entertainment, completely unaffiliated with any real politician, political party, or government body.

---

## 2. Indian Railways Visual References

Real rolling-stock proportions (approx. `3.24 m` wide, `4.14 m` tall, scaled to `~2.4 m` lane width in endless-runner gameplay so 3 parallel tracks read clearly at speed):

| Train Variant | Body Livery & Accent Stripes | Nose & Roof Silhouette | Gameplay Role |
| :--- | :--- | :--- | :--- |
| **Vande Bharat Express** (2 Liveries: White/Blue & Saffron/Grey) | Crisp ivory white `#F4EFE6` + deep royal cobalt `#1B4D9B` band **OR** vibrant saffron `#F47B20` + charcoal slate `#3E444D`, dark masked cabin visor | Sleek aerodynamic wedge nose cone, flush aerodynamic roof cowling concealing AC pods, subtle glowing twin LED headlights | Fast oncoming express train (played with dual-tone horn!) |
| **Classic ICF Blue Express** | Iconic postal/rail blue `#1F5CA9`, crisp cream-white window strip `#F5EFE0`, diagonal yellow `#F4C430` hazard/general-compartment end stripes | Rounded blunt steel front with twin circular headlamps + red tail lamp, ribbed arched corrugated roof with cylindrical vents & overhead water hatches | Stationary climbable coaches (with sloped front ramp!) & medium-speed trains |
| **LHB Rajdhani / Shatabdi** | Crimson-garnet red `#B8292F` upper/lower shell, warm silver-cream `#DDD6C7` window band, golden-ochre `#E8A825` trim stripe | Boxy chamfered diesel/electric WAP-style nose or smooth LHB coach end with yellow chevron bumper, corrugated roof with chunky boxy RMPU AC units | Long double-coach train sets & elevated roof-running stretches |
| **Mumbai Local (EMU)** | Brushed steel-grey `#B9C0C8` body with bold maroon `#7C223B`, bright marigold-yellow `#F7B500`, and purple/green stripe bands | Curved suburban flat-front cab with protective metal window grilles, prominent yellow-black bumper guard, and **tall scissor pantograph** + resistor grids on roof | Suburban shuttle trains with visual roof silhouettes (pantograph hazards/landmarks) |

### Indian Railway Station & Track Environment
- **Track Bed:** Crushed grey-warm stone **ballast** (`#7D746B`) with repeating prestressed **concrete sleepers** (`#ACA59B`) and twin steel rails (`#545B64`) with bright specular top edges across all 3 lanes (`x = -2.6, 0, +2.6`).
- **Yellow Concrete Station Nameboards:** High-visibility mustard yellow `#F5C400` concrete monoliths with crisp black border and bold black typography (`SANSAD JUNCTION / संसद जंक्शन — MSL 216m`).
- **25kV OHE Catenary Portal Gantries:** Galvanized steel lattice/H-beam masts flanking the tracks with cross-arms, ceramic insulator stacks, and taut overhead catenary wire lines (some low gantries act as roll/slide hazards!).
- **Platform Architecture & Props:** Corrugated cobalt-blue / terracotta-orange canopy roofs supported by painted pillars draped with **orange & yellow marigold (*genda*) garlands**, red/yellow painted safety bollards, wooden **Chai Tapri** kiosks with steaming brass kettle & clay *kulhad* stacks, newspaper stands (*The Daily Jumla*), and sandstone Lutyens' colonnade + central dome (**Sansad Bhavan** & **India Gate** arch) rising on the golden-hour horizon.

---

## 3. Funny Caricature Proportions & Motion Language

- **Chunky Chibi Caricature Ratios:**
  - Head-to-body ratio `~1 : 1.35` (oversized expressive cranium with rounded pillow cheeks, prominent nose, expressive thick eyebrows, custom glasses/beard/muffler silhouettes).
  - **Chubby Torso:** Wide pear/bean belly (`X/Z` bulge ~1.25x chest width) that visibly bounces and wobbles (`secondary belly spring`) on each stride and jump landing.
  - **Short Tapered Limbs:** Stubby cartoon arms & legs (`0.8x` distal taper toward wrists/ankles), oversized playful shoes (*jutti* / bright sneakers / bouncy spring *chappals*).
  - **Flat-Black Silhouette Test:** Every playable avatar and the chasing security guard must be instantly recognizable in pure silhouette via signature headgear/hair/beard/muffler/belly/prop shapes.
- **Squash, Stretch & Overlapping Action:**
  - Jump takeoff: vertical stretch (`Y 1.18, XZ 0.88`); Jump landing: exaggerated squash (`Y 0.78, XZ 1.18`) snapping back via `OutBack` easing.
  - Run cycle: brisk `~3.2 Hz` comical waddle-sprint with `±6°` lateral body roll, arm/leg swing, and trailing coat/muffler/belly follow-through.

---

## 4. Art Bible & Single-Source Color Palette (URP Toon)

1. **Style Statement:** *Vibrant golden-hour Indian editorial-cartoon cel-shading: warm saffron & sandstone daylight, crisp 2-band stylized toon shading with dark-indigo rim outlines, chunky rounded caricatures, and classic horizon-curved endless tracks.*
2. **Core Palette (`Palette.cs`):**
   - `TrackBallast`: `#7C7267` (warm crushed stone) & `SleeperConcrete`: `#B5ADA1`
   - `SandstoneWarm`: `#E0B483` (Sansad dome & platform trim) & `PlatformConcrete`: `#D7CEBE`
   - `MarigoldGold`: `#F5A623` & `SaffronAccent`: `#FF6D1F` (garlands, Vande Bharat II, hero jacket, coins `#FFD23F`)
   - `RailwayBlue`: `#1D56A3` (ICF coaches, canopy accents) & `RajdhaniRed`: `#C42B31` (LHB coaches, barriers)
   - `StationYellow`: `#F7C600` (station boards & hazard stripes)
   - `SkyZenith`: `#4B8CE8` & `SkyHorizon`: `#FFE3A8` (warm golden-hour Indian sky gradient + horizon haze `#F5D4A0`)
   - `ShadowIndigo`: `#2D3154` (cool slate-indigo toon shadow tint & outline ink — **never pure black**)
3. **Lighting Mood:** Late-afternoon golden-hour North Indian sunlight (`#FFF0D4`, intensity `1.25`, `42°` elevation angled across the track), cool-sky / warm-sandstone gradient ambient (`#6D92C9` sky / `#B89E82` equator / `#46393A` ground), ACES/Neutral URP post-processing with selective HDR Bloom (`threshold 1.05, intensity 0.32`) making coins, power-ups, and headlights gleam.
