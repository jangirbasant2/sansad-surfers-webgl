# Sansad Surfers: Rail Se Sansad — Phase 2 Design Bible

> **Phase 2 Specification** — Playable character roster, chaser & cameo characters, Indian parody power-ups, core runner mechanics, and satirical UI copy.

---

## 1. Strict Satire & Creative Parody Rules
- Zero real politicians' names, zero real party symbols/logos, zero real campaign slogans, zero cloned voices.
- Every character is an affectionate, bouncy, chubby caricature with original parody naming and cartoon gibberish barks.
- **Mandatory Startup / Menu Satire Notice (English + Hindi Toggle):**
  - **EN:** *"DISCLAIMER: Sansad Surfers: Rail Se Sansad is a fictional work of political satire, cartoon caricature, and parody created purely for humor and entertainment. All characters, stations, headlines, and events are wholly fictional and bear no official affiliation with or endorsement by any real individual, political party, or government body."*
  - **HI:** *"अस्वीकरण: 'संसद सर्फर्स: रेल से संसद' केवल हास्य और मनोरंजन के लिए बनाया गया एक काल्पनिक व्यंग्य (पैरोडी) खेल है। इसके सभी पात्र, स्टेशन, समाचार और घटनाएँ पूरी तरह काल्पनिक हैं और किसी भी वास्तविक व्यक्ति, राजनीतिक दल या सरकारी संस्था से इनका कोई संबंध नहीं है।"*

---

## 2. Playable Character Roster (5 Caricatures)

All 5 characters share a standardized cartoon Humanoid proportion rig (`~1.65 m` height, wide chubby torso, bouncy belly anchor, oversized head, stubby tapered limbs) so locomotion, jump, roll, stumble, power-up flight, and menu idle animations work seamlessly across the entire roster while each character maintains an unmistakable **flat-black silhouette**, distinct color scheme, and signature animated accessory.

| ID | Parody Name | Unlock Cost | Visual Silhouette & Palette | Signature Prop / Physics | Funny 1-Line Bio |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `mitra` | **Mitra Runner** *(Default)* | `0` Coins (Unlocked) | Chubby round torso, neat white beard & mustache, stylish rimless glasses, bright saffron Nehru vest (`#FF6D1F`) over cream kurta (`#F5EFE0`), golden jutti-sneakers | Bouncy belly jiggle + cheerful dramatic camera wave in menu | *"Always ready for a high-speed rail yatra — zero stops, maximum photo-ops!"* |
| `padyatra` | **Padyatra Pal** | `150` Coins | Round-cheeked energetic sprinter, dark tussled hair tuft, crisp ivory polo-kurta (`#FAF6EC`), cobalt hiking backpack (`#1D56A3`), coral sneakers | Bouncing backpack straps & nonstop upbeat arm pump | *"Walked 3,000 km for fitness; now sprinting the express track!"* |
| `megaseth` | **Mega Seth** | `350` Coins | Extra-round jolly business magnate, navy suit blazer (`#263459`), gleaming marigold-gold waistcoat (`#E5A124`), round monocle/glasses | Swinging golden briefcase & twinkling stock-ticker aura | *"Buying every railway platform one Kursi Coin at a time!"* |
| `muffler` | **Muffler Uncle** | `600` Coins | Cozy chubby figure with round spectacles, oversized forest-teal sweater (`#2A7B76`), iconic red-and-yellow striped muffler (`#C42B31`/`#F7C600`), comfy sandals | Real-time trailing multi-segment scarf/muffler physics | *"Wrapped up warm and running strictly on common-man energy!"* |
| `chaibhaiya` | **Chai Bhaiya** | `900` Coins *(Bonus 5th)* | Wiry-round platform sprint legend, bright station-yellow apron (`#F7C600`), crisp white headband/cap, navy tee | Balancing tray with 3 clay *kulhads* emitting subtle steam | *"Hot masala chai delivered to your moving Vande Bharat roof in 3 seconds!"* |

---

## 3. The Chaser & Comedy Sidekicks

- **Chaser — `Hawaldar Whistle` (Chubby Railway Security Guard):**
  - **Look:** Khaki uniform (`#B39863`), maroon peak cap (`#8E2430`), oversized handlebar mustache, wide shiny belt, brass whistle, waving lathi/clipboard.
  - **Behavior:** Launches behind the player at run start (`1.8 m` behind -> falls back to `6.0 m` out of frame after 4s). If the player clips a soft edge (train side-brush, stumble barrier, or curb), **Stumble State** triggers: `Hawaldar Whistle` blows his brass whistle, sprints up right behind the player (`1.35 m`) for `8.0 s` with an animated warning indicator; avoiding another stumble for `8.0 s` causes him to trip and fall back! A second stumble while he is close—or any head-on train/wall collision—triggers **Caught / Bonk!**
- **Comedy Cameo — `Gaiyya Ji` (Stubborn Stray Cow) & `Sheru` (Platform Pup):**
  - Plump spotted cartoon cow standing proudly near the starting gate of *Sansad Junction* munching marigold petals (waves tail & lets out an occasional soft `moo` Easter egg when passing station platforms!).
  - Energetic little Indian indie dog (`Sheru`) cheering along station platforms with a wagging tail.

---

## 4. Indian Parody Power-Ups & Shield

| Generic Equivalent | Parody Power-Up | Visual 3D Pickup & Active Rig | Duration & Gameplay Effect |
| :--- | :--- | :--- | :--- |
| **Coin Magnet** | **Vote Magnet** | Giant golden horseshoe-megaphone orbiting player + golden wave rings | Pulls all `Kursi Coins` across all 3 lanes directly to the player (`10 s`) |
| **Jetpack** | **Pushpak Chai-Kettle** | Brass rocket-kettle backpack with marigold & tricolor steam thrusters | Elevates player `6.5 m` above trains at `1.45x` speed over a sky highway of bonus coins (`8 s`) |
| **Super Sneakers** | **Jumla Springs** | Giant coiled neon-saffron spring *chappals* attached to feet | Boosts jump height `1.75x` so a single jump leaps straight onto train roofs (`10 s`) |
| **2x Score Multiplier** | **Exit Poll 2x** | Spinning golden ballot-newspaper badge + floating paper confetti | Doubles all distance score & coin score multipliers (`12 s`) |
| **Hoverboard Shield** | **Flying Auto-Rickshaw** | Iconic green-and-yellow hovering auto-rickshaw chassis under the player (`Space` / Double-Tap) | Protects for `12 s` (30s cooldown or consumable shield charge; absorbs 1 fatal train impact with *PEEP-PEEP* horn, confetti burst, invulnerability window, and zero speed loss!) |

---

## 5. Core Endless Runner Tuning & Track Grammar

- **3 Lanes:** `x = -2.6 m` (Left), `0.0 m` (Center), `+2.6 m` (Right). Smooth `0.11 s` exponential/ease lane dash with **input buffering (`0.16 s`)** so rapid swipes/key presses never drop!
- **Vertical Physics:** Crisp arcade gravity (`-34 m/s²`), base jump velocity (`12.8 m/s` -> `~2.4 m` peak height, clearing low barriers easily; `Jumla Springs` -> `17.2 m/s` -> `~4.35 m`, clearing train roofs at `3.4 m`!).
- **Roll / Slide (`0.65 s`):** Shrinks collider height to `0.65 m`, tilts character into low slide tuck, and cancels airborne jumps cleanly into a fast-drop slam!
- **Sloped Ramps onto Train Roofs:** Stationary ICF Blue and LHB Rajdhani coaches feature angled yellow/black steel access ramps so players can sprint smoothly onto `3.4 m` train roofs and leap roof-to-roof!
- **Chunk Pooling:** `ObjectPool` recycles `36 m` track segments (`7` active chunks ahead + `1` behind = `~288 m` visible curved track) with zero runtime `Instantiate`/`Destroy` GC churn during gameplay.
- **Dynamic Speed Curve:** Starts brisk at `14.5 m/s`, smoothly ramps up to `28.5 m/s` over distance with subtle camera FOV kick (`56° -> 66°`) and speed-line streaks.

---

## 6. *The Daily Jumla* Game-Over Headline Bank (Sample Headlines)
- *"BREAKING: Sources say Chai Bhaiya demands compensation after Flying Auto-Rickshaw landed on Vande Bharat!"*
- *"EXIT POLL ALERT: Projections confirm you were 100% about to beat your high score — margin of error: 1 train!"*
- *"SANSAD EXPRESS: Hawaldar Whistle awarded 'Fastest Waddle of the Year' after dramatic platform sprint!"*
- *"AAJ KA MUDDA: Stray cow spotted cheering near Chai Chowk while commuter forgets to duck under 25kV gantry!"*
- *"SPECIAL BULLETIN: Jumla Springs recall issued after runner overshoots Sansad Junction entirely!"*
- *"RAIL BUDGET UPDATE: Kursi Coins surge 400% following daring rooftop sprint across three Rajdhani coaches!"*
