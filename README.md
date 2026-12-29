# Sansad Surfers: Rail Se Sansad

An upbeat, comical 3D Indian-railway endless runner built in **Unity 6.3 LTS (`6000.3.31f1`, URP)** targeting **WebGL**, inspired by the satirical energy of *FightKaro: Sansad Showdown*.

> **Satire & Parody Notice:** *Sansad Surfers: Rail Se Sansad* is 100% fictional political satire, caricature humor, and parody made purely for entertainment. It contains **zero** real politicians' names, party logos, campaign slogans, or cloned voices, and is completely unaffiliated with any real political figure, party, or government body. A bilingual **English / हिंदी (Devanagari)** satire notice appears at launch and can be reopened anytime from the Main Station menu.

## Play Online

- **Live WebGL Game (GitHub Pages):** `https://jangirbasant2.github.io/sansad-surfers-webgl/`
- **Target Build Footprint:** ~14.5 MB Gzip-compressed WebGL payload (`DecompressionFallback` enabled for zero-config static hosting)

## Controls

| Action | Desktop | Mobile / Touch |
|---|---|---|
| Switch Lanes | `Left` / `Right` Arrow or `A` / `D` | Swipe Left / Right |
| Jump / Spring Vault | `Up` Arrow or `W` | Swipe Up |
| Roll / Dive | `Down` Arrow or `S` | Swipe Down |
| Flying Auto-Rickshaw Shield | `Space` | Double-Tap or On-Screen `AUTO` Button |
| Pause / Resume | `P` or `Esc` | Top-Right `\|\|` Button |
| Quick Start / Retry | `Enter` | On-Screen `BOARD TRAIN` / `RUN AGAIN` |

*(Includes input buffering and coyote time for crisp Subway Surfers-style lane swaps and ramp jumps.)*

## Selectable Parody Roster

Unlockable purely via in-game **Kursi Coins** collected during runs (zero pay-to-win):

1. **Mitra Runner** (`0` coins — default) — Sleeveless bright saffron jacket, cream kurta, white beard & crest hair, rimless glasses.
2. **Padyatra Pal** (`150` coins) — Bouncy backpack traveler sporting cozy sneakers and campaign bedroll.
3. **Mega Seth** (`350` coins) — Extra-round jolly tycoon dashing with a golden briefcase.
4. **Muffler Uncle** (`600` coins) — Round spectacles, teal sweater, and dynamically fluttering red/yellow striped muffler.
5. **Chai Bhaiya** (`900` coins) — High-speed runaway vendor balancing a tray of terracotta kulhad cups.

**Chaser & Cameos:** Chubby khaki-uniformed **Hawaldar Whistle** chases closely with peak cap, handlebar mustache, whistle & lathi whenever you stumble—and **Gaiyya** cheers peacefully from station platforms beside chai tapri stalls.

## Indian Parody Power-Ups & Trains

- **Power-Ups:**
  - **Vote Magnet:** Pulls Kursi Coins across all 3 tracks.
  - **Pushpak Chai-Kettle:** Launches skyward above trains trailing warm marigold particles.
  - **Jumla Springs:** Springy saffron chappals for soaring direct leaps onto train roofs.
  - **Exit Poll 2x:** Doubles run score multiplier.
  - **Flying Auto-Rickshaw (Active Shield):** Press `Space` to hover on a flying green-and-yellow auto-rickshaw that absorbs 1 train impact in a burst of confetti and an auto *peep-peep* horn.
- **Trains:** **Vande Bharat Express** (Blue & Saffron aerodynamic liveries), **ICF Blue Express**, **Rajdhani Superfast LHB**, and **Mumbai Local EMU**, plus sloped boarding ramps and 25kV caution height gantries.
- **Game Over Headline Engine:** *The Daily Jumla* generates randomized breaking-news comedy headlines tailored to your run.

## Architecture, Art & Audio Audit

- **3D Pipeline:** All 25 character, train, environment, and power-up meshes modeled procedurally in Blender 5.3 with clean hierarchy pivots and rendered via a custom curved-world cel-shader ([SansadToonCurved.shader](Assets/Shaders/SansadToonCurved.shader)) & golden-hour gradient sky ([SansadSkyGradient.shader](Assets/Shaders/SansadSkyGradient.shader)).
- **Audio Pipeline:** WAV assets audited with Python. See [Docs/AUDIO_AUDIT.md](Docs/AUDIO_AUDIT.md) and [audio metrics](Docs/audio_metrics.json).
- **Pacing and comedy:** [Controls, reactions and local audio](Docs/PACING_AND_COMEDY.md) and [research shortlist](Docs/COMEDY_IDEAS.md).
- **WebGL Performance:** See [Docs/PERFORMANCE.md](Docs/PERFORMANCE.md) and [Docs/SCENE_METRICS.json](Docs/SCENE_METRICS.json).
- **Design Documentation:** [Docs/DESIGN_REFERENCES.md](Docs/DESIGN_REFERENCES.md) & [Docs/DESIGN_BIBLE.md](Docs/DESIGN_BIBLE.md).
- **Automated Tests:** EditMode ([SansadEditTests.cs](Assets/Tests/EditMode/SansadEditTests.cs)) & PlayMode ([SansadPlayTests.cs](Assets/Tests/PlayMode/SansadPlayTests.cs)), plus WebGL headless Chromium Playwright verification.

## GitHub Actions CI/CD Auto-Deploy Setup

The `gh-pages` branch contains the published build. The local release builder is available under Tools → Sansad Surfers → Build WebGL. The resulting player can be published to the existing Pages branch. To enable automatic cloud rebuilds on every push to `main`:

1. Obtain your base64/XML `UNITY_LICENSE` (Unity Personal `.ulf`) following [GameCI Activation](https://game.ci/docs/github/activation).
2. In **Repository Settings → Secrets and variables → Actions**, add `UNITY_LICENSE` (and optionally `UNITY_EMAIL` / `UNITY_PASSWORD`).
3. In **Repository Settings → Pages**, change **Source** from `Deploy from a branch (gh-pages)` to **GitHub Actions**.
