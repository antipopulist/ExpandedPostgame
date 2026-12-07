# Expanded Postgame

Version 1.0.0 for Against the Storm, BepInEx 5 and ATS API 3.7.0.

Continue after a normal victory to launch postgame. Construct the Citadel Outpost (original stone-and-timber model, 60 planks, 30 bricks, 30 fabric). Select the completed Outpost to use its five icon tabs at the top of the native building panel. Services require a completed, awake Outpost.

Includes a gold reputation overlay filling right to left and native diamond reward markers (blueprints below, relics above; Stormforged red), four permanent forest-calming stages, deliveries, five-minute mystery-changing expeditions, blueprint/cornerstone purchases, trade upgrades, and scaled departure rewards. Progress is saved through ATS API.

At full reputation the defaults grant five additional seal fragments, two reserve embarkation points, and 50% extra normal settlement XP/resources. Disable these in the mod settings. Additional cycle time defaults to 50% of postgame years, capped at three; only whole years are charged, rounding down. Early departure scales rewards down, rounding integer rewards down.

The shop has separate price counters per category. Outpost cornerstone choices use the native selection panel, but cannot be rerolled or extended. Trade upgrades and completed forest-calming rites persist for the settlement.

See TESTING.md for validation scope and in-game checks. Tutorials, sealed biomes and Queen's Hand are currently excluded. Custom settlements do not pay metagame rewards.

## Building from source

Requires Windows, the .NET 10 SDK, .NET Framework 4.7.2 targeting pack, an installed copy of Against the Storm, BepInEx 5, and ATS API 3.7.0. Game/API assemblies and generated game textures are not included in this repository.

Generate the recolored textures from your own game installation, then build:

```powershell
python -m pip install UnityPy numpy "Pillow>=12"
python scripts/bake-textures.py --game-data "D:/SteamLibrary/steamapps/common/Against the Storm/Against the Storm_Data"
./scripts/build.ps1 -GamePath "D:/SteamLibrary/steamapps/common/Against the Storm"
```

The project defaults to API.dll in the Default r2modman profile. For other installations, invoke `dotnet build src/ExpandedPostgame/ExpandedPostgame.csproj -c Release` with MSBuild properties `-p:GamePath=...`, `-p:BepInExPath=...` and `-p:ApiPath=...`.

Run the game-independent checks with:

```powershell
dotnet run --project tests/ExpandedPostgame.Tests/ExpandedPostgame.Tests.csproj -c Release
```

To install a local build, close the game and run `scripts/install-test.ps1 -ProfilePath <your mod profile folder>`. The script backs up the previous installed mod folder. Alternatively, copy the built `Reman.ExpandedPostgame.dll` and its `assets` directory into `BepInEx/plugins/Reman-ExpandedPostgame`.

This repository contains the mod source and asset-generation scripts. See [TESTING.md](TESTING.md) for manual checks; [DESIGN.md](DESIGN.md) preserves early design notes and is not a current feature specification.

The Hostility tab combines all four stages as named icon boxes with hover details. Select a stage to inspect its requirements. Click an offering icon to choose goods with the native selector; right-click fuel or food to return to mixed stocks. Selections persist, and goods are only spent on Deliver offering.


### Lumberjack Hut

An Experimental blueprint for renewable woodcutting. Workers cut trees inside a cyan-accented hut with decorative trees matching the biome. Uses native woodcutting recipes, biome tree yields and bonus-resource chances, woodcutter hostility, camp upgrades, and applicable production/workplace bonuses. Each fully harvested tree cycle contributes to tree-cutting effects without removing real trees or revealing glades.

### Deep Mine

An Experimental blueprint for renewable mining without a deposit. Select any native mine resource with the circular arrow. Uses normal mine construction costs, production and bonus yields, and upgrades; deposit-expansion upgrades instead add one Mining Automaton each. Recolored violet to distinguish it from normal mines.

### Renewable gathering camps

Experimental blueprints: Wildlife Lodge (trapping/fishing), Forager's Garden (foraging/herbalism), and Materials Yard (stonecutting/harvesting). Each offers only large nodes in the biome's generation pool, plus gigantic nodes in the Marshlands. The central 2x2 camp and five 2x2 decorative nodes matching the selected resource occupy a 6x4 footprint, with an open approach to the front entrance. Decorations remain consistent after reload.

Uses native gathering production, secondary resource chances, and recipe tags (including Clan Hall's gathering bonus), with original camp-specific production and workplace bonuses forwarded. Fishing uses unbaited production. Renewable deposit cycles also count toward deposit-depletion effects. All standard biomes have options in all three groups; an empty group on a custom biome is omitted from the Experimental pool.

### Packaged textures

Building recolors ship as full-resolution DXT5 textures with mipmaps, compressed on disk. Keep the `assets/textures` folder beside the DLL. Players do not need a generated texture cache or an offline baking tool. Missing textures fall back to the original game appearance.

Maintainers can regenerate assets using `scripts/bake-textures.py --game-data <Against the Storm_Data>` with Python, UnityPy, NumPy, and Pillow 12 or newer. The script reads the installed game's original assets; no gameplay session is needed. Rebuild and package the DLL together with the asset folder. Startup registration timings remain in the BepInEx log.

### Prestige expeditions

The Expeditions page offers forest and prestige expeditions. A prestige expedition deactivates the highest two remaining prestige tiers in the settlement. Each type has its own auto-repeat checkbox; they share supplies, duration, and a single expedition slot. Prestige expeditions require Prestige difficulty and stop when all tiers have been handled. The settlement retains its original difficulty for rewards.

### Postgame orders

Use **Postgame orders** directly below the Orders tab to switch between the five new orders and vanilla orders. Accepted postgame orders appear in the right-side tracker; use the card checkbox to hide or show them. The first order, **A Foothold Beyond the Storm**, unlocks after 30 seconds and asks you to build the Citadel Outpost. Two medium orders arrive after one postgame year, and two hard orders after two years. Each medium/hard slot offers two distinct objectives to choose from.

| Order | Rewards |
| --- | --- |
| Outpost | 75 amber, 25 tools, a normal blueprint choice, 1 reputation |
| Medium | Two thematic supply rewards, a normal blueprint or epic relic choice, 1 reputation |
| Hard | Two larger thematic supply rewards, a legendary relic choice, 1 reputation |

Objectives cover forest calming, housing, population, needs, resolve, trade, and stockpiles. Timed objectives must hold continuously after selection; an earned timed completion remains claimable. Sales and Outpost purchases count from acceptance. Pack deliveries consume their required goods. Arrival times and selected objectives persist when saving, and orders continue arriving after the gold reputation bar fills.

For testing, `postgame.unlockOrders` makes all five slots available immediately without completing their objectives.

New orders light up the native Orders button; opening it takes you to the postgame page. The Outpost order also opens the choice screen, with a single option. Housing orders reward building materials; needs orders reward food, clothing, or service goods; forest orders reward fuel and purging fire; trade orders reward amber and trade packs. Every order grants exactly 1 reputation. Completed orders are not paid again when updating the mod.
### Original Citadel Outpost art

The Outpost uses an original 18,120-triangle mesh, one shared 2048x2048 painted atlas, and a matching grounded icon. The runtime mesh omits the 90 triangles of static flame geometry from the 18,210-triangle Blender source. The brazier uses the installed game's native hearth VFX with an orange-to-green gradient; no game VFX is redistributed. It lights after construction, extinguishes while sleeping, and follows the building on rotation or reload. Keep `assets/outpost` beside the DLL along with `assets/textures`.

To re-export from the approved Blender source:

```powershell
blender --background --python scripts/export-outpost.py -- path/to/Citadel_Outpost.blend
python scripts/validate-outpost.py
```

Build first, then run `python scripts/package-thunderstore.py` to produce a versioned archive under `dist`. The release version is checked against the project, plugin and Thunderstore manifest.
