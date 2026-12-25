# *Ek Cup Aur* — Features & Requirements Document

> **Working Title:** *Ek Cup Aur* ("One More Cup") *(alternate option: Aakhiri Chai)*
> **Genre:** Cozy-Emotional First-Person Street Food Simulator
> **Setting:** A lively, sun-baked Indian street corner (*chauraha*)
> **Visual Style:** Warm, colorful, stylized cartoon 3D (smooth shapes, crisp soft outlines, glowing evening fairy lights)
> **Status:** Playable Prototype Ready · Full Game Roadmap Defined

---

## 1. What the Game Is (In 3 Sentences)

You step behind a humble roadside chai stall in a bustling Indian neighborhood, physically brewing *kadak masala chai*, sweeping up litter, placing plastic stools, and eventually pushing your very own decorated *thela* toward the busiest crowds. Every rupee counts because real-world street prices turn every spilled cup, empty gas cylinder, and rainy evening rush into a thrilling hustle. Beneath the warm everyday chaos lies an unforgettable story about a grieving father working day and night to save ₹1,50,000 for his young daughter Meera's surgery—told gently through her crayon drawings, memory flashes, and quiet acts of love.

---

## 2. Prototype vs. Full Game at a Glance

```mermaid
flowchart LR
    P["THIS Playable Prototype\n(Ready to Test Tonight)"] --> A["Phase 1: Tight Economy\n& Real-Time Day/Night"]
    A --> B["Phase 2: GTA-Style Phone\n& Live Delivery Rider"]
    B --> C["Phase 3: More Stalls\n(Samosa, Poha, Pakoda, Nimbu)"]
    C --> D["Phase 4: Story, Voices\n& Crayon Drawings"]
    D --> E["Phase 5: Multi-Thela Empire\n& Future Co-op"]
```

| Area | THIS Playable Prototype (Right Now) | Full Game (Future Roadmap) |
|---|---|---|
| **Core Loop** | Full-step chai brewing, timing needle, serving | Full multi-stall cooking, combos, weather rushes |
| **World** | Focused Indian street-corner test stall | Rich 120m × 120m *chauraha* + future district expansions |
| **Economy** | Basic cash & tips feedback | Full real-world ₹ survival loop, rent, spoilage, *udhari* credit |
| **Phone & Apps** | Coming next (kept out so tonight's test is clutter-free) | Full corner smartphone with 8 apps + live scooter delivery |
| **Cleaning** | Sweep spills/litter with broom + wash/spray + dustbin | Full cleanliness rating, buzzing flies, wet-sheen bonus |
| **Customization** | Live cosmetics switcher right on the stall | Buyable paints, awnings, lights, charms & story drawings |
| **Characters** | Roaming street NPCs with simple chai orders | 12–15 named regulars, custom Hinglish voices, emotional reactions |
| **Story** | Not yet included | Complete 5-act story arc, memory echoes, ending + endless mode |
| **Multiplayer** | Solo test build | Solo-first, built cleanly so online co-op can be added later |

---

## 3. What Is Inside **THIS Playable Prototype** Right Now

This prototype focuses purely on the heart of the game: **does making chai, tidying up, dressing up the cart, and serving a street crowd feel fun and satisfying in your hands?**

### Controls

| Key / Input | Action | Notes |
|---|---|---|
| **W / A / S / D** | Walk around the street corner | Smooth first-person movement |
| **Mouse** | Look around | Comfortable aim speed |
| **C / Ctrl** *(or on-screen prompt)* | Crouch | Great for sweeping low areas or grabbing bottom-shelf items |
| **Left Click (LMB) / E** | Grab, use, pour, light burner, stop timing needle | Works within arm's reach with a clear glowing highlight |
| **Right Click (RMB) / F** | Place item precisely | Shows a helpful ghost outline before dropping |
| **Q / G** | Toss / throw | Toss crumpled paper cups straight into the dustbin |
| **Hold E on Handles** | Push-cart mode *(target core interaction)* | Locks stocked items safely inside so nothing flies around |
| **On-Screen Cosmetics Toggle** | Cycle stall looks instantly | Lets you preview paints, awnings, lights & charms right away |

> [!TIP]
> Exact active key hints appear right on screen whenever you look at a kettle, spice tin, cup, broom, or customer—no need to memorize anything!

### Full-Step Chai Cooking Loop
Every cup follows the same quick, hands-on 4-step flow (no frustrating clumsy physics):

1. **Pour the Base:** Grab the water/milk jug and tilt it over the kettle to fill it.
2. **Add Real Ingredients:** Pick pinches from the stall compartments—*Chai Patti*, Sugar, *Adrak* (ginger), *Elaichi* (cardamom), and *Kali Mirch* (black pepper). Watch for custom requests like *"double adrak"* or *"kam cheeni"* (less sugar)!
3. **Light the Gas & Brew:** Click the stove knob to ignite the flame. Watch the kettle steam and the heat meter climb.
4. **Stop the Timing Needle:** When the brew hits peak heat, a clean brass/chai timing bar pops up—tap at the right moment:
   - **Gold Center Zone — *Kadak / Perfect!*** Sparkling steam, happy chime, bigger tip, happier customer.
   - **Green / Amber Zone — *Good!*** Fair payment and a chance of a tip.
   - **Missed Zone / Wrong Mix — *Bad!*** Weak or burnt taste; customer reacts, little or no tip.
   - **Ignored Past Max Heat — *Boil-Over!*** Spills a messy brown puddle you have to clean up.
5. **Pour & Serve:** Grab a clean paper cup, steel glass, or clay *kulhad*, fill it from the kettle, and hand it straight to the waiting customer.

### Cleaning & Tidiness
- **Litter & Spills:** Cups, wrappers, and chai boil-overs dirty the area around your stall.
- **Hands-On Tools:** Grab the ***jhaadu* (broom)** to sweep mess away, use the **water spray/bucket** to wash down stubborn stains, and toss waste into the dustbin.
- **Visual Feedback:** A cleaner stall looks welcoming and raises curb appeal.

### Cosmetics Switcher
- Preview how your *thela* transforms on the spot—swap between **awning colors, body paints, signboards, glowing Diwali *jhalar* fairy lights, marigold *toran* garlands, and hanging *nimbu-mirchi* charms**.

### Roaming NPCs & Street Feel
- Stylized passersby stroll past your street corner, pause to check out your stall, request specific cups of chai, react warmly (or grumpily!) based on brew quality, pay cash + tips, and occasionally drop trash.

> [!NOTE]
> **Intentionally NOT in tonight's prototype yet:** The full story/cutscenes, smartphone apps & scooter delivery rider, extra snacks (*samosa*, *poha*, *bread pakoda*, *nimbu paani*), full survival money/rent balance, custom recorded voice packs, and save slots. Those unlock step-by-step on the roadmap below!

---

## 4. Full Game Roadmap (Separated by Phase)

### Phase 1 — Tight Real-World ₹ Economy & Living Street
- **Survival Start:** Begin Day 1 on a rented woven mat (*chatai*), borrowed burner, and borrowed kettle (**₹150/day rent**) before saving **₹18,000** for your first wooden *thela*.
- **Authentic Trade-Offs:** Milk spoils overnight if not stored; running out of LPG means a painful **₹900 refill**; dropping glass cups costs real replacement money.
- **Location Strategy (Push Your *Thela* to the Crowd):**
  - *Temple Road* (6:00–8:00 AM) — early morning walkers
  - *Railway Gate* (7:30–10:00 AM & 5:30–8:30 PM) — impatient commuter bursts
  - *Office / College Lane* (12:30–2:30 PM) — lunch crowd
  - *Market Bazaar* (4:30–9:00 PM) — peak evening families & snacks
- **Dynamic Weather:** Blazing sunny afternoons boost *nimbu paani*; sudden **monsoon downpours** send *chai + samosa + bread pakoda* tips soaring (if you bought a tarp awning!).
- **Safety Net (*Udhari*):** If cash hits ₹0 with no milk left, the friendly neighborhood *kirana* shop extends up to **₹300 credit** (repaid automatically from tomorrow's sales) so you never get stuck.
- **Seating & Attractiveness:** Buy plastic stools, folding steel chairs, and small tables. Seated regulars stay longer, order combos, and tip more.
- **Named Regulars:** 12–15 locals with favorite orders (*"Sharmaji always wants extra adrak and zero sugar at 7:15 AM"*).

### Phase 2 — GTA-Style Smartphone & Live Delivery Rider
- **Real-Time Day/Night Clock:** Roughly 24 real minutes per full hustle day (5:30 AM dawn → golden afternoon → glowing indigo evening → late night; speed adjustable in settings).
- **8 Sleek Corner Phone Apps:**
  - **Ghadi:** Clock, day counter, weather forecast, festival countdown (*"Diwali in 3 days"*), and **Sleep Now**.
  - **KiranaKart:** Order milk, tea leaves, spices, oil, cups, samosa packs, and gas cylinders.
  - **Hisab:** Simple daily profit/loss ledger + visual progress bar toward **Meera's Surgery**.
  - **Dukaan:** Buy stools, tables, burners, cleaning gear, *thela* upgrades, lights, and festive decor.
  - **Yaad:** Custom reminders (*"Move to Railway Gate at 5:15 PM"*).
  - **Sandesh:** Heartwarming notes & drawings from Meera, hospital updates, and neighbor favors.
  - **FM Radio:** Relaxing Indian-inspired instrumental grooves, rainy lo-fi vibes, and funny local radio ads.
  - **Fleet *(Late Game)*:** Check stock, profits, and helpers across your other *thelas*.
- **Live Scooter Delivery Guy:** When you order on *KiranaKart*, a real scooter rider drives up with a horn beep, drops sealed crates and milk bags beside your stall, says *"Bhaiya, delivery!"*, and zooms off. *(Or walk to the local kirana shop yourself to skip the delivery fee!)*
- **End-of-Day Card:** Sleeping shows a clean summary of earnings, tips, costs, rent, spoilage, and surgery fund progress.

### Phase 3 — More Food Stalls & Recipes
All future snacks plug smoothly into the exact same simple 4-step cooking rhythm:

| Stall / Menu Item | When It Unlocks | Cooking Style | Best Time / Weather |
|---|---|---|---|
| **Cutting, Masala & *Kulhad* Chai** | Day 1 (Rented) | Kettle + stove + timing needle | All day & rainy evenings |
| **Chutney & Sauce Add-Ons** | Day 1–2 Add-on | Squeeze / ladle (green mint, sweet tamarind, ketchup) | Pairs with snacks |
| **Samosa & Kachori** | Early Upgrade | Frying *kadhai* + slotted spoon + paper plates | Evening rush & monsoon |
| **Bread Pakoda** | Mid-Game | *Kadhai* + *besan* batter + potato filling | Jumps **2.5×** during rain! |
| **Indori / Kanda Poha** | Morning Stall | Flat *tawa* + onions, mustard seeds, *sev*, lemon | Morning rush (6–10 AM) |
| **Nimbu Paani / Shikanji** | Hot-Weather Stall | Cold pitcher + lemon, ice, black salt, mint | Hot sunny afternoons |

### Phase 4 — Story, Memory Echoes & Endings
A heartfelt **5-act story** woven quietly into gameplay—never dumped as long boring walls of text:

| Act | When It Happens | What Unfolds |
|---|---|---|
| **Act 1: Ashes & Chatai** | Days 1–3 | You arrive in a new town with rented gear and a family photo on your phone. Goal: **Save ₹1,50,000 for Meera's surgery.** Notice a tiny hesitation before lighting the gas. |
| **Act 2: Wheels** | First *Thela* Bought | Meera watches from a shaded spot nearby and gives you a crayon drawing of your cart to tape onto the side. Regulars start learning your name. |
| **Act 3: Flickers** | Mid-Game / Boil-Overs | Letting a kettle boil over triggers brief sound echoes (crackling embers, a distant hiss, a laugh). Nighttime sleep unlocks short 10-second memory clues of the fire. |
| **Act 4: The Operation** | Surgery Goal Reached | You pay the hospital deposit and wait beside her. Quiet rain outside. In a brief lucid moment, truth, forgiveness, and love come to the surface. |
| **Act 5: Dawn (Post-Game)** | Morning After | You reopen alone with Meera's last marigold flower and drawing beside your stool. A soft flute plays as the neighborhood quietly honors her—and Endless Sandbox opens up! |

- **Ending Choice to Lock Before Writing Scripts:**
  - **Option A (Pure Tragic Canon):** One unforgettable, bittersweet ending faithful to the original vision.
  - **Option B (Earned Bittersweet Ending):** Saving extra (**₹2,50,000** for a Specialist Hospital) and keeping stress low unlocks a survival ending where Meera heals and greets customers with a brass bell.

### Phase 5 — Custom Voices, Street Art & Drawings (Baked Offline)
All custom visuals and voices are created ahead of time and stored right inside the game (no internet needed to play):
- **Authentic Street Signage:** Hand-painted Hindi/English boards (*"Sharma Chai Stall"*, *"Kirana & General Store"*, *"Caution: Railway Gate"*, menu chalkboards).
- **Meera's Drawings:** 8–10 innocent crayon/chalk drawings on notebook paper (family, *thela*, kite, sun, and a subtle missing-kitchen clue).
- **Storybook Panels:** 12–16 warm illustrated frames for the intro, sleep memories, hospital climax, and post-game dawn.
- **Festive Cart Art:** Striped awnings, colorful *truck-art* floral patterns, Diwali *rangoli* floor stickers, painted *nimbu-mirchi* charms.
- **Lively Voices & Radio:** 100+ snappy Hinglish customer lines (*"Bhaiya ek cutting kadak!"*, *"Jaldi dena train aa rahi hai!"*, *"Arey wah, kya adrak daali hai!"*), delivery rider, nearby hawkers, distant station announcements, witty FM Radio DJ breaks, and heartfelt story narration.

### Phase 6 — Multi-Thela Automation, Bigger World & Future Co-op
- **District Expansions:** Seamless new areas added over time—**Full Railway Platform**, **College & Tech Lane**, and **Old Bazaar / River Ghat**.
- **Multi-Thela Empire:** Own multiple stalls across town, assign NPC helpers to brew while you expand, and track everything from your phone's *Fleet* app.
- **Online Co-op Multiplayer (Future):** Because game logic is cleanly separated from the start, we can later let **2–4 friends** run a chaotic Indian street junction together—one brewing chai, one frying samosas, one sweeping, one hauling supplies!

---

## 5. Simple Table of Real-World ₹ Prices & Ingredients

Prices are based on real everyday Indian street economics so every upgrade feels earned. *(Exact numbers stay easy to tweak without breaking the game.)*

### Menu Selling Prices (Per Cup / Plate)

| Menu Item | Sell Price | Approx. Cost | Gross Profit | Quick Note |
|---|---:|---:|---:|---|
| Cutting Chai | **₹10** | ₹4 | ₹6 (60%) | Fast, high-volume crowd pleaser |
| Masala Chai (*Adrak/Elaichi/Kali Mirch*) | **₹20** | ₹8 | ₹12 (60%) | Great tip chance |
| Special *Kulhad* Chai | **₹25** | ₹12 | ₹13 (52%) | Clay cup costs more, huge appeal |
| Samosa (1 pc) + Chutney | **₹15** | ₹6 | ₹9 (60%) | Easy impulse combo with chai |
| Bread Pakoda | **₹25** | ₹11 | ₹14 (56%) | Sells **2.5× faster** in monsoon rain |
| Poha Plate | **₹30** | ₹13 | ₹17 (57%) | Strong morning seller |
| Nimbu Paani | **₹20** | ₹6 | ₹14 (70%) | Hot afternoon superstar |

### Everyday Supplies, Rentals & Big Milestones

| Category | Item | Cost (₹) | Why It Matters |
|---|---|---:|---|
| **Daily Ingredients** | Full-Cream Milk (1 L) | **₹66** | Core staple; spoils overnight if left out |
| | *Chai Patti* (250 g) | **₹140** | Lasts roughly 50–60 cups |
| | Sugar (1 kg) | **₹45** | Affordable bulk basic |
| | *Adrak* / Ginger (250 g) | **₹60** | Popular flavor boost |
| | *Elaichi* (50 g) | **₹160** | Pricey spice—hurts to waste! |
| | *Kali Mirch* (50 g) | **₹70** | Premium masala kick |
| | Paper Cups (50 pack) | **₹40** | Steady everyday expense |
| | Clay *Kulhads* (25 pack) | **₹100** | Premium eco-friendly presentation |
| | LPG Cylinder Refill (14.2 kg) | **₹900** | Big early-game surprise bill! |
| **Day 1 Rental** | *Chatai* + Burner + Kettle Rent | **₹150 / day** | Creates urgency until you buy your own cart |
| **Seating & Cleaning** | *Jhaadu* (Broom) | **₹80** | First must-have hygiene tool |
| | Plastic Stool | **₹250** | First cozy seating upgrade |
| | Water Pipe + Nozzle | **₹350** | Fast spray-clean & wet-shine bonus |
| | Folding Steel Chair | **₹550** | Extra comfort & better tips |
| | Small Tea Table | **₹1,200** | Unlocks combo orders (*chai + samosa*) |
| **Milestones** | Custom Lights / Diwali Set | **₹450–₹1,800** | Boosts night crowd & stall charm |
| | Used Basic *Thela* (Pushcart) | **₹18,000** | Major early goal (~5–8 tight game days) |
| | **Meera's Surgery Goal** | **₹1,50,000** | *(or **₹2,50,000** for optional Specialist Ending)* |

---

## 6. Simple Non-Functional Requirements (Quality Standards)

| Requirement | Plain-Language Standard |
|---|---|
| **Smooth Speed (FPS)** | Target a smooth **60 FPS** on standard gaming PCs—no stutters during evening crowds or rain. |
| **PC & Controls** | Designed for **mouse + keyboard first** with crisp, responsive first-person movement, optional head-bob toggle, and zero awkward hand gymnastics. |
| **Save Safety** | Auto-saves whenever you sleep, press manual save, or quit. Uses a safe "write copy first, then replace" method so a crash never wipes your progress. |
| **Works Offline** | All custom voices, drawings, posters, and radio music are built directly into the game—zero internet connection, no lag, no extra fees. |
| **Easy Readability** | Clean, high-contrast labels, clear ₹ numbers, warm sunlit/evening palette, and instant glowing highlights on anything you can touch. |
| **Zero Clutter** | Minimal HUD while brewing, no wall-of-text tutorials, no janky flying kettles when pushing your cart, and a calm corner phone you only open when needed. |

---

## 7. Quick After-Dinner Playtest Checklist

Take 10 minutes tonight and tick each box as you try the prototype!

### Look, Feel & Controls
- [ ] The street corner feels warm, colorful, and unmistakably like a stylized Indian chai stall.
- [ ] Walking (`WASD`), looking (`Mouse`), and crouching feel smooth and comfortable.
- [ ] Looking at any interactive item clearly highlights it with a simple prompt.
- [ ] Grabbing, placing, and tossing cups into the dustbin feels snappy (no weird bouncing or clipping).

### Chai Making & Timing Needle
- [ ] Pouring liquid, adding ingredients, and lighting the gas burner make instant sense without reading a manual.
- [ ] The **timing needle** feels exciting—hitting the **Gold *Kadak* Zone** feels rewarding!
- [ ] Serving a custom request (e.g., extra *adrak* or less sugar) works cleanly and feels satisfying.
- [ ] Letting the kettle boil over triggers a clear spill that makes you want to clean it up fast.

### Cleaning, Cosmetics & Crowd
- [ ] Sweeping/washing litter with the cleaning tool feels tactile and visibly cleans the spot.
- [ ] Switching stall cosmetics (awnings, paints, fairy lights, charms) updates the *thela* instantly and looks awesome.
- [ ] Roaming NPCs walk naturally, stop for chai, react to quality, and pay/leave smoothly.
- [ ] Performance feels smooth with zero freezes or ugly flashing glitches.

### 3 Quick Notes to Jot Down After Playing
- [ ] **Best moment:** _________________________________________________
- [ ] **Most annoying/clunky thing:** _________________________________
- [ ] **First thing I want added next:** ______________________________

---

## 8. 4 Quick Decisions Before Full Production

1. **Final Title:** *Ek Cup Aur*, *Aakhiri Chai*, or a brand-new favorite?
2. **Ending Style:** Pure tragic canon (**Option A**) or player-earned dual ending with survival path (**Option B**)?
3. **In-Game Text Language:** Roman Hinglish + English *(e.g. "Ek cutting kadak dena!" — cleanest & easiest to read worldwide)* or bilingual English + Devanagari Hindi?
4. **First Launch Platform:** **PC / Steam** *(recommended first)* or **Mobile**?
