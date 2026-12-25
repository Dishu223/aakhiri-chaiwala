# *Ek Cup Aur* — "What's Next" Prototype-to-Production Roadmap

> **Document Role:** Game Director & Systems Design Deep-Dive (93 New Mechanics, Events, Chaos Loops, Progression & Heart)
> **Scope Baseline:** Builds *on top of* what already exists in `ChaiThelaPrototype` (dual-hand grab/throw, `ChaiPatila` + `MortarPestle` + `TimingNeedleUI`, `ServingTray`, `CupStackDispenser`, `CleaningSystem`, `ThelaController`, `AdvancedThela` diorama, `NpcHitReaction`, `SeatSpot` yank comedy, `TimeCycleController`, `DeliveryRider`, `Thela3DPreviewStudio`, and the real-world ₹ economy/5-act story plan).
> **Total Distinct Items:** **93** (`#01`–`#93`) across 7 gameplay categories + **Pre-Production Milestones & Top 10 "Build Next Week" Picks**.
> **Companion Docs:** [FEATURES_AND_REQUIREMENTS.md](file:///C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype/docs/FEATURES_AND_REQUIREMENTS.md) · [PLAYTEST_REPORT_AND_IDEAS.md](file:///C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype/docs/PLAYTEST_REPORT_AND_IDEAS.md)

---

## Legend

| Tag | Meaning |
|---|---|
| **Tiny** | < 0.5 day · single script tweak, trigger, or lightweight VFX/audio hook |
| **Small** | 1–2 days · focused component or small UI/interaction loop |
| **Medium** | 3–5 days · new multi-script system, AI behavior, or cooking station |
| **Big** | 1–2+ weeks · major content vertical, new scene/district, or systemic pillar |
| `🔥` | Nice-to-have polish or subtle texture |
| `🔥🔥` | Strong retention, depth, or cozy-immersion lift |
| `🔥🔥🔥` | Signature hook / viral clip moment / *"can't stop playing"* driver |

---

## 1. Core Cooking, Tea Craft & Tactile Micro-Interactions *(14 Items)*

| # | Feature / Interaction | Effort | Hook | Concrete Gameplay Hook |
|---|---|---|---|---|
| **01** | **The Sacred *Channi* (Wire Strainer) + Rim Shake** | Small | 🔥🔥🔥 | Snap a wire *channi* over any cup mouth before pouring; wet *adrak-patti* sludge visibly piles up and slows the stream until you smack it on the dustbin rim (`*thak-thak*`) to clear it. |
| **02** | ***Chai Uchhalna* (High-Pour Froth Bonus)** | Small | 🔥🔥🔥 | Hold `Shift` while pouring into a `CuttingGlass` to pull the stream higher for silky froth (`FOAMY +₹3`), risking counter splashes if your aim drifts off the glass. |
| **03** | **Floating *Malai* (Milk Skin) Skim & Upsell** | Small | 🔥🔥 | Pure milk resting in a hot patila forms a shimmering *malai* sheet after 15s; spoon it into a jar for **Special *Malai* Chai (+₹8)**—or leave it in and watch a *malai*-hater gag! |
| **04** | **Live *Kadhai* Frying & Oil Temp Physics** | Medium | 🔥🔥🔥 | Wire `AdvancedThela`'s `Kadhai` to real cooking: raw pale samosas/pakodas sink, sizzle, float, and turn golden; pull too early = soggy dough, too late = smoke alarm and wasted oil. |
| **05** | **Dual-Kettle *Dum* Steep Window** | Small | 🔥🔥 | Brew regular cutting on Burner 1 and *Gud-Adrak* on Burner 2; letting a finished patila simmer low gives a 20s *Dum* richness boost (+10% tip) before turning bitter and scorching. |
| **06** | **Pressure Cooker *Seeti* (Whistle) Counter** | Small | 🔥🔥🔥 | Hook up `StoveAndCookware`'s brass whistle for *poha/chana* prep: count 3 crisp *seetis* (which burst steam and scatter nearby pigeons!) and kill the knob before #4 triggers a foamy blowout. |
| **07** | **Freehand Chutney Squeeze-Bottle Swirl** | Tiny | 🔥🔥 | Drag mint (*pudina*) and sweet tamarind (*imli*) bottles over snack plates with real squirt trails; a clean swirl pays `"Chef's Touch +₹4"`, holding too long floods the plate green. |
| **08** | **Clay *Kulhad* Water-Dunk & Shatter Physics** | Small | 🔥🔥 | Dip raw terracotta *kulhads* briefly in clean water for an earthy `"Wet Clay Aroma +₹3"` buff; accidentally tossing or dropping one on asphalt shatters it into sweepable shards (`-₹4`). |
| **09** | **Sizzling *Bun-Maska* Slap** | Small | 🔥🔥🔥 | Toast halved *bun* faces on the flat *tawa*, press `[E]` quickly to slap hot butter inside with steam rising, and snap onto a `ServingTray` slot for a classic Bombay combo payout. |
| **10** | **Low-LPG Sputtering Flame & Cylinder Tilt** | Tiny | 🔥🔥 | Below 15% gas, burners flicker erratic yellow and cough; physically grab and tilt the red LPG cylinder sideways to squeeze out 3 desperate emergency cups before calling a refill. |
| **11** | **Roadside Handpump Prime & Sloshing Bucket** | Medium | 🔥🔥 | Give `WaterJug` finite pours (`8` uses); jog 6m to the squeaky street handpump, pump rhythmically (`4–6` clicks) to fill a bucket, and lose splash drops if you sprint recklessly back. |
| **12** | **Insulated *Ketli* Thermos Pre-Batch** | Small | 🔥🔥 | Unlock a steel thermos flask holding 6 hot pre-brewed cutting cups at stable heat for 4 minutes—instant pit-stop pouring during train-gate surges without lighting a burner. |
| **13** | **Checkered *Gamchha* Counter Wipe & Glint** | Tiny | 🔥 | Keep a folded red *gamchha* clipped to the rail; drag-wipe brown chai smears off the stainless steel top for a brief mirror-glint bonus (`+5% Appeal`) until you rinse it in the bucket. |
| **14** | **Matchbox Wind-Fail vs. Brass Spark Lighter** | Tiny | 🔥 | Start with ₹2 matchboxes that can fizzle out in breezes/rain; upgrade to a crisp stainless piezo spark lighter (`*phut-WHOOSH!*`) for instant one-click ignition and higher safety. |

---

## 2. Living Indian Street — Random Events & Weather *(15 Items)*

| # | Street Event / Weather | Effort | Hook | Concrete Gameplay Hook |
|---|---|---|---|---|
| **15** | **Monsoon Downpour & *Tirpal* Tarp Scramble** | Big | 🔥🔥🔥 | Sudden rain streaks drive soaking crowds under your roof. Physically yank and hook your tarp awning corners in 10s before rainwater dilutes open `ChaiPatila`s and turns cardboard cups soggy! |
| **16** | **Power Cut (*Bijli Chali Gayi*) & Lantern Dash** | Medium | 🔥🔥🔥 | Streetlights and fairy *jhalar* snap dead with a relay *THUNK*. Strike a kerosene lantern or LED emergency bar before customers bail—unlocking a cozy `"Loadshedding Adda"` tip boost! |
| **17** | ***Baraat* Wedding Procession Parade** | Big | 🔥🔥🔥 | Dhol-tasha brass music, fairy-light umbrella, and dancing guests block the *chauraha* for 60s. Traffic halts—instead, sweaty dancing uncles swarm your counter screaming for 8 fast cups! |
| **18** | **Stray Indie Dogs Begging for Parle-G** | Small | 🔥🔥🔥 | A wagging street dog rests its chin beside your biscuit jar; toss a ₹5 Parle-G to recruit a `"Good Boy Guard"` who barks off troublemakers and cheers up sad customers. |
| **19** | **Sacred Cow *Chauraha* Traffic Jam** | Medium | 🔥🔥🔥 | A calm cow parks squarely across the main road, sparking angry scooter horns (*"Pee-pooo!"*) and redirecting pedestrians onto your sidewalk; gently lure her off with a peel—never slap her! |
| **20** | **BMC / Municipal Encroachment Raid (*"Gaadi Aa Gayi!"*)** | Medium | 🔥🔥🔥 | Locals holler as a yellow municipal truck creeps around the bend. You have 18s to yank loose stools behind your permit line or push the entire `Thela` down the alley to dodge a ₹500 fine. |
| **21** | **Gully Cricket Ball Crash** | Small | 🔥🔥🔥 | A taped tennis ball whizzes across the lane and *CLANG*s off your awning or clips a glass cup! Precision-toss it back to cheering kids (`"SIXER! +Appeal"`) or hold it briefly as they plead *"Last over hai uncle!"*. |
| **22** | **Temple *Aarti* Dusk Rush** | Small | 🔥🔥 | At 7:00 PM the corner temple bell & conch (*shankh*) swell; 6–8 relaxed devotees walk down Temple Road right after *prasad*, spiking *Elaichi* & *Kulhad* chai orders for 90 seconds. |
| **23** | **Railway Crossing Gate Surge** | Medium | 🔥🔥🔥 | The striped barrier drops for 45s with warning bells and distant locomotive rumble; trapped scooter commuters hop off for rapid-fire cutting chai, then bolt the second the barrier lifts! |
| **24** | **42°C *Loo* Heatwave & Hose Mist** | Small | 🔥🔥 | Shimmering afternoon heat slashes hot chai demand 40% while *Nimbu Paani / Shikanji* triples. Lightly mist overheated passersby with the water spray nozzle for laughs and a micro-mood buff! |
| **25** | **Peaceful Street *Bandh* / Rally Pause** | Medium | 🔥 | A banner-waving neighborhood march pauses for shade at the corner; massive 15–20 cup burst if your thermos is stocked, followed by a chaotic confetti-and-cup sweep cleanup. |
| **26** | **Local Food Vlogger Drop-In** | Medium | 🔥🔥🔥 | A hyped creator with a selfie-stick demands *"Bhaiya ek viral adrak special!"*. Hit Gold *Kadak* + spotless counter within 30s for `1.5×` footfall tomorrow—flop and get roasted in a cringe reel! |
| **27** | **Amber Dust Storm (*Aandhi*) & Flying Cups** | Small | 🔥🔥 | Sudden gusts blow leaves, flyers, and un-weighted empty paper cups tumbling down the road! Drop a steel paperweight bowl onto stacks before it hits, or scramble with your `jhaadu`. |
| **28** | **Winter Morning *Kohra* (Fog) & *Angeethi* Fire** | Medium | 🔥🔥 | Thick pale dawn fog drops visibility to 20m while *Adrak-Kali Mirch* tips double. Light a tin-bucket wood *angeethi* beside your stools so muffled commuters huddle warm while sipping. |
| **29** | **Calendar Festival Weeks (Holi, Diwali, Rakhi)** | Big | 🔥🔥🔥 | Seasonal street dressing (gulal powder patches during Holi, twinkling *jhalar* + distant crackers + `2×` tips during Diwali week) paired with limited-time *Kesar Chai* / *Thandai* spikes! |

---

## 3. Side Activities & Mini-Games *(13 Items)*

| # | Side Activity / Mini-Game | Effort | Hook | Concrete Gameplay Hook |
|---|---|---|---|---|
| **30** | **Sidewalk Pet-Bowl Routine** | Tiny | 🔥🔥 | Keep a dented steel bowl by the cart leg; pour near-spoiling leftover milk (`milk -1`) or Parle-G crumbs into it to build cute daily visits from a neighborhood Indie dog and calico rooftop cat. |
| **31** | ***Kirana Mandi* Bargaining Slider** | Small | 🔥🔥 | Skip delivery fees by walking to the physical *Kirana* shop; play a snappy 3-round *"Bhaiya itna mehenga?"* counter-offer gauge to shave 10–20% off bulk ginger, *patti*, or milk crates. |
| **32** | **Static Transistor Radio Antenna Tuning** | Tiny | 🔥🔥 | Periodically the vintage counter radio drifts into AM hiss; grab and tilt its telescoping antenna until the wave locks crystal clear onto retro instrumental grooves or live cricket updates! |
| **33** | **Midday Chai-Bet *Carrom* Flick / Dice Cup** | Medium | 🔥🔥🔥 | During slow 2–3 PM lulls, accept a waiting auto-driver's 15s side-table *Carrom* striker flick or 3-dice cup roll: win ₹50 bragging rights, lose and you pour him a free cutting chai! |
| **34** | **Fogged Display-Case Glass Wipe** | Tiny | 🔥 | Monsoon humidity and greasy fingerprints cloud `AdvancedThela`'s samosa cases; circular-drag wipe the glass sparkling clear so passersby actually spot and impulse-buy the jalebis! |
| **35** | **Evening *Agarbatti* (Incense) & *Diya* Ritual** | Tiny | 🔥🔥 | Light 2 incense sticks in a tiny clay holder at dusk alongside a corner *diya*; soft drifting smoke trails repel buzzing flies for 5 minutes and add a serene `+5% Calm Aura` tip boost. |
| **36** | **Catching Runaway Cash / Newspaper** | Small | 🔥🔥 | A gust or passing auto sends a ₹100 note or Sharmaji's morning newspaper tumbling down the gutter; sprint and snatch it mid-bounce before a scooter runs it flat! |
| **37** | **Returning a Dropped Wallet / Cracked Phone** | Small | 🔥🔥🔥 | Hurried commuters occasionally leave a wallet/phone on a stool. Chase them down before they turn the corner (`+₹50 honest tip + big Regular loyalty!`), or pocket it and feel the story karma dim. |
| **38** | **Pigeon-Shooing & Crumb Bait** | Tiny | 🔥🔥 | Plump grey pigeons roost on your awning and peck dropped *poha*; swipe the *jhaadu* to burst them skyward in a comic feather cloud (or toss crumbs away from stools to spare customer heads!). |
| **39** | **Dawn *Adrak* Peel & Prep Burst** | Tiny | 🔥 | During calm early minutes, quickly scrape fresh ginger roots into a steel prep bowl to unlock `2× faster` `MortarPestle` crushing during chaotic morning commuter waves. |
| **40** | **Cash-Change Drawer Quick Math** | Small | 🔥🔥 | Cash customers hand over ₹100/₹200/₹500 notes for ₹20 cups! Tap exact ₹10/₹20/₹50/₹100 note combos rapidly (`Exact Change = +10% Patience Bonus`; shortchange by mistake and get roasted!). |
| **41** | **Terracotta vs. Paper Trash Sorting** | Tiny | 🔥 | Toss crumpled cups into the blue bin and broken *kulhad* shards into the clay basket; tidy separation pays a weekly *"Swachh Gali"* municipal rebate coupon. |
| **42** | **Snapped *Patang* (Kite) Drift Catch** | Small | 🔥🔥 | On breezy Makar Sankranti / winter afternoons, a cut diamond kite drifts across the *chauraha*; snatch the trailing *manjha* string to gift a grinning kid or tie it to your cart as a trophy charm! |

---

## 4. Customers, Regulars & Emergent Comedy/Chaos *(14 Items)*

| # | Customer / Chaos Mechanic | Effort | Hook | Concrete Gameplay Hook |
|---|---|---|---|---|
| **43** | **12+ Named Regulars & 5-Heart Memory Cards** | Medium | 🔥🔥🔥 | Give Sharmaji, Nurse Priya, Auto-Raju, College Kabir & Aunty Sunita distinct outfits, fixed daily slots, and loyalty hearts; Heart 3+ unlocks `"My usual?"` shorthand orders and warm personal chatter. |
| **44** | **Chai-Dunking Biscuit Snap Gags** | Small | 🔥🔥🔥 | Seated customers dip *Parle-G* or *Rusk* into steaming cups; occasionally the soggy half snaps in (`"Oho! Toot gaya!"`), spawning a laugh bubble and an instant impulse order for a second biscuit. |
| **45** | **Slipping on Spilled Chai Puddles** | Small | 🔥🔥🔥 | Uncleaned boil-overs become slapstick traps: hurrying NPCs (or *you*!) windmill arms, hit the deck with a cartoon *WHOOP-THUD!*, lose their cup, and yell indignantly—pure clip gold! |
| **46** | **Rude Haggler vs. Generous *Uncle* Events** | Small | 🔥🔥 | Stingy *"₹10 mein itna chhota cup?"* hagglers argue loudly until you stand firm or top a splash; offset by booming *"Sabki chai meri taraf se!"* uncles who slap down ₹200 for the whole bench! |
| **47** | **Office Group Bulk Order Slip** | Medium | 🔥🔥🔥 | Four tie-wearing coworkers crowd your counter shouting `"6 Cutting, 2 Bina Cheeni, 1 Extra Adrak!"` on a shared 90s timer; load up a multi-slot `ServingTray` and drop it on their table for a massive payout! |
| **48** | **Full Sip-Blow-Ah Lifecycle & Glass Return** | Medium | 🔥🔥🔥 | Customers stop vanishing on serve: they sit, blow steam puffs (`*phoo-phoo*`), sip happily, chat with neighbors, and clink empty *cutting* glasses back onto your table/counter for you to gather! |
| **49** | **Newspaper-Reading Stool Squatters** | Small | 🔥🔥 | A retired uncle buys one ₹10 cutting chai and parks on your prime stool behind a giant broadsheet for 4 minutes! Gently nudge `"Aur ek cup, Uncle?"`—or hilariously yank the stool if you dare. |
| **50** | **Broom-Bonk Escalation & Constable Warning** | Small | 🔥🔥🔥 | Build on `NpcHitReaction`: bonk 1 rude guy = bystanders crack up; bonk 3 innocents = street aunties scold you, a patrolling *constable* wags a baton/finger, and tips freeze for 2 minutes! |
| **51** | **Cheeky Rival Tapri Across the Road** | Big | 🔥🔥 | During peak weekends a flashy rival cart rolls up opposite yours, banging a steel ladle and slashing prices. Beat him by ringing your brass bell, upgrading fairy lights, and nailing faster Gold *Kadak* streaks! |
| **52** | **Shy College Couple Sharing One *Kulhad*** | Tiny | 🔥🔥 | Two students linger quietly over a single clay *kulhad* with slow dreamy sips, zero patience stress, and a sweet tip bonus + little sticky note charm if you slip in a complimentary *elaichi* pinch! |
| **53** | **Curbside Horn-Honking Scooter Pit-Stop** | Medium | 🔥🔥🔥 | Impatient riders pull straight up to the asphalt curb *without getting off*, revving their scooter for a 20s `"Chalte-chalte ek cutting!"` pit-stop handoff at double rush tips. |
| **54** | **Sneaky Free-Chai Freeloader (*Champu*)** | Small | 🔥🔥 | One cheeky local pretends to be part of an office group or creeps away post-sip without paying! Spot his shifty glance, shout/chase, or toss a paper cup at his back so he sheepishly drops ₹10. |
| **55** | **Seated Table Gossip = Live Forecasts** | Small | 🔥🔥 | When 2–3 regulars share a table, Hinglish speech bubbles spill real gameplay tips (*"Gas price up tomorrow!"*, *"Train strike at 5 PM!"*, *"Diwali rush starts Friday!"*). |
| **56** | **Late-Night *Chowkidar* & Auto-Driver Chats** | Small | 🔥🔥 | After 9:30 PM, quiet solitary night-shift workers nurse hot *kali-mirch* chai under your single glowing bulb, offering short grounded wisdom on grief and fatherhood plus quiet extra-respectful tips. |

---

## 5. Progression, Upgrades & Multi-Stall Empire *(13 Items)*

| # | Progression / Upgrade | Effort | Hook | Concrete Gameplay Hook |
|---|---|---|---|---|
| **57** | **5-Tier Physical Stall Evolution** | Big | 🔥🔥🔥 | Visible dream climb: Rented woven ***Chatai*** → Used wooden **Push-*Thela*** → Steel **Multi-Shelf Flagship Cart** (`AdvancedThela`) → Permanent brick-pillar ***Tapri*** → **Station Platform Lease** stall! |
| **58** | **Hire *Chhotu* (Daytime Apprentice Helper)** | Big | 🔥🔥🔥 | Hire a street-smart helper (fair wages + school-shift hours!) and toggle roles on the fly: **Runner** (hauls milk/sweeps), **Pourer** (serves from thermos), or **Fry-Cook** (guards the *kadhai*). |
| **59** | **Night-Shift *Kaka* (Automated Shift Worker)** | Medium | 🔥🔥 | Assign a calm older caretaker to hold the fort past 8:30 PM while you sleep safely—collect morning earnings minus his cut, stock burn, and funny overnight event logs. |
| **60** | **Multi-District Satellite Stalls** | Big | 🔥🔥🔥 | Open 2nd/3rd carts across **Railway Platform #2**, **College Tech Gate**, and **Old River Ghat**; take a quick auto/bus hop to check cleanliness, adjust menus, and haul emergency stock! |
| **61** | **Branded *Kulhad* Clay Stamp & Custom Sign** | Small | 🔥🔥 | Name your stall (Hindi/English), pick a stamp emblem (kettle, marigold, kite, star), and physically stamp wet *kulhads* and paper cups (`+15% Brand Loyalty & referral tips`). |
| **62** | **Recipe Mastery Tree (Bronze → Silver → Gold)** | Medium | 🔥🔥 | Track every brewed *Adrak*, *Gud-Elaichi*, *Irani Dum*, *Kesar Kulhad*, and *Bun-Maska*; leveling up widens the `TimingNeedleUI` **Gold Zone**, cuts brew time, and unlocks secret customer requests. |
| **63** | **Cold-Chain Upgrades (Icebox → Mini-Fridge)** | Small | 🔥🔥 | Graduate from stressful overnight milk spoilage to a Styrofoam **Icebox** (+1 fresh day), then a humming **Mini-Fridge** that locks stock freshness and unlocks *Cold Coffee / Shikanji*. |
| **64** | **Overhead Utensil Rack & Utility Apron** | Small | 🔥 | Bolt magnetic spice strips and *channi* hooks onto your frame plus a chaiwala waist-apron granting a **3rd hidden tool pocket** dedicated to *gamchha*, lighter, or *jhaadu*. |
| **65** | **Permit Zone Patio & Comfort Upgrades** | Medium | 🔥🔥 | Buy the corner municipal license to double footpath seating, hang bamboo *chik* shade blinds, add a spinning pedestal fan (midday comfort boost!), and place long wooden gossip benches. |
| **66** | **Bolt-On Food Wing Modules** | Big | 🔥🔥🔥 | Physically attach expansion side-wings onto your cart: **Samosa/Pakoda *Kadhai* Wing**, **Morning Poha *Tawa* Wing**, ***Nimbu-Shikanji* Barrel**, and **Evening *Maggi* Noodle Corner**! |
| **67** | ***Truck-Art* Liveries & Trophy Corkboard** | Small | 🔥 | Deck the frame with lotus decals, witty rear slogans (*"Udhaar Band Hai"*), framed newspaper clippings from the vlogger, *Chai Sabha* awards, and Meera's pinned artworks. |
| **68** | **Cargo Cycle-*Thela* & Crate Auto-Loader** | Medium | 🔥🔥 | Replace slow foot trips to the *Kirana Mandi* with a bell-ringing front-basket cargo cycle capable of hauling 4 red LPG cylinders and 20L milk crates in a single breezy run! |
| **69** | **Neighborhood Reputation & *Chai Mela* Finals** | Medium | 🔥🔥 | Hit 100 / 500 / 1,500 cups served to unlock town chatter, a permanent corner bench plaque, and a culminating glowing **Diwali Night *Mela*** rush where the entire *chauraha* visits you! |

---

## 6. Phone Apps, Economy & Hustle Loops *(11 Items)*

| # | Phone / Economy Feature | Effort | Hook | Concrete Gameplay Hook |
|---|---|---|---|---|
| **70** | **UPI QR Soundbox Parody Voice** | Tiny | 🔥🔥🔥 | Drop a cute laminated QR standee on the corner; students/office folks scan it and fire a hilarious robotic speaker: *"Chaiwala Thela par... Bees Rupaye Prapt Huye!"*—stacking overlapping chaos during rushes! |
| **71** | ***GupShup* (WhatsApp-Style) Catering Pings** | Medium | 🔥🔥🔥 | Offices, tuition classes & wedding homes ping bulk jobs: *"15 Masala Chai + 10 Samosa in 8 mins — ₹600!"*. Pack *ketli* flasks + brown bags and sprint/dispatch *Chhotu* for huge payouts. |
| **72** | ***Mausam* Live Weather & Crowd Radar App** | Small | 🔥🔥 | Hourly forecast strip (`"Monsoon 78% at 5:30 PM"`, `"Train rush peak"`, `"Baraat detour"`) lets strategic players wheel the `Thela` to the right zone *before* the crowd hits! |
| **73** | **Digital *Udhhaar* (*Khata*) Credit Notebook** | Small | 🔥🔥 | Let regulars run monthly tabs (`"1st ko de dunga"`); track owed balances, celebrate auto-payday bursts on the 1st, or toggle `"Cut Credit"` with real heart/reputation consequences! |
| **74** | **Market Price Swings, Bills & *Sethji* Micro-Loans** | Medium | 🔥🔥 | Live *mandi* inflation spikes (`"Ginger ₹120/250g!"`), monthly stall-lease notices, and an optional quick *sethji* micro-loan (instant upgrade push now vs. daily biting interest reminders). |
| **75** | **Editable Menu Chalkboard & Surge Pricing** | Small | 🔥🔥 | Walk up and dial prices manually (`₹8` crowd-magnet vs. `₹15` bold margin); hiking cutting chai to ₹25 triggers shocked walkouts, while a smart `+₹5` Diwali surge prints cash! |
| **76** | **Thermal *Hisab* End-of-Day Receipt Printer** | Small | 🔥🔥🔥 | Sleeping prints an animated dot-matrix paper receipt (`*zzzt-rrrt*`): sales, tips, spoiled milk, shattered *kulhads*, fines, *udhari*, net profit, and **Meera's ₹1,50,000 surgery ring**! |
| **77** | **Expiry Badges & Morning Flash Deals** | Tiny | 🔥 | Show live freshness states on milk bags (`Fresh → 6h Left → Sour!`) alongside daily *KiranaKart* flash steals (`"Elaichi 30% off until 8 AM!"`), rewarding early planners. |
| **78** | **Physical *Bohani* (First Sale) & Tip Jar** | Tiny | 🔥🔥 | A visible glass/steel tip jar fills physically with crumpled ₹10/₹20 notes on streaks; your **first sale of each morning (*Bohani*)** chimes brass and buffs tip odds `+5%` all day if served *Kadak*! |
| **79** | **3 Economy Modes (*Asli Hustle* / *Cozy* / *Sandbox*)** | Tiny | 🔥🔥 | Choose **Asli Hustle** (`₹200` start, rented *chatai*, real ₹150 rent & spoilage), **Cozy Corner** (forgiving patience, no walkouts), or **Sandbox** (`₹50,000`, free cosmetics) from the start menu. |
| **80** | ***Chai-Cam* Polaroid Snapshots & Personal Bests** | Small | 🔥 | Open the phone camera to snap Polaroids of your glowing night stall (saved locally + pinned to your cart corkboard!) alongside personal records (best rush, longest *KADAK* streak, biggest *Diwali* night). |

---

## 7. Atmosphere, Audio, Visual Polish & Heart *(Story Integration)* *(13 Items)*

| # | Atmosphere / Polish / Heart Detail | Effort | Hook | Concrete Gameplay Hook |
|---|---|---|---|---|
| **81** | **Meera's Evolving Crayon Drawings on the Cart** | Small | 🔥🔥🔥 | Unlock 8–10 innocent lined-paper crayon drawings taped gently to your *thela* frame; early ones show rainbows and steaming kettles, while later ones quietly omit the kitchen door as Act 3 foreshadowing. |
| **82** | **Mid-Afternoon Daughter Calls & Voice Notes** | Small | 🔥🔥🔥 | During calm lulls your phone buzzes with brief grounded notes/voicemails (*"Papa aaj barish hai, tirpal laga lena!"* + doodle attachments)—warm emotional beats with zero intrusive lore walls. |
| **83** | **Subtle Gas-Lighter Hand Hesitation (Act 1–2)** | Tiny | 🔥🔥🔥 | Immediately after a stressful boil-over, clicking `GasKnob` triggers a delicate `0.4s` hand tremor before sparking—unspoken, unforgettable physical storytelling linked to the protagonist's trauma. |
| **84** | **Boil-Over *Fire-Memory* Audio Echo** | Tiny | 🔥🔥🔥 | Letting a `ChaiPatila` boil wildly past 100% briefly ducks street sound under a distant crackle, faint valve hiss, and a warm memory laugh for `1.8s`—haunting without interrupting your hands. |
| **85** | **Sequential Evening *Jhalar* & *Diya* Light-Up** | Tiny | 🔥🔥 | Flipping `ThelaLightSwitch` at twilight pops warm amber bulbs **one-by-one** down the marigold *toran* instead of snapping on instantly—turning dusk into a cozy daily ceremony! |
| **86** | **Layered Authentic Indian *Chauraha* Soundscape** | Medium | 🔥🔥🔥 | Replace looped noise with 3D directional India: *"Pee-pooo!"* pressure horns, cycle bells, *"Aaloo-pyaaz!"* hawkers, temple *ghanti*, dawn crows, distant train bells, and nighttime crickets. |
| **87** | **Tuned Steel-Glass Clink Stack Melody** | Tiny | 🔥🔥 | Stacking or grabbing `CuttingGlass` vessels triggers ascending metallic *tink-tink-tink* pitches scaled to stack count—filling a 4-cup `ServingTray` plays an irresistible tiny wind-chime! |
| **88** | **Steaming Breath Wisps & *Kadhai* Heat Shimmer** | Tiny | 🔥 | Add subtle breath puffs to NPCs (and camera exhales near the hot kettle) during dawn/winter fog, plus gentle vertical heat-shimmer waves off afternoon asphalt and boiling frying oil. |
| **89** | **Brass Bell Call-to-Crowd Pulse** | Tiny | 🔥🔥 | Ringing the hanging brass bell pops a soft concentric ring that turns strolling NPC heads toward your stall; spam it 5× and a grumpy uncle yells *"Bas kar bhai, mandir hai kya!"*. |
| **90** | **Corrugated Tin-Roof Monsoon Audio Filter** | Small | 🔥🔥🔥 | Dynamic audio zone under your tarp/awning shifts rain into warm nostalgic metallic drumming; step out past the canopy edge and it opens instantly into crisp asphalt hiss & thunder! |
| **91** | **Visible Golden *Kadak* Aroma Ribbons** | Small | 🔥🔥 | Brewing a perfect masala batch curls warm cream-gold scent trails 6m down the sidewalk; literally watch passersby tilt their noses, grin, and detour off the road straight into your queue! |
| **92** | **Adaptive *Tabla/Sitar/Bansuri* Day-Night Score** | Medium | 🔥🔥 | Smoothly crossfade dawn flute/tabla pulse, quiet sunlit radio afternoons, golden-hour sitar shimmer, and sparse tearjerking solo *bansuri* flute across quiet Act 4–5 nights. |
| **93** | **Post-Game Empty Stool & Marigold Tribute** | Tiny | 🔥🔥🔥 | Reopening in Act 5 / Endless places one untouched red stool beside your stall holding Meera's last marigold flower and crayon drawing. Regulars quietly bow or leave a petal beside the tip jar. |

---

## 8. Pre-Production Technical Milestones & Top 10 "Build Next Week" Picks

### Top 10 "Build Next Week" Picks *(Highest Joy-per-Hour ROI)*

| Rank | Item # | Feature | Effort | Why Build First | Primary Existing File / Hook |
|---:|---|---|---|---|---|
| **1** | **Gate** | **Fix Top 5 Playtest Bugs First** *(double-consumption, `DeliveryRider` queue, `Patila` midair boil, `Dustbin` trigger, controls/patience sync)* | Small | Eliminates active scams & unlocks real urgency (`45–90s` patience) before layering new juice. | `IngredientDabba.cs`, `ChaiPatila.cs`, `DeliveryRider.cs`, `AmbientNpcSpawner.cs` |
| **2** | **#70** | **UPI QR Soundbox Parody Voice** | Tiny | Instant viral TikTok/Reels hook + hilarious stacked rush-hour audio in under half a day. | `CustomerAgent.cs`, `ProceduralAudioBank.cs` |
| **3** | **#48** | **Full Sip-Blow-Ah Lifecycle & Empty Glass Return** | Medium | Instantly triples coziness *and* organically feeds the `CleaningSystem` loop. | `CustomerAgent.cs`, `SeatSpot.cs`, `CupItem.cs` |
| **4** | **#01** | **The Sacred *Channi* (Strainer) + Bin Smack** | Small | Peak tactile Indian-chai ASMR that makes every single cup pour feel handmade. | `ChaiPatila.cs`, `CupItem.cs`, `PlayerInteractor.cs` |
| **5** | **#04** | **Live *Kadhai* Frying on `AdvancedThela`** | Medium | Turns the flagship "museum diorama" into a thrilling dual-station cooking powerhouse! | `StoveAndCookware.cs`, `FoodDisplayCases.cs` |
| **6** | **#15** | **Monsoon Downpour + *Tirpal* Tarp Scramble** | Big | The single most iconic visual, audio, and gameplay climax unique to an Indian chai sim. | `TimeCycleController.cs`, `ThelaController.cs`, `ProceduralAudioBank.cs` |
| **7** | **#76** | **End-of-Day Thermal *Hisab* Receipt Card** | Small | Ties every play session to **Meera's ₹1,50,000 Surgery** and unlocks *"one more day"* retention. | `TimeCycleController.cs`, `EconomyDomain.cs`, `PrototypeUIController.cs` |
| **8** | **#45** | **Slipping on Spilled Chai Puddles** | Small | Turns failed boil-overs into hilarious slapstick gold alongside existing broom/stool comedy! | `CleaningSystem.cs`, `NpcHitReaction.cs`, `CustomerAgent.cs` |
| **9** | **#18** | **Stray Indie Dog + Parle-G Guard Loop** | Small | Beloved wholesome mascot right beside your cart; synergizes with biscuit jar impulse sales. | `AmbientNpcSpawner.cs`, `GrabbableItem.cs` |
| **10** | **#86** | **Layered Authentic *Chauraha* Soundscape** | Medium | Replaces white noise instantly with horns, bells, crows, and street warmth—10× mood jump. | `ProceduralAudioBank.cs`, `TimeCycleController.cs` |

---

### Pre-Production Technical Milestones *(Prototype → Steam Vertical Slice → Production)*

| Milestone | Target Window | Core Technical Deliverables | Exit Gate ("Ready to Move On") |
|---|---|---|---|
| **M0 — Bug-Zero Playable Core** | Week 1 | Fix double-consume tax, `DeliveryRider` FIFO queue, wall-occluded raycast, `Prop_Dustbin` swish trigger, `BoxCast` thela push collision, 4-source SFX pool, `AudioSource` pitch safety, `SharedMaterial` NPC fix, `CuttingGlass`/zero-sugar rules, and unified `[E]`/`[C]`/`[Q]` control docs. | 15-minute playtest with zero silent cash loss, zero midair boil spills, and `60–90s` exciting rush tension. |
| **M1 — Vertical Slice ("Viral Demo")** | Weeks 2–4 | Live `AdvancedThela` cooking (`#04`), *Channi* (`#01`), Sip-Blow-Ah return loop (`#48`), UPI Soundbox (`#70`), Thermal *Hisab* card (`#76`), Atomic JSON Save/Load (`save_v1.json`), Monsoon + Tin-Roof Audio (`#15`, `#90`), Stray Dog (`#18`), Chai Slip (`#45`), and layered *Chauraha* soundscape (`#86`). | A stranger plays 1 in-game day from dawn to sleep, laughs twice, hits a monsoon rush, sees Meera's receipt bar, and wants to play Day 2 immediately. |
| **M2 — Living World & Hustle Depth** | Weeks 5–8 | 12+ Named Regulars (`#43`), Office bulk orders (`#47`), *Udhhaar* *khata* (`#73`), *GupShup* catering (`#71`), *Mausam* app (`#72`), *Baraat* / Cow / BMC Raid / Train Gate (`#17`, `#19`, `#20`, `#23`), Power Cut (`#16`), 3 economy modes (`#79`), and `Kirana` bargaining (`#31`). | Full 7-day survival run feels rich, unpredictable, tightly balanced around real ₹ prices, and impossible to soft-lock. |
| **M3 — Story, Offline Assets & Production Scale** | Weeks 9–14 | Offline-baked Hinglish customer voice packs, Meera's crayon drawings (`#81`), voicemails (`#82`), gas hesitation & fire-memory echoes (`#83`, `#84`), 5-act ending + empty stool post-game (`#93`), Festival Weeks (`#29`), *Chhotu* helper (`#58`), Multi-stall additive scenes (`#60`), and URP profiling pass locked at **60 FPS**. | Complete emotional run from Day 1 *chatai* to Act 5 dawn, offline build verified with zero missing assets or console errors. |

---

*Total cataloged roadmap items: **93** (`#01`–`#93`) · Ready to cherry-pick sprint-by-sprint without scope bloat.*
