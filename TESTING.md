# Citadel Outpost Codex correction

- The Outpost now uses a dedicated native simple preview with its descriptive blurb, icon and construction costs. Empty recipe/passive-effect panels and the irrelevant specialization line are absent.
- Open Codex > Buildings > Citadel Outpost, then Academy, a normal simple building, and the Outpost again. Check that other buildings retain their recipe/effect/specialization information and repeated visits do not duplicate the Outpost preview.
- Check from the main menu as well as a settlement. In-game UI verification remains with the user.

# Visual correction pass

- Separated the window mullion/transom surfaces by 14 mm and moved the facade rails clear of the stone cornices.
- Replaced the Academy footprint mask with all 16 occupied cells of a 4x4 square. Existing saves should be checked for nearby objects occupying previously empty corners; use a newly placed Outpost to check the new footprint.
- Fire now clones the native hearth VFX GameObject, preserving its renderer/material/layer/event setup, and explicitly reinitializes and plays on activation.
- Build icon now faces the same direction as the Academy icon and has an opaque mossy ground background.
- In-game verification remains with the user. Confirm flame visibility, placement mask, icon orientation and flicker in this corrected build.

# 1.0.0 Citadel Outpost visual checks

Build status: Release compilation passes with zero warnings/errors. All 7,024 existing core checks pass. The exported mesh, normals, winding, UVs, bounds, 2048 atlas and 512 grounded icon pass the asset audit. In-game validation is pending user testing; no settlement was loaded or changed during this update.

1. Launch modded through the Default r2modman profile. Check the BepInEx log for `Expanded Postgame 1.0.0 loaded`, `Citadel Outpost original mesh: 18120 triangles`, and `Registered Citadel Outpost`. Any Academy fallback message indicates a missing asset or prefab mismatch.
2. Load a disposable postgame save with an existing Outpost. Confirm the new model, icon, preserved costs/progression, selection highlight and five tabs. Check its front, back and both sides, including the corrected windows, tower masonry and centered signal lantern.
3. Place a new Outpost, rotate it four ways, and check placement tint, footprint, entrance and scaffolding. Fire should stay off until construction finishes.
4. On completion, check that the brazier flame originates in the bowl with orange at its base and green toward its tips. It must stay attached during rotation and be appropriately scaled. The log should report `orange/green gradient supported=True`.
5. Sleep and wake the building. Fire should switch off/on within half a second. Save/reload an awake completed Outpost and an unfinished one. Check for missing or duplicated fire, flicker, incorrect shadows, and errors in `BepInEx/LogOutput.log`.

The temporary visual-test helper was removed before handoff. The exported art is original; the fire effect and building shader are referenced from the installed game.

---

# Development test checklist

## Install and first test

Use a separate **in-game profile** for testing; an r2modman profile alone does not isolate the game's saves. Keep BepInEx and ATS API 3.7.0 enabled. Close the game before installing. Run scripts/install-test.ps1 with the target r2modman profile folder. This installs the DLL and its assets, and backs up the existing mod folder.

1. Start modded. Check BepInEx/LogOutput.log for “Registered Citadel Outpost” and Harmony/load errors.
2. Before victory, confirm there are no gold overlay or milestone markers.
3. Win a normal settlement and select Continue Playing. Confirm ordinary rewards are awarded once, no popup opens, and the Outpost becomes buildable.
4. Construct it; select it. Check all five pages fit the native building menu; switch to an ordinary service building and verify its normal controls return. Gain reputation through resolve and an event. The native blue bar should remain full beneath the gold bar, which fills right to left. Blueprint diamonds belong below the bar, relic diamonds above, with red Stormforged diamonds. Diamonds remain after earning reputation and disappear after selecting the reward. Hover each diamond to check its reward and threshold.
5. Save and reload. Confirm reputation, purchases, milestone claims and Outpost availability survive.

## Feature checks

- At reputation 1/2/3, confirm blueprint, wildcard and Stormforged choices appear. Test an 18-point cap and a lower difficulty. There are no extra choices at 16 or 18.
- Resolve some dangerous/forbidden events before victory. Verify the Outpost's counts include these and exclude undiscovered glades. Complete stages in a different order; confirm supplies are charged once and a hearth downgrade does not undo a completed stage.
- Check shield reduction against (stages / 4) * (completed glades / total). At full completion, add another hostility source and verify hostility stays zero.
- Buy each shop category twice, verify separate increasing prices and real choices. When all blueprints are unlocked, buying another should cost nothing. Outpost cornerstone reroll/extend controls should be disabled.
- Buy two routes, standing and offer upgrades. Reach the new standing level, save and reload, and open the trade UI.
- Send an expedition; pause, speed up and save/reload during it. Confirm one negative mystery is removed and one positive is added after five game minutes, including their actual effects.
- Test early departure and full-cap departure on separate test settlements. Compare fragment, reserve-point, XP/resource and cycle-year changes with the preview. Disable extra rewards and verify zero additional payout. Repeated departures must not duplicate rewards.
- Check coexistence with Stronger Service Buildings after the isolated checks pass.

## Known validation limits

Compilation and core rule tests do not validate Unity UI, Harmony startup, prefab cloning, native save loading or metagame transactions. None have yet been exercised in a running game for this build. Save files span native game data and API sidecars; departure is not a crash-atomic transaction across those files. Test on disposable saves. If an action fails, preserve LogOutput.log before restarting.

Custom settlements have no metagame payout. Tutorials, sealed biomes and Queen's Hand do not launch postgame. Version 1.0.0 includes original Citadel Outpost art.

UI regression checks: start a fresh settlement and verify the Outpost stays unavailable even after an unlock-all command. At victory verify POSTGAME SETTLEMENT and the short ENTERING POSTGAME notice. Hover the reputation bar after gaining gold reputation. Check all five icon tabs, and select an ordinary institution afterward. Older development saves lack selection ledgers for previously awarded milestones; test diamond removal on newly awarded rewards.

Latest regression checks: entry notice must show ENTER POSTGAME and CANCEL. Inspect wildcard/legendary gold, ordinary cornerstone purple and Stormforged red diamonds. Reopen the Outpost repeatedly, switch to an ordinary institution, then return. Roll fresh shop choices and check for published names/descriptions. At full gold reputation, verify the native-styled completion screen shows each additional reward; KEEP PLAYING must resume, and BACK TO WORLD MAP must pay only once. Existing already-generated placeholder choices are not replaced by the new pool filter.


Forest-page checks: hover all four named stage boxes, inspect completed/selected states, choose both pack alternatives using the native wheel, select an exact fuel/food, and restore mixed stocks with right-click. Save/reload choices. Verify insufficient selected stock disables delivery even when another unselected good is abundant; verify delivery consumes only selected stock, and completed stages cannot charge twice. Reward diamonds now use neutral geometry, not the blue-tinted vanilla sprite: confirm red/purple/gold visually.

Latest UI checks: fixed delivery goods use centered square frames; selectable goods use the native circular-arrow frame. The panel frame must meet the right screen edge after its opening animation, including after changing UI scale. Verify normal institution positioning after leaving the Outpost. Before four forest-calming rites, Expeditions shows only the locked card; afterward it shows supply icons, timer and dispatch. Rewards uses clickable priced cards, with a divider between Relics and Blueprints. Check prices and hover descriptions after purchases.


Whole-panel polish checks: inspect native-style centered section headers, adaptive page heights and right-edge docking on every tab. Forest calming and expeditions have progress strips; missing fixed supplies show red counts. Expedition dispatch disables for insufficient supplies or no eligible mysteries. Trade cards show price, purchased counts in hover details and completion checkmarks. Departure shows fragment/embarkation/XP/resource icons and gold-reputation progress before confirming departure. Test at the configured UI scale; no in-game visual validation has been performed by the agent.


Panel-position regression: custom per-frame docking has been removed. The native panel owns horizontal positioning and its slide animation. Open the Outpost, wait several seconds, change every tab, close/reopen it and switch to an ordinary service building. Verify the panel does not drift offscreen; repeat at a different UI scale. Core checks do not validate this animation visually.


Indicator regression checks: repeatedly click Forest at zero calming and verify no transient green fill. Check choice goods are circularly clipped with two visible arrowheads and no square frame; verify native goods wheel still selects alternatives. No Mixed/Selected caption should remain. Relic borders: common green, rare purple, epic gold. Check trade and shop icons turn grayscale without funds and restore color when affordable. Standing now uses Icon_UI_OrderStanding.



## Lumberjack Hut

- Buy Experimental choices until Lumberjack Hut appears; choose it and construct it.
- Check cyan accents and biome-appropriate decorative trees. Rotate/move the hut and confirm the trees move with it.
- Staff it on land with no nearby real trees. Workers should enter the hut, produce wood and biome-tree bonus goods, and haul output normally. Real trees and glade fog must remain unchanged.
- Toggle **Cut Tree** off/on; new jobs should stop/resume. Check breaks, sleeping, reassignment, and demolition for stranded/hidden villagers.
- Compare wood yield, secondary resources, speed, capacity, specialization, hostility, and applicable camp upgrades with a normal Woodcutters' Camp. Check live acquisition/removal of camp-specific bonuses and the Stronger Service Buildings Forum bonus.
- Check tree-cutting cornerstone progress after the biome tree's full number of charges, not once per bonus-resource roll. Test a large woodcutter automaton if available.
- Save/reload with a worker inside and with goods waiting for delivery; production and tree-cutting perk progress should continue without duplicate rewards.
- Reopen an ordinary camp afterward: tree-marking controls and normal world-tree work should remain intact.

- Lumberjack Hut tree cycles must not add tree-cutting hostility (including on reload). Staffing still adds normal woodcutter hostility; tree-cutting cornerstone progress still advances.


## Expanded Lumberjack grove and tree selector

- Already built compact huts remain compact; an owned Hut blueprint automatically becomes the expanded version. Build a new Hut in open space to test the grove.
- Radius must equal the normal camp's maxDistance minus 3; tree tiles must be impassable. Verify the one-tile corridor stays clear through all four rotations and mirroring, accepts a path, and lets workers/builders/haulers enter.
- Placement must reject existing buildings, real trees, and blocked or water-covered exit corridors. Move/demolish the hut and check its old tree tiles become walkable again.
- Check the full-width Cut Tree row, production timer, checkbox, tree selector, and output chance icons; reopen an ordinary camp afterward.
- On a biome with multiple trees, click the tree selector. New jobs must use that tree's exact native main/secondary outputs and chances; active jobs retain their existing tree. Save/reload and verify the choice persists.
- Native Camp.FinishProduction/StoreProducedGoods remains responsible for rolls, amounts, crit multiplier, and yield modifiers. Do not add independent bonus-resource rolls in the custom job.


## Lumberjack alignment regression

- Build a grove with normal construction, not only instant-build mode. The wagon should rise in the central clearing and remain there when construction finishes.
- Check a completed grove after save/reload and in each rotation: wagon, entrance, and clearing must stay aligned.
- Open the Hut panel at the usual UI scale. Cut Tree, its checkbox, timer, tree name, and each output should be separately readable across the native panel width.
- Switch to an ordinary camp and back; the normal camp must retain its original controls.

### Experimental geysers
- Roll and select each Drizzle, Clearance, and Storm Geyser blueprint. Each unlock should leave the Experimental pool.
- Place on clear ground: verify the full geyser footprint blocks overlapping construction, costs exactly 15 Tools, and completes in 30 seconds at base construction speed.
- Build a normal Geyser Pump on each completed geyser; verify its water type and production.
- Save/reload both an unfinished construction site and a completed geyser with a pump; verify persistence without duplicate geysers or extra tool charges.

### Deep Mine
- Unlock from the Experimental pool and place on clear ground without ore. Confirm violet accents and normal mine construction cost.
- Assign miners; switch each available resource with the circular arrow. Current jobs should finish their previous recipe; new jobs use the selection. Check primary and secondary output against the normal mine.
- Visit production, statistics, and upgrades, then a regular mine: ensure resource selector and Unlimited label remain exclusive to the Deep Mine.
- Test both upgrade levels: deposit expansions must grant a Mining Automaton in a worker slot; speed and cart alternatives keep their native effects and costs. Check a staffed mine as well as an empty one.
- Save/reload during production with an automaton and a nondefault resource selected. Verify selection, active production, upgrades, and automatons persist.
- Confirm no depleted-ore alert and no consumption or deletion of real ore beneath the Deep Mine when upgrading/demolishing it.

## Renewable gathering camps

- Roll the three new Experimental blueprints and check a 6x4 placement, five nodes, front-center hut, entrance access, and rotation.
- Staff each camp; check deliveries and primary/secondary goods. Switch nodes mid-job: the existing job should finish its original resource.
- Switch production/stats tabs and reopen the panel; native recipe controls should remain hidden only for these camps.
- Compare gathering output with Clan Hall unstaffed/staffed; check bonuses acquired before and after construction.
- Save/reload while workers gather and carry goods; confirm selection, decorations, storage, and production persist.
- In Marshlands, verify gigantic options. In a fishing biome, verify lake resource options and unbaited yield.

## Postgame orders

- Open Orders in postgame; switch between **Postgame orders** and **Vanilla orders**. Verify vanilla selections and rewards are unchanged and all five postgame slots fit.
- At 30 seconds, accept the single Outpost order. An already completed Outpost counts. At one and two postgame years, verify two medium and two hard slots unlock. Alternatively run `postgame.unlockOrders`.
- Each medium/hard slot offers two choices. Pick one, leave the screen, save/reload, and verify the selected objective and progress remain.
- Break a timed condition before its 60/300 seconds finish: progress must reset. Once fully earned, it stays claimable.
- Verify pack delivery requires both 50 luxury packs and 100 trade packs, consumes each once, and cannot be claimed twice.
- Trade and buy before accepting an order, then after: only transactions after acceptance should count. Merchant sales and collected trade routes both count; Outpost trade upgrades do not count as blueprint/relic purchases.
- Test 2,000 food (not sufficient), 2,001 food (sufficient), 100 hostility (not sufficient), and 99 hostility (sufficient).
- Check reward tooltips and claim each tier. Verify amber, tools, queued blueprint/relic choices, and reputation match README. If no choice remains, the choice is replaced with that tier's amber amount.

### Revised order presentation
- With Orders closed and the postgame page previously selected, unlock the next orders. The Orders button must light up and stay lit until viewed; opening Orders should show the postgame page.
- The switch belongs immediately below the Orders tab. Switching explicitly to vanilla must stay there until the screen is reopened with new postgame orders waiting.
- The first order must display one selectable card in Choose an Order, then grant 75 amber, 25 tools, a normal blueprint choice and 1 reputation.
- Verify every other order shows its distinct supply rewards and 1 reputation. Check percentage and standing objective icons/counters, and confirm already completed orders stay completed after reload.