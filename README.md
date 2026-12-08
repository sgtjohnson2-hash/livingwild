# Living Wild

Vintage Story 1.22.x mod (modid `livingwild`) that turns animal and fish spawns into a persistent living population. Server-side; optional on clients (it only reshapes the bear cubs there).

Animals are tracked as herds, packs, pairs and loners with individual members (sex, age, condition, pregnancy). They breed in season, raise young, disperse, pair up, migrate, keep dens and nests, hunt and get hunted, starve in hard winters and die of old age. All of it keeps running when no player is near: unloaded herds are simulated abstractly per 256x256 region and get bodies again when their chunks load.

No population caps. Numbers settle through food (season, climate, crowding), predators and territory.

## What it does

- **Seeding**: each region is sampled from worldgen climate (temperature, rain, forest, shrubs, altitude, water) and gets the animals whose vanilla spawn conditions fit, at about 55% of carrying capacity.
- **Adoption**: vanilla wild spawns are adopted into the nearest herd or found a new one, so other mods' animals and vanilla spawning still feed in. Tamed, owned, bred (generation > 0) or claimed animals are never touched.
- **Life**: seasonal breeding windows (hemisphere-aware), gestation and litter sizes from real natural history, weaning, maturity, senescence, orphan deaths, starvation.
- **Groups**: packs, clans, harems, herds, pairs; young disperse at maturity, lone wanderers find mates, bachelor bands form, herds merge in winter and split when too large.
- **Movement**: altitudinal (elk, goats), seasonal (caribou), nomadic (gazelle, arctic fox), follow-prey (wolves).
- **Dens**: caves and dug dens for bears and wolves, burrows, tree hollows, ledges, beds, nests and forms. Digging touches only soil/clay/peat/forest floor, never in land claims.
- **Hibernation**: bears den up for winter, raccoons go torpid in deep cold.
- **Predation**: type III functional response with a prey refuge; kills leave a real carcass when bodied.
- **Bodies**: the herd record is the truth; bodies are spawned near the herd (never within 40 blocks of a player, never in claims) and follow it. Babies grow into adults through the vanilla grow behaviour and stay in their herd.
- **Fish**: every vanilla fish lives in shoals in its own water (rivers and lakes, sea, coral reef), spawns in its real season, hatches fry, makes spawning runs (salmon and sturgeon from the sea up rivers; salmon die after spawning), follows warm water (herring, tuna, mahi-mahi), and eats or gets eaten by other fish. Bears fish the salmon runs.
- **Bear cubs**: a new cub entity for every kind of bear, using the game's own bear model at cub size (cub proportions on clients that have the mod). Cubs follow the sow and grow into vanilla adult bears.
- **Load**: budgeted per second, reads the shared governor (`holyorder.governor.*` ObjectCache keys) with a local fallback.

## Species

Every vanilla 1.22.7 wild animal with a spawn entry: wolf, fox, hare, raccoon, bear, hyena, deer (all types incl. caribou, elk, moose), gazelle, goat (incl. muskox, takin), sheep, pig, chicken, and all 56 fish types (freshwater, saltwater, reef). Also our `warbeasts` wargs and war boars, and Feverstone's wild horses if those mods are installed. Numbers per species are in [docs/ecology.md](docs/ecology.md).

## Commands (controlserver)

- `/livingwild` status, load, region count
- `/livingwild census` population by species
- `/livingwild near [radius]` herds around you
- `/livingwild herd <id>` one herd's members, den and life log
- `/livingwild types` which entity types were matched

## API for other mods (ObjectCache, all `System.Func`)

- `livingwild.find` `(double x, double z, double radius, string glob) -> double[] {x, y, z, count, herdId, denX, denY, denZ}` or null. Nearest herd whose `sp-type` matches the glob (e.g. `deer-*`, `*`).
- `livingwild.near` `(double x, double z, double radius) -> List<object[]> {"sp-type", x, y, z, count, id, name}`.
- `livingwild.dens` `(double x, double z, double radius) -> List<double[]> {x, y, z, herdId}`.
- `livingwild.describe` `(long herdId) -> string`.
- `livingwild.fish` `(double x, double z, double radius) -> List<object[]> {"fish-{water}-{genus}-{species}", x, y, z, adults, herdId, water ("fresh"/"salt"/"reef"), bool onSpawningRun, bodyKg}`, nearest first. For fishermen: a shoal on its spawning run is where and when to fish. `livingwild.find` with a glob like `fish-freshwater-*` also works.

Bodies carry `livingwildHerd` (long) and `livingwildMember` (int) attributes, and EntityAgent.HerdId is the herd id.

## Config (ModConfig/livingwild.json)

`Abundance` (multiplies carrying capacity), `SeedFill`, `Predation`, `BodiesPerSecond`, `BudgetMsPerSecond`, `AdoptGameSpawns`, `DigDens`, `NoPopRadius`, `Disabled` (species list), `Overrides` (per `sp` or `sp-type`, any profile field), `Debug`.

## Known gaps

- Invertebrates (butterflies, bees) are not simulated.
- Fish eggs and larvae aren't tracked: fry enter the record a few weeks old, and get a body at ~40% of maturity.
- Bear cubs have adult proportions on clients without the mod (just small).
- Sparse fish-eaters (pike, sturgeon) can fade where only a few were stocked.
- Wolves slowly fade in small simulated worlds (about 20 years offline); vanilla wolf spawns near players re-seed them through adoption. Needs tuning against a real map.
- Not yet tested in game.

## Build

```
dotnet build src/LivingWild.Mod -c Release   # dist/livingwild_0.2.0.zip
dotnet test tests/LivingWild.Tests
dotnet run --project tools/SimRun -c Release -- 20 1 4 12   # offline census: years predators seed size
```

Set `VINTAGE_STORY` to your game folder (defaults to /opt/vsref).

## License

MIT
