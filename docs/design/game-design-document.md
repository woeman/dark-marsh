# Dark Marsh: Game Design Document

Status: first draft. Anything marked **Proposed** is a starting position to react to, not a settled decision. Open questions are collected in section 10.

**Naming status:** Dark Marsh is set in an original world that echoes the structure and feel of Skyrim's. The project owner knows Skyrim lore well and will dictate each new name as the design develops. Until then, a name in square brackets, such as [TREE-FOLK], is a slot that is **pending the owner's input**. [Appendix A](#appendix-a-rename-register) lists every slot.

## Contents

1. Core concept
2. Setting: [MARSH]
3. The hunt loop
4. Combat and tools
5. Progression: from scrappy to climactic
6. Beast roster
7. Signature beast: the Drowned King
8. Working title treatment
9. Art and audio direction
10. Risks and open questions
11. First playable
- Appendix A: Rename register

## 1. Core concept

**One line:** You are a small hunter in a drowned land, learning to bring down beasts the size of buildings.

**Pitch:** Dark Marsh is an action game about hunting enormous creatures in [MARSH]. Each hunt is a self-contained story: read the swamp, find the beast, turn the ground against it, and finish it before the marsh finishes you. What you take from the kill becomes the gear and the knowledge that make the next, larger hunt possible.

**Central conflict:** [MACHINE-GIANTS] are climbing out of the marsh floor. Their digging wakes the Drowned King, a colossal tree that the [TREE-FOLK] once lived in. The King and the machines go to war, with the player and the locals caught between them. To save the marsh, the player must bring down both.

### Pillars

| Pillar | What it means | What it rules out |
|---|---|---|
| **Scale is the enemy** | Beasts are terrain. You climb them, hide under them and get swept away by them. | Large enemies that fight like small ones with more health |
| **The marsh takes sides** | Water, fog, mud and rain change every fight and can be used by either side. | Arenas with swamp-coloured walls |
| **Knowledge is the real upgrade** | Understanding a beast matters more than raw damage. | Grinding numbers until a fight becomes easy |
| **Every kill costs something** | Hunts change the marsh and the people living in it. | Consequence-free trophy collecting |

### Player fantasy

Early on, you win because you were clever and lucky. By the end, you win because you know this swamp better than the thing that rules it.

### Format (Proposed)

- Third-person action, single-player first
- Hunts that fit in one sitting, linked by a hub settlement
- Co-op considered later, because it affects beast behaviour and level scale from the ground up

## 2. Setting: [MARSH]

[MARSH] is the swampland province in the southeast of [CONTINENT]. [ASH PROVINCE] lies to the north and [HEARTLAND] to the west. [SNOW PROVINCE] is further northwest and does not share a border with it. [MARSH] is home to the [TREE-FOLK] and to the [ELDER TREES], a race of sapient trees.

### Climate as a game system

| Condition | In the world | In play |
|---|---|---|
| Humidity | Constant; hut walls sweat | Fire and explosives are unreliable unless kept dry |
| Fog | Thick and clinging, and can burn off later | Hides beasts and hunters equally; sound becomes the main sense |
| Rain | Frequent bursts of foul yellow-brown rain, often with thunder | Washes away tracks and scent; makes lightning far more dangerous |
| Black fog | Pours from the trees around the Drowned King | Ends sight and movement. It forms the boundary of the first arena and never burns off |
| Flooding | Rivers seasonally rise by several feet | Reshapes hunting grounds: new routes open and dry ground vanishes |

### Hunting grounds (Proposed)

| Region | Character | Role |
|---|---|---|
| **The Hollow** (placeholder) | Flooded clearing in [BORDER SWAMP], ringed by black fog | First explorable arena |
| **[BORDER SWAMP]** | Swamp on the [HEARTLAND] side, with some firm ground | Opens once the black fog pulls back |
| **[FOG FEN]** | Fog, green pools, old ruins | Tracking and ambush |
| **[SOUTH COAST]** | Southern wetland and mangrove coast | Deep water and boat hunts |
| **The deep interior** | Few outsiders, no reliable maps | Late game |

### People

- The **hub** is a stilt settlement run by a [TREE-FOLK] tribe. The tribe's name and customs are to be written.
- **[TREE-FOLK]** are the marsh's own people and its experts, not scenery. Their ancestors lived in the Drowned King, and their knowledge is what lets the player survive. They own the deep water (endurance, pressure, toxicity tolerance, slow deliberate movement; scales and amber eyes); their soul-link with the [ELDER TREES] is the setting's sacred spine.
- **[CANOPY-FOLK]** are the second playable race: lean, quick, furred fox-folk with bright eyes, coiled feral body language, and a build for leaping between trunks across the canopy and lower branches (speed and grip). They are not aquatic and do not dive. Originated on the coasts and pushed inland into the canopy as the historical plague burned out other non-native peoples. See [design decisions](design-decisions.md).
- **Playable races (design note):** Two playable races for now — [TREE-FOLK] (deep) and [CANOPY-FOLK] (canopy); other lore races are NPC-only. Open question in [design decisions](design-decisions.md): whether the former mirror-folk concept (Kothringi) remains as an NPC-only faction or is dropped entirely.
- **[FOREST ELVES]** come from [FOREST PROVINCE], far to the west. They are woodland archers and trackers. **Proposed role:** rival hunters and trading partners who read trees well but not water.
- **[DEEP SMITHS]** were underground engineers who vanished long ago. Only their machines remain.
- **Fire sprites** are living flames that the [DEEP SMITHS] caught and locked inside their machines. Every machine runs on one. It never stops trying to get out, and never manages it unless the machine is broken open.
- **Protagonist:** one of the [FOREST ELVES], an archer who arrives as an outsider in debt to the settlement. He wears leaf-cut leather and green face paint, and carries an antler-tipped bow.

### Faith and unseen powers

- **The [PANTHEON]** is the accepted set of gods. Its shrines mark safe ground and the reach of [HEARTLAND].
- **The [DARK POWERS]** are older beings who bargain with mortals and are not simply evil. Each rules one obsession.
- **[LORD OF THE HUNT]** matters most here. **Proposed role:** it watches the player's hunts, and its favour always has a price.
- **The [ELDER TREES]** are revered by the [TREE-FOLK]. Whether the Drowned King was ever one of them is disputed.

## 3. The hunt loop

1. **Hear of it.** A wrecked boat, a missing herd or a frightened witness gives a partial and sometimes wrong account.
2. **Prepare.** Choose limited gear based on what you think you are facing.
3. **Track.** Follow prints, broken trees, drag marks, silence where there should be birdsong.
4. **Set the ground.** Lay traps, pick a route, wait for fog or rain.
5. **Fight.** Several phases across changing terrain. Beasts retreat, feed and adapt.
6. **Harvest.** Limited time before scavengers and water claim the carcass, so you cannot take everything.
7. **Return.** Craft, record what you learned, and see what the kill changed.

Failing a hunt keeps the knowledge you gained. The beast remembers too, and keeps its wounds and habits for the next attempt.

## 4. Combat and tools

- **Climbing and clinging:** large beasts have routes across their bodies. Holding on costs stamina, and the beast tries to shake you off or dive.
- **Breaking parts:** damage is local. Break a tusk, tear a fin or ground a wing, and that attack is gone.
- **Terrain as a weapon:** drop trees, lure a beast into sucking mud, break a dam, lead lightning into water.
- **Water depth matters:** ankle, waist and swimming depth each change movement, noise and available weapons. Deep water is a choice between speed and stealth: a loud sprint stroke or an unseen dive, on one shared breath.
- **Gaze and sneaking:** a creature's light shows exactly where it is looking. Outside the light it cannot see you. Inside it you have a few seconds to step out, longer if you are crouched. Trees block it, reeds hide anyone crouching in them, and a stray arrow makes it look the wrong way. The weeping statue turns the rule round: it moves only while the player is not looking at it. Fear is the third layer: the nearer and less visible a hunter is, the louder the heartbeat and the dimmer the lantern.
- **The field journal:** observations fill in sketches of each beast. Confirmed weaknesses are recorded; guesses are marked as guesses.

| Weapon family (Proposed) | Strength | Weakness |
|---|---|---|
| Spear and harpoon | Reach, lines and anchoring | Slow to recover |
| Axe and cleaver | Breaking parts | Needs dangerous closeness |
| Bow and blowdart | Poisons and lures | Poor against thick hide |
| Traps and rigs | Huge payoff | Useless if you misread the beast |

## 5. Progression: from scrappy to climactic

The player's growth changes **how** they fight, not only how hard they hit.

| Act | The hunter | What a fight feels like | New idea introduced |
|---|---|---|---|
| **1. Scrapper** | Borrowed spear, no armour, bad information | Messy, close, half in the mud. Survival counts as victory. The Drowned King wakes. | Reading tells, using terrain, black fog |
| **2. Trapper** | First crafted gear, basic journal | Planned ambushes that go wrong halfway | Tracking, traps, part breaks |
| **3. Hunter** | Specialised kit, trusted by the settlement | Long duels across several areas | Climbing, weather, beasts that adapt |
| **4. Beast-breaker** | Known by name; gear made from legends | Whole regions become the battlefield | Multi-stage hunts with allies and boats |
| **5. The last hunt** | Everything learned, nothing left to borrow | The Drowned King and the [DEEP SMITHS] foundry, brought down in one campaign | Combines every system |

### Difficulty curve rules

- Each act opens with a beast that breaks the habit the previous act taught.
- Early beasts return later as prey, bait or hazards, so growth is visible.
- Late beasts ask for more understanding, not just longer health bars.
- Each act needs one quiet hunt with little or no combat, to protect the pacing.

### Sample arc

- **First fight:** a crocodile in waist-deep water, before sunrise. You have a broken spear and a rope. The way to win is to get out of the water.
- **First sight of the King:** it wakes at sunrise and tears into the [MACHINE-GIANTS]. You can only survive it.
- **Midpoint:** a [STORM REPTILE] in a thunderstorm. The rain that hides you also carries its lightning.
- **Climax:** the Drowned King returns with the seasonal flood. The hunting grounds you know are underwater, and this time you are there to finish it.

## 6. Beast roster

Creatures marked **Analogue** fill a role inspired by Elder Scrolls wildlife and need a new name and look. **Real animal** and **Original** entries need no rename.

| Act | Beast | Source | Hunt hook |
|---|---|---|---|
| 1 | **Giant crocodile** | Real animal | The quarry of the opening hunt. Owns the water; must be drawn onto land |
| 1 onwards | **[MACHINE-GIANTS]** | Analogue | Giants rising from the marsh floor, each driven by a trapped fire sprite; mud and water choke their vents |
| 1 onwards | **Smaller machines** | Original | Chest-high crawlers and three-metre wardens on patrol, each with a smaller sprite; avoid their light or shoot the cage. Some sleep folded in the reeds until a warden tolls |
| 1 onwards | **The weeping statue** | Original | A robed stone figure that covers its face. It has no light. Once passed, it follows whenever it is out of the picture and breathes behind the hunter; turning round is the defence |
| 1 | **Giant snake** of [FOG FEN] | Real animal | Constricts, so struggling at the wrong time is fatal |
| 2 | **[ARMOURED BRUTE]** | Analogue | Heavily built and hard to hurt head-on; needs traps |
| 2 | **[SAW-BEAK]** | Analogue | Giant bird that goes for easy prey; you are the bait |
| 3 | **[STORM REPTILE]** | Analogue | Lightning-spitting reptile; standing in water is deadly |
| 3 | **[ROOT BEHEMOTH]** | Analogue | Walking mass of woven roots; looks like part of the forest until it moves |
| 4 | **[TUSKED GIANT]** | Analogue | Massive tusked reptile; hunted by boat across a flooded region |
| 4 | **[LEGEND EEL]** | Analogue | Said to swallow an [ARMOURED BRUTE] whole; nobody agrees that it exists |
| 4 | **[MARSH WARDEN]** | Analogue | Vital to the ecosystem; the best outcome may be not killing it |
| 1 and 5 | **The Drowned King** | Original | Awoken tree-beast; survived in Act 1, brought down in Act 5 (see section 7) |

[ROOT BEHEMOTH] must look clearly different from the Drowned King, since both are living wood.

Use [the beast template](beasts/_template.md) for each full design.

## 7. Signature beast: the Drowned King

The Drowned King is the face of the game. The player meets it in the first arena and ends the story by bringing it down.

![The Drowned King, a colossal tree-beast with abandoned homes in its branches and brass machines at its roots](../../assets/art/drowned-king.jpg)

### What it is

It was a tree so large that the [TREE-FOLK] lived in it for generations, with homes in its branches and shrines among its roots. It slept, the marsh rose around it, and its people eventually left. Outsiders took it for a wooded hill.

Now it is awake: a walking mass of trunk and root with a forest on its back. Rope bridges, broken huts and bone charms still hang from it. These remains are climbing routes in a fight, and they tell the story of who lived there.

### Why it wakes

A sealed [DEEP SMITHS] foundry lies beneath the marsh. Its [MACHINE-GIANTS] have started climbing out through the marsh floor, wrecking boats and stilt homes and terrorizing the locals. Their digging cuts into the King's roots until it wakes.

The King attacks the [MACHINE-GIANTS] first. It is defending itself, not the people, and it crushes whatever is in the way.

### The black fog

Black fog pours from the trees connected to the King's roots. It works differently from ordinary marsh fog.

| Rule | Ordinary fog | Black fog |
|---|---|---|
| Visibility | Reduced | None beyond its edge |
| Movement | Free | Hard limit: the hunter is slowed, disoriented and turned back |
| Sunrise | Burns off | Stays, which is the first sign that something is wrong |
| Source | Weather | The King and its connected trees |

The fog edge must read clearly even in the dark: dead reeds, no insects, and sound cutting out. When the King moves, its fog moves too, so the boundary of a fight can shift.

### The opening: before sunrise

| Beat | Light | What happens | What the player learns |
|---|---|---|---|
| 1. Setting out | Pale darkness; shapes only | A hunting expedition enters the Hollow after a giant crocodile | Moving, listening, water depth |
| 2. The edge | Pale darkness | Tracks lead into a wall of black fog, and the hunter is turned back | The fog is a hard limit |
| 3. The first kill | First grey light | The crocodile fight, with a broken spear and a rope | Change the ground to win |
| 4. The marsh floor moves | Grey, colours returning | [MACHINE-GIANTS] rise from the mud and attack a nearby stilt camp | Hide, lure, use mud against steam |
| 5. The hill opens its eye | Sunrise | The digging wakes the King, and the far side of the Hollow stands up | Scale |
| 6. Two giants | Full light inside a black ring | King and [MACHINE-GIANTS] fight while the player escapes between them | Survival counts as victory |
| 7. The way out | Morning | The King moves on, the fog pulls back and the marsh opens up | The wider game begins |

The light follows the player's progress, not a clock, so slow players do not miss the sunrise.

### The three-way fight

- King and [MACHINE-GIANTS] target each other first, and the player when provoked or too close.
- The player can steer the fight: lure [MACHINE-GIANTS] into the roots, or draw the King's blows onto the machines.
- [MACHINE-GIANTS] break the King's bark and expose weak points. The King tears open the machines' armour.
- The player can also slip away unseen. Fighting the machines is always a choice.
- Helping one side too much makes the survivor harder to face.

### Bringing down both

The player's goal is to survive first, then end both threats.

1. **Weaken the machines.** Across Acts 2 to 4, find foundry entrances and shut down parts of it. Each shutdown means fewer [MACHINE-GIANTS] in the final hunt.
2. **Learn the King.** [TREE-FOLK] accounts and the ruins on its back reveal its routes, weak points and habits.
3. **The last hunt.** Climb through the old settlement during the flood, while [MACHINE-GIANTS] attack from below. Break the root limbs, clear the fog vents, then reach the heartwood.
4. **End the foundry.** Use the King's fall to break open the foundry and stop the machines for good.

**Cost:** the King was a home. [TREE-FOLK] characters should disagree about whether it should die, and its death should visibly change the marsh.

### World position

- **The King is original** and keeps its name. It is not described as one of the [ELDER TREES], because killing one would mean something very different to the [TREE-FOLK]. See section 10.
- **The living [DEEP SMITHS] are gone.** Only their machines remain, still running on the sprites inside them.
- **Open:** what the freed sprites do next, and whether they remember who let them out.
- **Nobody knew they had built here.** The foundry is a discovery that rewrites the marsh's history.

## 8. Working title treatment

**Working title:** DARK MARSH

![Dark Marsh working title treatment](../../assets/branding/title-treatment.svg)

- **Idea:** the title stands in still water. What looks like a jagged, wooded ridge breaks the surface beneath it, and a single amber eye is open. This is the Drowned King before it stands up; you notice it second.
- **Lettering:** heavy, high-contrast serif capitals, with a dim reflection
- **Colour:** bone `#D9D2B8`, amber `#E8A33D`, deep marsh `#0B1210`, moss `#3F5140`
- **Motion (Proposed):** the reflection ripples, the eye closes, and the ridge slides out of frame
- **Tagline candidates:**
  - *Something in the water knows your name.*
  - *Hunt what the marsh keeps.*
  - *Nothing here is small.*

"Dark Marsh" is the title of the game. The province gets its own name, [MARSH]. The title has not been checked for trademark or store-name conflicts.

## 9. Art and audio direction

**Look:** dense silhouettes, hanging moss and wide-rooted trees, with one strong light source per scene. Three palettes come from the reference images shared so far:

- **Amber dusk** for settlements, [ELDER TREES] groves and safety
- **Pale green fog** for tracking and uncertainty
- **Violet bioluminescence** for the deep interior and late game

The opening adds a fourth: **pre-sunrise blue-grey**, warming slowly to dawn while the black fog stays black. Brass and white steam belong only to the [MACHINE-GIANTS], so they always look foreign to the marsh.

### Concept art

**Establishing shot:** the marsh at dusk, with a stilt village dwarfed by the trees.

![Flooded marsh at dusk with giant moss-hung trees and a small lantern-lit stilt village](../../assets/art/establishing-shot.jpg)

**Hunter and [STORM REPTILE]:** the midpoint fight, where standing in the water is the danger.

![Lone hunter with a harpoon facing a huge spined reptile crackling with lightning](../../assets/art/hunter-vs-storm-reptile.jpg)

**The hunter:** a [FOREST ELVES] archer in leaf-cut leather, front and back.

![Wood elf hunter with red braids, green face paint, a leaf cloak, a quiver and an antler-tipped bow](../../assets/art/hunter.jpg)

**[MACHINE-GIANTS]:** walking gothic cathedrals with something alive and wrong growing inside the masonry. Dark carved stone buttresses, tarnished bronze bands, gilt filigree, glowing leaded stained-glass lancets and melted church candles sit over a hunched, heavy body. Under a pointed cathedral cowl sits a pale, calm weeping saint's mask; while hunting or screaming, the mask splits vertically like reliquary doors to reveal wet veined flesh, five staring slit-pupil eyes, curved ivory fangs and a burning furnace throat. One arm wields a cracked, toothed cathedral siege bell; the other ends in an ossuary scythe-claw with a chained censer. Twin stone belfry towers and a rank of bronze steam organ pipes rise from its back, and coiled suckered tentacles emerge beneath its parted liturgical robes. In the chest sits a deep pointed gothic archway holding a trapped fire sprite fighting behind widely spaced iron spear-bars and a low chained lock.

**Up close:** there are people in the masonry. Limbs are clustered columns with tracery, bone set into the joints and faces behind the arches; hands reach out beside the cage but never across it. Faces are almost human and slightly wrong: cracked china wired over a real jaw on the warden, a sewn wax face hung upside down on the crawler, and a calm veiled face on the statue that opens on something worse. Keep quiet stone between the dense places, so the detail reads.

**Sizes:** the same gothic-eldritch language at every scale. A crawler is a domed stone-and-bronze reliquary apse on six bone-shod legs (about 1.4 m) with a single glaring eye behind a split cowl. A warden is a hooded cathedral executioner (about 3 m, or 3.4 m to its cowl and twin back organ pipes) with a greatshear cleaver and tentacles under its vestments. The giant is about 9 m to its shoulders and cowl, or 10.6 m to its dorsal organ pipes and spires. The weeping statue stands 3.5 m tall: pale carved robes around too many bone arms, with two hands over its face until it follows.

![The hunter, a crawler, a warden, the weeping statue and the gothic cathedral giant side by side, each machine with a glowing fire sprite trapped in its pointed chest arch](../../assets/art/machines-by-size.jpg)

This picture and the two below show the prototype's own procedural models, rendered outside Unity.

![The cathedral giant from the front, and from the side with its siege bell raised](../../assets/art/machine-giant.jpg)

**First encounter:** the giant rises in front of the hunter before sunrise.

![Small hunter facing the towering giant in fog, its bell raised and the sprite burning in its chest, with a lit lantern pole beside them](../../assets/art/first-encounter.jpg)

These are collected in an [art direction board](../../assets/art/art-direction.pdf).

**The Drowned King:** the current design is in section 7. An [early reptilian version](../../assets/art/drowned-king-early.jpg) is kept for reference only.

### Scale and sound

**Scale cues:** birds lifting off a beast's back, trees moving before the beast appears, water levels changing as it enters.

**Audio:** the swamp is loud by default. Silence is the warning. [MACHINE-GIANTS] break it with grinding metal and steam; the King's sound is slow, deep creaking wood. Every beast has a sound you learn before you see it.

The reference images are not stored in this project, because their artists and usage rights have not been confirmed.

## 10. Risks and open questions

### Risks

- **Too close to the source:** new names are necessary but may not be enough. Matching the same peoples, gods and creatures one for one can still look derivative. Each slot also needs its own look, history and twist. Get legal advice before a commercial release.
- **Machine design:** the giants now have their own gothic-eldritch look: walking cathedral reliquaries occupied by wet flesh and eyes beneath a split weeping saint's mask, with a fire sprite caged in the chest arch (see section 9). They still need a new name.
- **Cost of giant beasts:** climbing, part breaks and terrain damage are expensive for each creature. A smaller roster with deeper fights is the safer choice.
- **Camera:** huge enemies at close range, in fog and under trees, are a known hard problem. Test this first.

### Questions to settle

1. **Settled:** this is an original world inspired by Skyrim's, not a fan project. Names are pending in Appendix A.
2. **Settled:** Unity 6.7 with HDRP, for its water and volumetric fog. It [cannot run in a browser](../known-limitations.md).
3. **Settled:** the protagonist is an outsider, one of the [FOREST ELVES], with a bow.
4. Single-player only, or co-op?
5. How far should the cost of hunting go: atmosphere, or branching consequences?
6. Does the King fall only in Act 5? **Proposed:** yes. It wakes and is survived in the opening, which keeps the climb from scrappy to climactic.
7. Is the King one of the [ELDER TREES], a corrupted one or something else? **Proposed:** something else, with characters unsure.

## 11. First playable

One sequence that proves the idea: **the opening of the Hollow, up to the first of the [MACHINE-GIANTS]** (beats 1 to 4 in section 7).

- One small flooded arena with ankle, waist and swimming depths
- A black fog boundary that players understand without being told
- Light that moves from pale darkness to grey as the player progresses
- The crocodile fight, with one weapon, one rope trap and one breakable body part
- One of the [MACHINE-GIANTS], which can be lured into mud and brought down with the bow by breaking its throat, cage and pipes, or avoided altogether

**It succeeds if** new players lose in the water, work out why, and win by changing the ground they fight on. They should also turn back at the fog without calling it an invisible wall.

**Next test:** a grey-box Drowned King fighting two [MACHINE-GIANTS], to prove scale, camera and the three-way fight.

## Appendix A: Rename register

The original Elder Scrolls names for places, peoples, gods, factions and creatures appear only in this appendix. **PENDING** means the slot is waiting for the project owner to supply the name.

There are 70 slots: 24 are already used in the design, and 46 are held in reserve for the wider world.

**How to fill a slot:**

1. The owner supplies a name.
2. Replace **PENDING** with that name here.
3. Replace the bracketed slot everywhere it appears in this document.
4. Add one line on what makes the new version different from its inspiration.

"Dark Marsh", "the Drowned King" and "the Hollow" are the project's own names and do not need slots. Slot labels are descriptions, not suggested names.

### Places

| Slot | Stands in for | Role to keep | Sits in | New name |
|---|---|---|---|---|
| [MARSH] | Black Marsh (Argonia) | Southeastern swamp province where the game is set | Sections 1, 2, 8 | **PENDING** |
| [CONTINENT] | Tamriel | The whole known land | Section 2 | **PENDING** |
| [SNOW PROVINCE] | Skyrim | Cold northern mountains | Section 2 | **PENDING** |
| [ASH PROVINCE] | Morrowind | Volcanic land north of the marsh | Section 2 | **PENDING** |
| [HEARTLAND] | Cyrodiil | Imperial centre, west of the marsh | Section 2 | **PENDING** |
| [FOREST PROVINCE] | Valenwood | Great forest in the southwest | Section 2 | **PENDING** |
| [HIGHLAND PROVINCE] | High Rock | Northwestern kingdoms | Reserve | **PENDING** |
| [DESERT PROVINCE] | Hammerfell | Western deserts | Reserve | **PENDING** |
| [CAT PROVINCE] | Elsweyr | Southern dry plains and jungle | Reserve | **PENDING** |
| [ISLE PROVINCE] | Summerset Isles | Southwestern island realm | Reserve | **PENDING** |
| [BORDER SWAMP] | Blackwood | Swamp on the western border | Section 2 | **PENDING** |
| [FOG FEN] | Shadowfen | Northern fog and ruins | Sections 2, 6 | **PENDING** |
| [SOUTH COAST] | Murkmire | Southern wetland coast | Section 2 | **PENDING** |

### Peoples

| Slot | Stands in for | Role to keep | Sits in | New name |
|---|---|---|---|---|
| [TREE-FOLK] | Argonians | The marsh's people, who once lived in the Drowned King | Sections 1, 2, 7, 10 | **PENDING** |
| [CANOPY-FOLK] | Lilmothiit (fox-folk) | Second playable race; lean, quick, furred canopy climbers built for speed and grip across the trees (see design-decisions.md) | Section 2 | **PENDING** |
| [FOREST ELVES] | Bosmer (wood elves) | Forest-dwelling archers and trackers | Section 2 | **PENDING** |
| [DEEP SMITHS] | Dwemer | Vanished underground engineers | Sections 2, 5, 7 | **PENDING** |
| [NORTH-FOLK] | Nords | Hardy people of the snow | Reserve | **PENDING** |
| [EMPIRE-FOLK] | Imperials | Diplomats, soldiers and traders | Reserve | **PENDING** |
| [ASH ELVES] | Dunmer | Elves of the volcanic land | Reserve | **PENDING** |
| [HIGH ELVES] | Altmer | Proud island elves and mages | Reserve | **PENDING** |
| [HIGHLAND-FOLK] | Bretons | People of mixed descent, gifted in magic | Reserve | **PENDING** |
| [DESERT-FOLK] | Redguards | Sailors and sword masters | Reserve | **PENDING** |
| [CAT-FOLK] | Khajiit | Feline travellers and traders | Reserve | **PENDING** |
| [STRONGHOLD-FOLK] | Orsimer (Orcs) | Outcast smiths and warriors | Reserve | **PENDING** |

### Faiths and powers

| Slot | Stands in for | Role to keep | Sits in | New name |
|---|---|---|---|---|
| [ELDER TREES] | The Hist | Sapient trees revered in the marsh | Sections 2, 7, 9, 10 | **PENDING** |
| [PANTHEON] | The Divines | Accepted gods, as a group | Section 2 | **PENDING** |
| [DARK POWERS] | Daedra and the Daedric Princes | Otherworldly beings, as a group | Section 2 | **PENDING** |

### Gods of the [PANTHEON]

| Slot | Stands in for | Role to keep | Sits in | New name |
|---|---|---|---|---|
| [GOD OF TIME] | Akatosh | Time and endurance; chief god | Reserve | **PENDING** |
| [GOD OF LIFE AND DEATH] | Arkay | Birth, burial and the cycle of life | Reserve | **PENDING** |
| [GOD OF BEAUTY] | Dibella | Beauty and art | Reserve | **PENDING** |
| [GOD OF WISDOM] | Julianos | Learning and logic | Reserve | **PENDING** |
| [GOD OF SKY] | Kynareth | Air, weather and nature | Reserve | **PENDING** |
| [GOD OF LOVE] | Mara | Love and compassion | Reserve | **PENDING** |
| [GOD OF MERCY] | Stendarr | Mercy and justice | Reserve | **PENDING** |
| [GOD OF WORK] | Zenithar | Work and trade | Reserve | **PENDING** |
| [RISEN GOD] | Talos | A mortal ruler who became a god | Reserve | **PENDING** |

### Rulers among the [DARK POWERS]

| Slot | Stands in for | Role to keep | Sits in | New name |
|---|---|---|---|---|
| [LORD OF THE HUNT] | Hircine | The hunt and the hunted | Section 2 | **PENDING** |
| [DAWN AND DUSK] | Azura | Twilight and prophecy | Reserve | **PENDING** |
| [LORD OF PLOTS] | Boethiah | Betrayal and overthrow | Reserve | **PENDING** |
| [BARGAINER] | Clavicus Vile | Wishes and deals | Reserve | **PENDING** |
| [KEEPER OF SECRETS] | Hermaeus Mora | Forbidden knowledge and fate | Reserve | **PENDING** |
| [LORD OF ORDER] | Jyggalag | Perfect order | Reserve | **PENDING** |
| [LORD OF OUTCASTS] | Malacath | The rejected and sworn oaths | Reserve | **PENDING** |
| [DESTROYER] | Mehrunes Dagon | Destruction and upheaval | Reserve | **PENDING** |
| [WEB-WEAVER] | Mephala | Lies, secrets and murder | Reserve | **PENDING** |
| [LADY OF LIGHT] | Meridia | Light and living energy | Reserve | **PENDING** |
| [DOMINATOR] | Molag Bal | Enslavement and domination | Reserve | **PENDING** |
| [LADY OF DECAY] | Namira | Decay and ancient darkness | Reserve | **PENDING** |
| [LADY OF NIGHT] | Nocturnal | Night, shadow and luck | Reserve | **PENDING** |
| [LORD OF PLAGUE] | Peryite | Disease and duty | Reserve | **PENDING** |
| [LORD OF REVELS] | Sanguine | Indulgence | Reserve | **PENDING** |
| [LORD OF MADNESS] | Sheogorath | Madness and creativity | Reserve | **PENDING** |
| [LADY OF NIGHTMARES] | Vaermina | Dreams and nightmares | Reserve | **PENDING** |

### Factions

| Slot | Stands in for | Role to keep | Sits in | New name |
|---|---|---|---|---|
| [WARRIOR HALL] | The Companions | Honourable fighters for hire | Reserve | **PENDING** |
| [MAGE COLLEGE] | College of Winterhold | Scholars of magic | Reserve | **PENDING** |
| [THIEVES' RING] | Thieves Guild | Organised theft | Reserve | **PENDING** |
| [ASSASSIN CULT] | Dark Brotherhood | Contract killers with a dark faith | Reserve | **PENDING** |
| [EMPIRE'S ARMY] | Imperial Legion | Soldiers of the heartland | Reserve | **PENDING** |
| [NORTHERN REBELS] | Stormcloaks | Independence movement | Reserve | **PENDING** |
| [ELF SUPREMACISTS] | The Thalmor | Authoritarian elven rulers | Reserve | **PENDING** |
| [ROYAL AGENTS] | The Blades | Secret protectors of rulers | Reserve | **PENDING** |
| [MARSH NATIONALISTS] | An-Xileel | Marsh independence movement | Reserve | **PENDING** |

### Creatures and machines

| Slot | Stands in for | Role to keep | Sits in | New name |
|---|---|---|---|---|
| [MACHINE-GIANTS] | Dwemer Centurions | Sprite-driven giants under the marsh | Sections 1, 5, 6, 7, 9, 11 | **PENDING** |
| [STORM REPTILE] | Wamasu | Lightning-spitting reptile | Sections 5, 6 | **PENDING** |
| [ARMOURED BRUTE] | Haj mota | Heavy armoured beast | Section 6 | **PENDING** |
| [SAW-BEAK] | Hackwing | Giant predatory bird | Section 6 | **PENDING** |
| [ROOT BEHEMOTH] | Miregaunt | Walking mass of roots | Section 6 | **PENDING** |
| [TUSKED GIANT] | Swamp leviathan | Huge tusked reptile | Section 6 | **PENDING** |
| [LEGEND EEL] | Geels-ha butcher eel | River monster of folklore | Section 6 | **PENDING** |
| [MARSH WARDEN] | Marsh Giant | Guardian of the marsh ecosystem | Section 6 | **PENDING** |

### Reference only

These pages describe the source material. Remove this list and the "Stands in for" column before any public release.

- [UESP: Black Marsh](https://en.uesp.net/wiki/Lore:Black_Marsh)
- [UESP: Dwemer Ruins](https://en.uesp.net/wiki/Lore:Dwemer_Ruins)
- [The Imperial Library: Kyne's Challenge, Black Marsh](https://www.imperial-library.info/content/black-marsh-0)
- [The Imperial Library: The Improved Emperor's Guide to Tamriel, Black Marsh](https://www.imperial-library.info/content/black-marsh)
