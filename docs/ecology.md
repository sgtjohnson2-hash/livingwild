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

## Offline census (tools/SimRun, 12x12 regions, wolves on, seed 4)

After 20 years: whitetail ~400 herds, red fox ~120, hare ~2400, pig ~360, wolf 16 (down from ~44). Prey is steady; wolves fade slowly. That is the known open problem.
