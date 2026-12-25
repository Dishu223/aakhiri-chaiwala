# *Ek Cup Aur* — Prototype Execution Plan & Feature Phasing

> **Purpose:** Turn your full `#01`–`#93` roadmap feedback into a crisp, realistic **build plan**: what we implement **RIGHT NOW** to finish a rock-solid, wildly addictive **Complete Playable Prototype (Phase 0)**, what waits for **Alpha / Vertical Slice (Phase 1)**, and what belongs in **Full Production (Phase 2)**.
>
> **Companion Docs:** [WHATS_NEXT_ROADMAP.md](file:///C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype/docs/WHATS_NEXT_ROADMAP.md) · [ASSETS_CATALOG.md](file:///C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype/docs/ASSETS_CATALOG.md) · [PLAYTEST_REPORT_AND_IDEAS.md](file:///C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype/docs/PLAYTEST_REPORT_AND_IDEAS.md)

---

> [!IMPORTANT]
> **CRITICAL STORY LOCK (`#82` = EXPLICITLY NO)**
> **Do NOT add daughter phone calls, voicemails, or written notes.** Your daughter (3–4 years old) is **paralysed, non-verbal, and cannot write**. She must **never** be able to communicate what happened the night of the fire until the ending — when she reveals the truth solely through a **rough crayon drawing on drawing paper (`#81`)** depicting the kitchen on fire with her mother and brother burning. Every future story/AI agent must honor this constraint.

---

## 1. Decision Summary (From Your Full Review)

| Status | Count | Notes |
|---|---:|---|
| **YES — Build in Prototype (Phase 0)** | **37** | High-fun core cooking, Apex-style HUD (`#77`), stray dogs (`#18`), spill-slip comedy (`#45`), 500+ dialogues (`#55`/`#56`), kettle/cases/mixer/dishwashers, weather & raincovers, starter *Chhotu*, stats/prices/UPI QR |
| **YES — Defer to Alpha / Vertical Slice (Phase 1)** | **22** | Bigger new characters (*Vlogger*, *Office Suits*), *Baraat*, *Cow*, *BMC* polish, *Kaka*, universal side-wing module (`#66`), drivable basket cycles (`#68`), custom banners, Polaroids |
| **YES / MAYBE — Defer to Full Production (Phase 2)** | **11** | New train/tracks map (`#23`), festival weeks (`#29`), multi-district empire (`#60`), AI 2D art & crayon reveal pack (`#67`/`#81`), Lyria score integration (`#92`), ending tribute (`#93`) |
| **NO — Explicitly Excluded** | **2** | `#74` (keep economy simple for now — no complex inflation/loans yet) · `#82` (**Story Lock** — no calls/notes from daughter!) |
| **Not Selected / Optional Backlog** | **21** | Items skipped in your pass (`#2`, `#5`, `#25`, `#30–#33`, `#36`, `#38–#39`, `#44`, `#46`, `#53–#54`, and unselected micro-items) |

---

## 2. Phase 0 — Complete Playable Prototype *(BUILD RIGHT NOW)*

Goal: **A single, cohesive, super-addictive 1-day-to-multi-day playable loop** where cooking, serving, cleaning, hiring, upgrading, shopping, and street comedy all work end-to-end with zero placeholder confusion.

### Sprint P1 — UI Readability, Visual Identity & Quick Tactile Wins
*Highest polish jump per hour; unlocks everything else cleanly.*

| # | Feature | Your Specific Design Twist | Concrete Implementation Scope |
|---|---|---|---|
| **#77** | **Apex-Style Item Inspection Card** | *"UI like Apex Legends showing up when aiming at an item"* | Rebuild world-aim prompt card inspired by your uploaded reference: left **category icon + color bar** (Brew / Cup / Spice / Tool / Case / Furniture / Delivery), bold title, concise description, **tag chips** (`EMPTY`, `HOT`, `LOCKED`, `×4`), **hold/tap keycaps** (`[E]`, `[R]`, `[Q]`), and bottom **"Replace / Active Hand"** slot strip — styled in our **"Chai Dusk"** espresso/brass/parchment palette (no neon sci-fi purple!). |
| **#43a** | **Strict Gender-Matched NPC Names** | *"Male names must only go to male characters, females to females"* | Split name pools in `AmbientNpcSpawner.cs` (`MaleNames`, `FemaleNames`) tied explicitly to the spawned NPC's visual gender flag. *(Full 12+ Regulars heart cards follow in Sprint P3/Phase 1.)* |
| **#01** | ***Channi* Strainer + Rim Smack** | Yes | Grab/snap wire strainer over cups; tea-leaf sludge builds up until smacked on `Prop_Dustbin` rim (`*thak-thak*`). |
| **#14** | **Buyable Lighters** | *"Different style lighters from shop"* | Starter ₹2 matchbox (occasional fizzle) + Shop-buyable **Piezo Spark Lighter**, **Brass Windproof Lighter**, and **Long-Nozzle Igniter**. |
| **#13** | ***Gamchha* Counter Wipe** | Yes | Folded cloth clipped to rail; wipe counter smears for a crisp cleanliness/glint boost. |
| **#08** | ***Kulhad* Water-Dunk & Shatter** | Yes | Brief clean-water dip adds `Wet Clay Aroma +₹3`; dropping on asphalt shatters into sweepable shards. |
| **#78** | **Unlimited Real-Time Cash Note Jar** | *"Jar with notes filling realtime as we receive cash (unlimited capacity)"* | Glass counter jar that visibly stacks more rolled/folded ₹10/₹20/₹50/₹100 note bundles dynamically as `CashINR` climbs + *Bohani* first-sale chime! |
| **#87** | **Tuned Glass Clink Stack Melody** | Yes | Ascending pitch tinkling when stacking/grabbing `CuttingGlass` and loading `ServingTray`. |
| **#89** | **Brass Bell Call-to-Crowd** | *"Similar funny dialogues for this"* | Ring bell to draw heads toward stall; spamming 5× triggers funny Hinglish scolding bubbles (`"Bas kar bhai, mandir hai kya!"`). |
| *Fix* | **Minor UI Tweaks** | *(From visual audit)* | Make `MainMenuUI` Settings slider handles circular (`20×20`) & add `FoodCaseKindIndex` fallback name inside `DeliveryCrate.PromptTitle`. |

### Sprint P2 — Real Multi-Station Cooking, Storage, Pricing & Phone Tools
*Turns `AdvancedThela` from a diorama into a thrilling real business.*

| # | Feature | Your Specific Design Twist | Concrete Implementation Scope |
|---|---|---|---|
| **#04** | **Live *Kadhai* Frying** | Yes | Wire `Kadhai` on `AdvancedThela` to fry raw **Samosa** & **Bread Pakoda** (sink → sizzle → golden float → burnt smoke!). |
| **#06** | **Pressure Cooker *Seeti* Counter** | Yes | Count 3 whistles for *Poha/Chana* prep before #4 blows steam everywhere. |
| **#09** | ***Bun-Maska* + Buyable Empty Display Cases** | *"Buy empty cases & store prepared food like bun maska for bulk prep!"* | Toast halved *bun* + butter slap on *tawa*; allow buying **Empty Display Cases** in Phone Shop to bulk-store prepared *Bun-Maska*, *Samosa*, *Pakoda*, or *Poha*! |
| **#12** | **Buyable *Ketli* Thermos** | *"Holds tea hot whole day; 1 tea type per ketli; dynamic name!"* | Buy empty steel *Ketli* flasks (holds 6–8 servings warm all day). Pouring a batch inside locks it to that recipe and **auto-renames it** (e.g., `Adrak-Gud Ketli (6/6)`). |
| **#24** | **Sharbat & Nimbu Paani + Buyable Mixer** | *"Direct buy (expensive) OR raw nimbu + buyable mixer (cheaper)"* | Add **Sharbat** (direct shop bottle) & **Nimbu Paani** (direct expensive pack OR buy raw **Nimbu** + **Mixer** appliance to blend cheaply!). |
| **#11** | **Bucket + Buyable Water Purifier** | *"Buy water purifier from shop & fill it with the bucket!"* | Finite `WaterJug` pours; buy a **Water Purifier** dispenser on the stall and refill it with a carried water **Bucket** from the street handpump. |
| **#03** | **Floating *Malai* Skim** | Yes | Hot pure milk builds shimmering *malai* layer; skim for **Special *Malai* Chai (+₹8)**. |
| **#07** | **Chutney Squeeze Swirl** | Yes | Quick *pudina*/*imli* drizzle over snack plates for `+₹4` chef bonus. |
| **#10** | **Low-LPG Sputter & Cylinder Tilt** | Yes | Flickering low-gas warning + tilt red cylinder for emergency last cups. |
| **#75** | **Dynamic Safe Pricing & Reputation** | *"Set prices of all items; safe limit per product based on rep & stall level!"* | Phone **Menu Prices** app: adjust price of every tea/snack; shows a **Safe Limit Range** scaled by stall level + reputation. Overpricing sharply drops customer arrivals & triggers shock bubbles! |
| **#70** | **Mutable UPI QR Soundbox** | *"Small QR box, mutable by interacting (voiceover later)"* | Counter laminated QR standee: `[E]` toggles **Mute / Unmute**; plays placeholder chime + floating text hook ready for real voiceover later. |
| **#76** | **Thermal *Hisab* End-of-Day Receipt** | Yes | Animated paper receipt on sleep showing sales, tips, expenses, rent, net profit & surgery savings bar. |
| **#62** | **Stats & Achievements Tracker** | *"Track every stat + trophies like brewed 1000 adrak chai"* | Persistent `PlayerStatsTracker.cs` logging every brew, recipe, cup, slip, dog fed, fine, rupee — with unlockable **Trophy Badges** in Phone! |
| **#73** | **Phone *Udhhaar* (*Khata*) Notebook** | *"Trackable in phone"* | Clean Phone tab tracking regulars' open credit balances & payday settlements. |

### Sprint P3 — Living Street, Dog AI, Comedy Physics & 500+ Dialogues
*Makes the world feel alive, hilarious, and genuinely Indian.*

| # | Feature | Your Specific Design Twist | Concrete Implementation Scope |
|---|---|---|---|
| **#18** | **Stray Indie Dog Companion** | *"Dedicated animations: eat biscuit, wag & stay, sleep near thela, happy run, leave!"* | Use imported `dog_base`, `dog_base_sit`, `dog_base_sleep`, `dog_beagle` from `Sort Them Paws`! Toss Parle-G → full state machine (`Approach → Eat → WagStay / Sleep / HappyRun / Leave`). |
| **#45** | **Spill-Slip Comedy Chain** | *"Throw chai → passerby comments; hit someone so they RUN over chai → they SLIP!"* | Throwing filled cup creates road/sidewalk puddle; walkers comment as they pass; **running NPCs** (e.g., hit by broom/throw!) trigger **cartoon slip, tumble & yell**! |
| **#48** | **Customer Drink/Eat Anim + Tiered Dishwashers** | *"Drop cups on thela OR buy/upgrade dishwashers of different sizes beside thela!"* | Add hand-to-mouth **sip & eat animations** (`#52` compatible!) + empty cup return; buy **Small / Medium / Large Dishwashers** placed beside the thela, each **upgradeable for wash speed**! |
| **#55, #56, #91** | **500+ Unique NPC Dialogues + Bubbles** | *"Drop a dedicated agent! M-M, F-F, M-F, neutral, satire, no copyrights + Chowkidar wisdom!"* | Spawn a dedicated **`dialogue-writer` agent** producing `Assets/_Game/Data/npc_dialogues.json` (**500+ original lines** — gossip, funny/serious/info, gentle real-world satire, zero copyrighted names, *Chowkidar* late-night wisdom, bell-spam lines, slip reactions) + clean world-space **speech bubbles**. |
| **#41** | **Daily Morning *Kachra Gaadi*** | *"Comes daily morning to pick up trash automatically!"* | Stylized municipal waste van rolls through every morning (~7:00 AM), chime plays, auto-clears stacked bin trash & awards tidy-street bonus! |
| **#34** | **Fogged Display Glass Wipe** | *"Tiny cleaning bonus"* | Drag-wipe cloudy display glass for clear shine + tiny cleanliness % boost. |
| **#35, #37, #40** | ***Agarbatti/Diya*, Dropped Wallet, Cash Change** | Yes | Dusk incense calm buff, chase-and-return dropped wallet for big tip, optional quick-change cash drawer prompt. |
| **#85, #88, #90, #84** | **Lights, Steam/Heat, Tin-Roof Audio & Fire Echo** | *"Do nicely!"* | Sequential *jhalar* bulb pop-on, dawn steam breath / oil shimmer, dynamic **under-awning tin-roof rain filter**, subtle `1.8s` boil-over fire-memory echo. |
| **#86** | **Layered *Chauraha* Soundscape** | Yes | Directional ambient beds (horns, cycle bell, crows, temple bell, crickets). |

### Sprint P4 — First Weather, Events & Starter Staff
*Completes the prototype with dynamic tension and automation.*

| # | Feature | Your Specific Design Twist | Concrete Implementation Scope |
|---|---|---|---|
| **#15, #27, #72** | **Rare Weather + Toggleable Raincovers + Umbrellas** | *"Raincovers as cosmetics on ALL thelas (toggle anytime)! Buyable umbrella shelters for bonus rep!"* | Occasional rare rain/dust event + Phone *Mausam* forecast. Toggleable **Raincover cosmetic** on starter & flagship thelas (stops dust/rain dilution `#27`!); buyable **Umbrella Shelters** placed near stall protect waiting customers & grant bonus reputation! |
| **#16** | **Power Cut (*Bijli Chali Gayi*)** | *"Superb cozy lighting!"* | Streetlights snap dark; flip lantern/LED emergency bar for warm amber cozy shadows & tip boost. |
| **#20, #22, #50** | **BMC Raid, *Aarti* Rush & Constable** | Yes | 18s stool/cart scramble raid, 7 PM temple rush, patrolling **Constable NPC** (new character!) warning after 3 bonks. |
| **#58** | ***Chhotu* Helper (Starter Role System)** | *"Assign roles: Pourer, Cleaner, Runner, Chef — different wages; underpaying = mistakes!"* | Hire 1 *Chhotu* helper on Phone with selectable role + wage slider (`Underpaid` = occasional wrong cup/spill; `Fair/Generous` = reliable & fast!). |
| **#71** | **Phone Bulk Orders → Assign to *Chhotu*** | *"Select orders on phone and assign Chhotus to handle them!"* | Bulk *GupShup* catering jobs on Phone with `"Do Myself"` or `"Assign Chhotu"` button. |

---

## 3. Phase 1 — Alpha / Vertical Slice *(BUILD LATER, AFTER PROTOTYPE LOCK)*

*High-value content & new character rigs — cleanly deferred so Phase 0 stays tight and playable.*

- **New Special Characters:**
  - **`#26` Indian Vlogger Couple** (skinny guy with big hair & glasses + skinny wife, original parody inspired by vlog tropes — zero copyrighted names!)
  - **`#47` Suited Corporate Office Group** (suits + glasses, 4-person bulk order!)
  - **`#50` Full Constable Uniform Model** (promoted from prototype placeholder in Blender)
- **Major Street Events:**
  - **`#17` *Baraat* Wedding Procession** (dhol-tasha, dancing guests, serving **Sharbat** instead of chai!)
  - **`#19` Sacred Cow *Chauraha* Traffic Jam** (auto horns, lure gently with peel)
  - **`#21` Very Rare Gully Cricket Ball Crash** (low spawn chance!)
  - **`#28` Winter *Kohra* Fog + Buyable Heaters**
  - **`#42` *Patang* Kite Catch**
- **World & Business Depth:**
  - **`#43b` Full 12+ Regulars w/ 5-Heart Loyalty Cards**
  - **`#49` Newspaper Squatter**, **`#51` Rival Tapri**, **`#52` Couple Sharing Kulhad**
  - **`#57` Full 5-Tier Stall Evolution** (*Chatai* → *Thela* → *Flagship* → *Tapri* → *Platform Lease*)
  - **`#59` Night-Shift *Kaka*** (skip/sleep time → auto-collect night earnings next morning w/ toast!)
  - **`#61` Custom Roadside Banner Ad Stands** (selectable templates!) & Kulhad Clay Stamp
  - **`#63` Buyable Icebox / Mini-Fridge**, **`#64` Utensil Rack Compartment**, **`#65` Permit Patio & Umbrella Storage Zone**
  - **`#66` Universal Modular Side-Wing Expansion** *(extra attachable platform where ANY item — nimbu barrel, wing, umbrella stand, mixer, purifier — can be mounted equally!)*
  - **`#68` Drivable Basket Cargo Cycle**
  - **`#80` *Chai-Cam* Polaroid Snapshots**

---

## 4. Phase 2 — Full Production & Story Release *(FINAL GAME)*

- **`#23` Railway Crossing Gate Surge** *(requires a brand-new train station & tracks map!)*
- **`#29` Full Calendar Festival Weeks** (Holi, Diwali, Rakhi decorations & limited recipes)
- **`#60` Multi-District Satellite Stalls** (assign multiple *Chhotus* across stalls)
- **`#67` AI-Generated 2D *Truck-Art* Posters & Cosmetics**
- **`#69` *Chai Mela* Endgame Rush**
- **`#79` 3 Economy Modes** (*Asli Hustle* / *Cozy* / *Sandbox*)
- **`#81` Consistent AI Crayon Drawings on Drawing Paper** — **primary vehicle for the entire 5-act father-daughter story**, culminating in the final burning-kitchen reveal drawing *(strictly honoring `#82 = NO`!)*
- **`#83` Gas-Lighter Hand Hesitation** (subtle post-boil-over trauma beat)
- **`#92` Full Lyria Adaptive Soundtrack Integration** (crossfading dawn/day/dusk/monsoon/night)
- **`#93` Post-Game Empty Red Stool & Marigold Tribute**

---

## 5. Detailed Lyria Music Prompts (`#92`) — Ready to Generate Now

> Generate each track as an **instrumental loop (2–3 min, no vocals)** and drop `.wav`/`.ogg` files into `Assets/_Game/Audio/Music/` later — I'll wire seamless crossfades to `TimeCycleController` and weather!

1. **Dawn / Early Morning Opening (`05:30 AM – 09:00 AM`)**
   > *"Warm acoustic Indian morning lo-fi instrumental, gentle bamboo bansuri flute melody over soft distant tabla pulse and subtle tanpura drone, hint of acoustic nylon guitar, calm hopeful neighborhood sunrise vibe, cozy street chai stall opening up, light organic percussion, no vocals, seamless loop, warm analog tape feel, 82 BPM, major pentatonic / Bhairav-inspired peaceful morning mood."*
2. **Midday Bustle / Radio Background (`09:00 AM – 04:30 PM`)**
   > *"Upbeat cozy Indian indie street-cafe instrumental, playful plucked sitar riffs and warm Rhodes electric piano chords, crisp light dholak and brushed shaker groove, sunny Mumbai crossroads energy, charming nostalgic transistor radio warmth, whimsical and catchy without being stressful, no vocals, clean seamless loop, 102 BPM."*
3. **Golden Dusk / Rush Hour (`04:30 PM – 08:30 PM`)**
   > *"Rich nostalgic Indian golden-hour instrumental, expressive warm sitar and soft violin harmony over steady melodic tabla groove, subtle brass bell chimes, glowing amber fairy lights and bustling evening tea adda atmosphere, slightly bittersweet yet deeply comforting, no vocals, cinematic indie sim soundtrack, seamless loop, 94 BPM."*
4. **Monsoon Downpour / Cozy Shelter (`Weather: Rain`)**
   > *"Cozy rainy-day Indian lo-fi ambient instrumental, soft muted bansuri flute and sparse warm santoor plucks floating over gentle lo-fi vinyl warmth, delicate slow tabla brush, intimate nostalgic shelter under a tin roof during Mumbai monsoon, soothing and emotional, minimal high-end so rain audio shines on top, no vocals, seamless loop, 74 BPM."*
5. **Quiet Late Night / Act 4–5 Heart (`09:30 PM – 04:30 AM`)**
   > *"Sparse deeply emotional solo Indian bansuri flute over faint tanpura drone and distant soft cello pad, vast quiet night street under a single glowing bulb, tender unspoken grief and quiet fatherly resilience, minimal slow phrasing with generous silence between notes, tearjerking yet peaceful, no percussion, no vocals, seamless loop, 62 BPM."*

---

## 6. Recommended Immediate Next Step

Once you approve this plan, **we launch Sprint P1 right away** (plus spawn the dedicated **`dialogue-writer` agent** in parallel to author the **500+ unique Hinglish NPC dialogues** JSON file!):
1. **Apex-style Item Inspection Card (`#77`)** matching your reference layout in our Chai Dusk theme
2. **Gender-matched NPC names (`#43a`)**, **Cash Note Jar (`#78`)**, ***Channi* Strainer (`#01`)**, **Buyable Lighters (`#14`)**, **Glass Clink Melody (`#87`)**, **Brass Bell Pulse (`#89`)**, and minor Settings/Delivery polish
3. **Dedicated `dialogue-writer` agent** writing `Assets/_Game/Data/npc_dialogues.json` (`500+` lines!)
