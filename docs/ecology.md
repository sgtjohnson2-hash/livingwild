# Ecology model

## Species numbers

Defaults from `Ecology.Defaults()`. Breeding windows are year fractions (0 = start of January, northern hemisphere; flipped half a year in the south). Gestation is in real days and is scaled to the game year (`days / 365 × DaysPerYear`). Density is the carrying capacity per 32x32 chunk on ideal land. Every field can be changed per species or per type in `ModConfig/livingwild.json` under `Overrides`.

| Species | Social | Group | Density/chunk | Home range | Breeds (year frac) | Gestation d | Litter | Litters/yr | Lifespan y | Survival ad/juv | Migration | Den | Hibernates | Meat kg/d |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Grey wolf (`wolf`) | Pack | 2-8 | 0.004 | 700 | 0.04-0.21 | 63 | 3-7 | 1 | 10 | 0.86/0.65 | FollowPrey 900 | Den |  | 1.2 |
| Fox (`fox`) | Pair | 2-2 | 0.02 | 250 | 0.00-0.13 | 52 | 3-7 | 1 | 6 | 0.72/0.5 | None | Burrow |  | 0.15 |
| ↳ type overrides: arctic |||||||||||||||
| Hare (`hare`) | Solitary | 1-3 | 0.22 | 80 | 0.08-0.67 | 42 | 1-4 | 4 | 5 | 0.65/0.4 | None | Form |  |  |
| ↳ type overrides: arctic, indian, cape, scrub |||||||||||||||
| Raccoon (`raccoon`) | Solitary | 1-5 | 0.05 | 110 | 0.04-0.21 | 64 | 2-5 | 1 | 5 | 0.6/0.45 | None | TreeHollow | yes | 0.1 |
| Bear (`bear`) | Solitary | 1-4 | 0.004 | 420 | 0.33-0.54 | 220 | 1-3 | 1 | 22 | 0.92/0.6 | None | Cave | yes | 1.5 |
| ↳ type overrides: polar, panda, sun, black |||||||||||||||
| Spotted hyena (`hyena`) | Clan | 3-14 | 0.008 | 630 | all year | 110 | 1-2 | 1 | 14 | 0.85/0.55 | None | Communal |  | 1.2 |
| Deer (`deer`) | Herd | 2-10 | 0.12 | 170 | 0.75-0.92 | 200 | 1-2 | 1 | 12 | 0.85/0.6 | None | Bed |  |  |
| ↳ type overrides: caribou, elk, moose, fallow, redbrocket, marsh, water, pudu, taruca, chital, guemal, pampas, whitetail |||||||||||||||
| Gazelle (`gazelle`) | Herd | 5-40 | 0.2 | 220 | all year | 170 | 1-1 | 2 | 12 | 0.8/0.5 | Nomadic 900 | None |  |  |
| Wild goat (`goat`) | Herd | 3-15 | 0.1 | 180 | 0.83-0.02 | 165 | 1-2 | 1 | 14 | 0.88/0.55 | Altitudinal 400 | Ledge |  |  |
| ↳ type overrides: muskox, takingold, nubian, sirohi, ibexnub, angora, valais, markhor |||||||||||||||
| Wild sheep (`sheep`) | Herd | 3-14 | 0.1 | 200 | 0.83-0.96 | 175 | 1-1 | 1 | 12 | 0.88/0.55 | Altitudinal 450 | Ledge |  |  |
| ↳ type overrides: mouflon |||||||||||||||
| Wild pig (`pig`) | Herd | 3-16 | 0.08 | 180 | 0.83-0.04 | 115 | 3-8 | 2 | 10 | 0.7/0.4 | None | Nest |  |  |
| ↳ type overrides: redriver, warthog |||||||||||||||
| Junglefowl (`chicken`) | Harem | 3-10 | 0.12 | 90 | 0.08-0.46 | 30 | 3-6 | 3 | 5 | 0.55/0.3 | None | Nest |  |  |
| Warg (`warg`) | Pack | 3-10 | 0.003 | 800 | 0.04-0.21 | 70 | 2-5 | 1 | 12 | 0.82/0.6 | FollowPrey 1000 | Den |  | 3 |
| War boar (wild) (`warboar`) | Herd | 3-12 | 0.03 | 260 | 0.83-0.04 | 120 | 2-6 | 1 | 12 | 0.8/0.5 | None | Nest |  |  |
| Wild horse (`horse`) | Harem | 3-12 | 0.04 | 380 | 0.25-0.58 | 340 | 1-1 | 1 | 20 | 0.9/0.7 | Nomadic 600 | None |  |  |

Sources: standard natural-history references (gestation, litter size, breeding season, lifespan, social structure, home range) for each real species, crossed with the game's 1.22.7 entity JSON (codes, spawn conditions, grow times). Densities and predator meat needs were lowered from real values so the model holds steady on a game-sized map; real figures wiped out the deer within a few simulated decades.

## Fish

Every fish in vanilla 1.22.7 (16 freshwater genera, 19 sea, 7 reef; species words are the game's types). The game itself gives fish one adult body, no young, no breeding and no movement beyond wandering; here each genus lives its real life history. "Fry kept" is the number of young per spawning that survive the first weeks (the record doesn't track eggs and larvae; real fish lay thousands). Densities are adults per chunk of the right kind of water.

| Fish | Water | Shoal | Kg | Spawns | Egg-to-fry d | Fry kept | Mature d | Life y | Survival ad/juv | Moves | Eats fish |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Alewife (`fish-freshwater-alewife`) | fresh | Shoal 8-24 | 0.2 | Apr-Jun | 5 | 8-20 | 1100 | 8 | 0.6/0.15 | Spawning 600 |  |
| Chub (`fish-freshwater-chub`) | fresh | Shoal 4-14 | 0.6 | May-Jul | 8 | 6-16 | 1100 | 12 | 0.72/0.2 |  |  |
| Crappie (`fish-freshwater-crappie`) | fresh | Shoal 4-14 | 0.5 | Apr-Jun | 4 | 6-16 | 800 | 8 | 0.6/0.25 |  |  |
| Perch (`fish-freshwater-perch`) | fresh | Shoal 5-18 | 0.3 | Mar-May | 14 | 8-18 | 800 | 10 | 0.65/0.2 |  |  |
| Piranha (`fish-freshwater-piranha`) | fresh | Shoal 6-20 | 1 | Dec-Apr | 3 | 6-16 | 550 | 10 | 0.72/0.25 |  |  |
| Trout (`fish-freshwater-trout`) | fresh | Shoal 1-4 | 2 | Oct-Dec | 100 | 6-14 | 1100 | 10 | 0.7/0.25 | Spawning 500 | yes |
| Bass (`fish-freshwater-bass`) | fresh | Shoal 1-5 | 2 | Apr-Jun | 4 | 6-14 | 1200 | 13 | 0.72/0.25 |  | yes |
| Carp (`fish-freshwater-carp`) | fresh | Shoal 3-12 | 5 | May-Jul | 5 | 8-20 | 1200 | 20 | 0.8/0.15 |  |  |
| Catfish (`fish-freshwater-catfish`) | fresh | Shoal 1-6 | 4 | May-Jul | 7 | 6-14 | 1500 | 20 | 0.8/0.25 |  | yes |
| Pickerel (`fish-freshwater-pickerel`) | fresh | Solitary 1-2 | 1 | Mar-Apr | 10 | 6-16 | 730 | 8 | 0.62/0.2 |  | yes |
| Salmon (`fish-freshwater-salmon`) | fresh | Shoal 4-16 | 4 | Oct-Dec | 7 | 10-24 | 1100 | 3.5 (dies after spawning) | 0.8/0.12 | Spawning 900 |  |
| Tilapia (`fish-freshwater-tilapia`) | fresh | Shoal 4-16 | 2 | all year x4 | 12 | 4-10 | 200 | 9 | 0.62/0.3 |  |  |
| Walleye (`fish-freshwater-walleye`) | fresh | Shoal 3-10 | 3 | Mar-May | 14 | 8-18 | 1200 | 15 | 0.72/0.15 | Spawning 400 | yes |
| Pike (`fish-freshwater-pike`) | fresh | Solitary 1-2 | 8 | Mar-Apr | 12 | 6-16 | 900 | 20 | 0.78/0.18 | Spawning 350 | yes |
| Arapaima (`fish-freshwater-arapaima`) | fresh | Pair 1-2 | 100 | Dec-Mar | 5 | 4-10 | 1800 | 20 | 0.88/0.3 |  | yes |
| Wels catfish (`fish-freshwater-sheatfish`) | fresh | Solitary 1-2 | 50 | May-Jul | 3 | 6-14 | 1300 | 30 | 0.88/0.15 |  | yes |
| Sea bream (`fish-saltwater-bream`) | salt | Shoal 6-20 | 1 | Mar-Jun | 3 | 8-20 | 730 | 15 | 0.72/0.15 |  |  |
| Gurnard (`fish-saltwater-gurnard`) | salt | Shoal 3-10 | 0.6 | Jun-Sep | 5 | 6-16 | 730 | 10 | 0.7/0.2 |  |  |
| Haddock (`fish-saltwater-haddock`) | salt | Shoal 6-20 | 2 | Feb-Jun | 15 | 8-18 | 1100 | 20 | 0.72/0.12 |  |  |
| Hake (`fish-saltwater-hake`) | salt | Shoal 6-20 | 1 | Jun-Oct | 3 | 8-18 | 730 | 12 | 0.7/0.2 | Seasonal 1200 |  |
| Herring (`fish-saltwater-herring`) | salt | Shoal 10-30 | 0.3 | Mar-Apr | 14 | 10-24 | 1100 | 15 | 0.65/0.12 | Seasonal 1500 |  |
| Mackerel (`fish-saltwater-mackerel`) | salt | Shoal 10-30 | 0.5 | May-Jul | 5 | 10-24 | 730 | 15 | 0.7/0.12 | Seasonal 1500 |  |
| Pollock (`fish-saltwater-pollock`) | salt | Shoal 8-24 | 1 | Feb-Apr | 14 | 8-20 | 1300 | 15 | 0.7/0.12 |  |  |
| Ocean perch (`fish-saltwater-perch`) | salt | Shoal 4-16 | 0.8 | Oct-Dec | 120 | 4-10 | 1800 | 40 | 0.9/0.15 |  |  |
| Barracuda (`fish-saltwater-barracuda`) | salt | Shoal 1-4 | 10 | Apr-Sep | 3 | 6-16 | 1000 | 14 | 0.8/0.15 |  | yes |
| Grouper (`fish-saltwater-grouper`) | salt | Solitary 1-2 | 20 | Jan-Mar | 2 | 6-16 | 1800 | 30 | 0.88/0.12 |  | yes |
| Pink salmon (`fish-saltwater-salmon`) | salt | Shoal 8-24 | 2 | Aug-Oct | 7 | 10-24 | 680 | 2.2 (dies after spawning) | 0.8/0.12 | Spawning 1500 (sea to river) |  |
| Red snapper (`fish-saltwater-snapper`) | salt | Shoal 3-12 | 4 | May-Sep x2 | 1 | 6-16 | 1100 | 35 | 0.85/0.1 |  | yes |
| Skipjack tuna (`fish-saltwater-tuna`) | salt | Shoal 10-30 | 3 | all year | 1 | 10-24 | 365 | 8 | 0.6/0.1 | Seasonal 2000 | yes |
| Wolffish (`fish-saltwater-wolf`) | salt | Pair 1-2 | 5 | Sep-Nov | 90 | 4-10 | 2000 | 20 | 0.88/0.3 |  |  |
| Amberjack (`fish-saltwater-amberjack`) | salt | Shoal 3-12 | 20 | Mar-Jun | 2 | 6-16 | 730 | 15 | 0.8/0.1 | Seasonal 1500 | yes |
| Mahi-mahi (`fish-saltwater-mahi-mahi`) | salt | Shoal 3-10 | 15 | all year x3 | 2 | 6-16 | 150 | 4 | 0.5/0.15 | Seasonal 2000 | yes |
| Wreckfish (`fish-saltwater-wreckfish`) | salt | Shoal 1-4 | 25 | Jan-Mar | 3 | 6-16 | 1800 | 40 | 0.9/0.12 |  | yes |
| Coelacanth (`fish-saltwater-coelacanth`) | salt | Shoal 1-3 | 80 | all year | 1000 | 4-10 | 7300 | 60 | 0.97/0.6 |  |  |
| Sturgeon (`fish-saltwater-sturgeon`) | salt | Shoal 1-6 | 100 | Apr-Jun | 7 | 10-30 | 4400 | 60 | 0.93/0.1 | Spawning 2000 (sea to river) |  |
| Angelfish (`fish-reef-angel`) | reef | Harem 2-5 | 0.1 | all year x4 | 30 | 2-6 | 365 | 10 | 0.75/0.25 |  |  |
| Butterflyfish (`fish-reef-butterfly`) | reef | Pair 2-2 | 0.1 | all year x4 | 30 | 2-6 | 365 | 7 | 0.75/0.25 |  |  |
| Clownfish (`fish-reef-clown`) | reef | Pair 2-6 | 0.05 | all year x6 | 8 | 2-6 | 500 | 10 | 0.85/0.2 |  |  |
| Pufferfish (`fish-reef-puffer`) | reef | Solitary 1-2 | 0.4 | all year x2 | 5 | 3-8 | 400 | 10 | 0.85/0.25 |  |  |
| Tang (`fish-reef-tang`) | reef | Shoal 4-14 | 0.3 | all year x3 | 30 | 3-8 | 550 | 20 | 0.8/0.2 |  |  |
| Triggerfish (`fish-reef-trigger`) | reef | Solitary 1-2 | 5 | all year x2 | 5 | 3-8 | 730 | 15 | 0.85/0.2 |  |  |
| Wrasse (`fish-reef-wrasse`) | reef | Shoal 6-20 | 0.1 | all year x4 | 25 | 3-8 | 365 | 8 | 0.7/0.2 |  |  |

How fish differ from land animals:

- **Water**: regions record which sampled columns are fresh water, sea, or sea over coral, with surface and bed heights. A fish type is stocked and moves only between known spots of its water, within the depth band of its game spawn conditions (catfish and walleye deep, coelacanth very deep). Each type is patchy, as in the game (randomMapCodePool): common in some stretches, scarce in others.
- **Spawning**: at the season's start the shoal spawns once (salmon then die, males too); fry hatch after the egg time, are left to themselves, and get a body once they are about 40% of the way to maturity.
- **Spawning runs**: salmon and sturgeon leave the sea for the nearest river; walleye, trout, alewife, grass carp and pike go upstream or to their spawning shallows; all go back when the season ends.
- **Seasonal sea migration**: herring, hake, tuna, amberjack and mahi-mahi follow the warm water, poleward in summer and back in winter.
- **Food**: plankton and insect food follows the warmth of the water within what the fish is built for; fish are cold-blooded and need less in cold water. Fish-eaters (pike, bass, walleye, catfish, wels, arapaima, barracuda, grouper, tuna...) live mainly on fish they catch, swallow prey whole (no spoilage), ignore fry too small to bother with, and regulate each other (big pike eat small pike).
- **Bears** fish the salmon runs; they can't catch fish in open water.

## Bear cubs

Vanilla 1.22.7 has no young bear. Living Wild adds `livingwild:bear-{type}-cub-{male|female}` for all five kinds. It reuses the game's own bear model and coat at cub size (nothing of the game's is copied into the mod). If the mod is also installed on a client, that client reshapes the cub: bigger head, shorter snout, larger ears, small claws and teeth. Cubs follow their mother, run from people, wolves and hyenas, sleep a lot, and their cry when hurt alarms the sow (same herd). After about one game year a cub grows into the vanilla adult bear and stays with its mother until it is weaned.

## How a day works (per herd)

1. **Season and climate**: today's temperature is the region's worldgen temperature swung by a seasonal curve (bigger swing in cold regions).
2. **Hibernation**: bears den up when their den window opens and it is cold; raccoons go torpid below -6 °C. Hibernators burn very little and are not bodied.
3. **Food**: forage = season × temperature (measured against the coldest climate the animal spawns in) × rain × crowding. Crowding for territorial animals is counted over their home range; for others over the region. Predators eat from their larder of kills.
4. **Condition**: each member's condition moves toward intake minus need. Need rises with cold, lactation and late pregnancy, and drops 20% in freezing weather (winter metabolic slowdown).
5. **Death**: annual survival rate converted to daily, plus senescence past lifespan, starvation below 0.15 condition, orphans that lose their mother before weaning, and an overcrowding hazard for territorial species.
6. **Breeding**: in the window, females in good condition conceive; litter size scales with condition. Territorial species stop breeding above 1.6× crowding.
7. **Group life**: young disperse at maturity (pack and clan species mainly), lone wanderers look for a mate within the dispersal range, bachelors band up, winter aggregators merge, oversized groups split.
8. **Movement**: herds drift within their home range toward better forage; migrants travel between summer and winter ranges or follow prey.
9. **Hunting**: predators kill with a type III functional response (scarce prey gets a refuge), limited by group size, prey defence and handling time.

Unloaded regions advance in 1, 3 or 6 day strides when they are caught up, so a region nobody visited for a season is brought up to date in a few ticks.

## Offline census, fish (16x16 regions: sea, rivers and lakes)

After 15 years: perch ~180-400, chub ~400-800, trout 40-100, carp 120-280, herring 1100-1800, haddock 450-2500, mackerel 1400-2600, pink salmon swinging 600-1600 with their two-year cycle. Sparse fish-eaters (pike, sturgeon) can fade in worlds where only a handful were stocked; game spawns near players restock them. In a lake stocked evenly, pike and perch settle together (perch about a third lower than without pike).

## Offline census (tools/SimRun, 12x12 regions, wolves on, seed 4)

After 20 years: whitetail ~400 herds, red fox ~120, hare ~2400, pig ~360, wolf 16 (down from ~44). Prey is steady; wolves fade slowly. That is the known open problem.

## Birds and bats (0.3.0)

Profiles are in `src/LivingWild.Core/Birds.cs` (one species key per body plan, kinds as types, so a hawk's prey can be `songbird` or `songbird-robin`). Timings are real natural history for a temperate northern bird of the kind; `GestationDays` is laying plus incubation, `WeaningDays` fledging plus the weeks the parents still feed them.

| Plan | Clutch | Lay+incubate (d) | Fledge+fed (d) | Broods | First breeds | Adult survival | Notes |
|---|---|---|---|---|---|---|---|
| songbird | 3-6 (tit 6-10) | 18 | 28 | 2 (robin, blackbird, sparrow 3) | 10 months | 0.5-0.62 | swallow, warbler away Oct-Mar |
| corvid | 3-6 | 22 | 60 | 1 | 2 y (raven 3) | 0.75-0.85 | rob nests |
| dove | 2 | 17 | 30 | 3 (rock dove all year) | 6 months | 0.6 | turtle dove away |
| gamebird | 6-12 (partridge 10-18) | 32 | 60 | 1 | 10 months | 0.45 | ground nest, pheasant/turkey/capercaillie harems |
| duck | 7-12 | 38 | 55 | 1 | 10 months | 0.6 | teal away; eider, merganser fish |
| goose | 4-7 | 35 | 110 | 1 | 2 y | 0.8 | families stay through winter |
| wader | 3-5 | 30 | 60 | 1 | 2 y | 0.8 | colony; stork, crane away |
| raptor | 1-4 | 40 | 80 | 1 | 2-4 y | 0.85-0.93 | pairs on big territories |
| owl | 2-7 | 36 | 80 | 1 | 10 months | 0.7-0.85 | nocturnal |
| seabird | 1-3 | 24-46 | 30-90 | 1 | 4-5 y | 0.88-0.92 | cliff colonies; tern away |
| bat | 1 (pipistrelle 2) | 50 | 35 | 1 | 1 y | 0.84 | cave roost, hibernates below 4 C |

Model choices, with why:

- Birds and bats compete only within their own kind (`TallyKey`): a hedge holds sparrows, robins and tits side by side.
- Flocks (and harems of game birds) count crowding over the 3x3 surrounding regions: they feed over miles.
- A pair of songbirds defends the heart of its range (0.6 of HomeRange); chicks don't count toward territory.
- Predators find prey "thin" by its regional numbers, not by its territory (a pair always fills its own territory however few pairs are left), which gives scarce pairs the same refuge as scarce flocks.
- Background food that the game doesn't have as animals: voles and mice for hawks and owls (`raptor` diet), carrion for vultures and kites, sticklebacks, sand eels, frogs and shrimp for fish-eating birds (`fisher`). Their kills of game animals come on top. Insect-eaters (`insectivore`) find next to nothing below ~2 C, which is what sends swallows south and bats to sleep. Birds get +0.12 winter forage (seeds, berries, caches, ranging far).
- A bird reaches only the shallows: fish hunted by birds count 0.3 as available (bears on a salmon run don't get this cut).
- Pairs never split as a group (it was taking nestlings from their parents; this also fixed fox kits).
- Migrants away (`Migration.Away`) only age and face the journey (their adult and juvenile survival); late broods hold the parents back up to a month.

Offline 15-year census (6x6 temperate regions, a third of them with lakes, a sea coast, every kind together with their predators): every kind persists. Fish-eating birds over-fish a test world with only three fish species; a real map has many more fish, but watch perch and pike numbers near heronries.

## The blight on record

`Ecosystem.BlightAt(x, z)` (from The Murmur's hearts: 1 within a heart's radius, fading to 0 at 1.5x) adds 0.15 infection a day, plus 0.06 x the share of the group already over 0.3 (contagion); outside it decays 0.02 a day. Over 0.3 costs condition. Eating a blighted animal adds 0.25 x its infection to one of the hunters. At 0.99 the animal is taken: it stops breeding, eating, ageing and dying on paper, and waits for a body. In the world the mod hands the record's infection to the body (`murmur.addInfection`), reads it back, and lets a body Murmur has turned leave the record (`TakeByBlight`, counted per herd).
