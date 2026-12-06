> Historical design notes. Some details below have been superseded; see README.md and the implementation for current behavior.

# Expanded Postgame

## Status

Development foundation, not a playable release. Core calculations, milestone scaling and visibility, and expedition state transitions have automated tests. A native gold overlay and colored reward-marker component compiles, with hover labels and postgame-only visibility. Its Bind method still needs to be connected to the saved-state/game lifecycle adapter. The plugin currently exposes configuration only. No installation or changes to existing saves are performed by the build script.

## Confirmed behavior

- A separate BepInEx mod centered on a Citadel Outpost, available after normal victory.
- Keep the completed blue reputation bar; overlay a gold postgame bar with the same capacity as the original victory target (18 on P20).
- Allow moving on early with proportional extra rewards; full progress offers a completion screen and full capped rewards.
- Additional rewards can be disabled in Options > Mods > Expanded Postgame.
- Added cycle time is min(postgame years * configured percentage, configured cap). Defaults: 25%, 3 years. Percentage range: 0-100. Normal victory time is not reduced.
- Four permanent shield stages, completable in any order. Each supplies one quarter of the potential hostility reduction.
  1. Resolve all forbidden glades.
  2. Have three hearths at their maximum upgrade level.
  3. Deliver 30 packs each of building materials, crops, provisions, plus a choice of 30 trade goods or 15 luxury goods packs.
  4. Deliver 100 non-wood fuel, 200 complex food, and 30 tools.
- Actual reduction = completed stages / 4 * completed dangerous-or-forbidden glades / total dangerous-or-forbidden glades on the map.
- Use unique glades, not total event counts. All relevant events in a glade must be resolved. Include undiscovered glades in the denominator. Retroactively recognize already completed glades and hearth requirements.
- At four stages and all glades completed, final hostility is zero even when new positive sources arise.
- All four stages unlock expeditions; full map clearance is not required. Each expedition replaces one negative forest mystery with one random positive mystery. Duration: five in-game minutes. One active expedition at a time.
- Shop: common/rare/epic perk rolls at 25/50/100 amber; +10% of base per prior purchase, capped at twice base. Blueprint roll: 50, same escalation. Wildcard: 150, +50% of base per prior purchase, capped at 300.
- Two extra simultaneous trade routes: 100 then 300 amber. One extra standing level: 100 amber. One extra trade offer: 100 amber.

## Accepted defaults from December 2 discussion

- Maximum extra settlement rewards: +50% normal Citadel XP and each normal Citadel resource reward, 5 seal fragments, 2 reserve embarkation points.
- Round partial integer payouts down, grant only once at departure, and do not retrospectively multiply resources found during play or previously awarded postgame resources.
- Rewards option disables extra metagame payouts, not the Outpost, postgame reputation, or in-settlement milestone rewards.
- Expedition price: 50 amber, 20 packs of provisions, 10 tools; fixed price per expedition.
- Reputation milestones: 1 blueprint choice; 2 wildcard; 3 Stormforged choice; 4 blueprint choice; 5 standard annual cornerstone choice; 6 legendary cornerstone choice; 8 blueprint choice; 10 standard annual cornerstone choice; 13 legendary cornerstone choice. No choices at 16 or 18; completing the bar awards the extra metagame payout.
- Annual-choice rewards mean the normal New Year cornerstone UI, not a glade-event reward. The normal annual purple tier maps to Epic in the game's enum; confirm this mapping against the loaded reward tables when integrating. Do not silently map the shop's explicitly named Rare tier to Epic.
- Scale milestones relative to the actual reputation cap, rounding upward and advancing to the next unused integer threshold. Retain all nine rewards, never add a completion choice. At cap 12: 1,2,3,4,5,6,7,8,9. At cap 14: 1,2,3,4,5,6,7,8,11. Tiny custom caps group rewards with distinct claim IDs.
- Colored native HUD markers and the gold overlay only exist visibly after postgame starts; hide on departure or leaving the settlement. Blueprint: blue; wildcard: teal; regular cornerstone: purple; legendary: gold; Stormforged: orange. Hover labels state the threshold and reward, so color is not the only identifier.
- Shop purchase counters are separate for each category. Round fractional amber prices upward (25, 28, 30, 33...). Only successful purchases advance a counter.
- Deliveries can mix eligible goods within the fuel and complex-food categories. They consume inventory and never use historical production as a substitute for delivery.
- Existing completed conditions are recognized retroactively; delivery stages still require an explicit contribution. A completed stage stays completed if hearths are later downgraded.
- For maps with zero qualifying glades, the cleared fraction is 100%; the other stages still have to be completed.

## Integration findings from installed game/API source

- ReputationService refuses gains after hasWon. Preserve the normal victory state; intercept subsequent gains into a separate saved reputation value instead of resetting the base game.
- GameResultPopup's progression panel grants normal XP/resources before continuing. CycleStateGameUpdater also advances the cycle and grants ordinary fragments on the first victory event. Do not trigger that event again for postgame completion.
- Extra cycle time must be added only at departure, not by changing CalendarService.Year or replaying normal victory. World cycle years are integers; retain fractional extra time in cycle-scoped mod state and debit whole years so fractional costs cannot be evaded by changing settlements.
- ATS API 3.7 provides per-settlement and per-cycle mod save storage and exposes BepInEx settings in the native Mods options tab.
- GameStats.relicsResolved contains model IDs and times but no coordinates. Exact retrospective glade accounting needs generated glade relic positions plus surviving relic investigation states; repeated event models cannot simply be matched by count.
- Hostility source points and the current level's remainder are distinct. Apply the shield to the aggregated source total, then reconcile the native level and UI. Never repeatedly multiply the already-reduced value.
- Trade standing levels are backed by a global configuration array. Clone settlement-specific data and extend all dependent lookups; do not increase the saved index beyond the native table length without providing the extra level.
- Mystery replacement must deactivate and remove the original processors and update the native hostility effect cache, not just hide an icon. Exclude unavailable, scripted, or incompatible positive mysteries. If no eligible replacement exists, disable the action without spending goods.

## Implementation gates and verification

1. Register the Outpost using a stable custom building ID and an existing visual prefab; no existing building is renamed or replaced. Unlock it at victory and restore it before loading saves that contain it.
2. Attach settlement-scoped state, capture first victory baselines, and route post-victory reputation without duplicate ordinary rewards.
3. Add native building-panel actions, delivery controls, progress, shop choices, and the gold HUD bar.
4. Connect map accounting, permanent stages, hostility reconciliation, and timed mystery replacement.
5. Connect choices, market payments, finite trade upgrades, and the sparse milestone ledger. Purchases and reward claims must survive save/reload without rerolls or duplicate claims.
6. Connect departure payout and fractional cycle debit. Guard double-click, reload, profile switching, custom games, and seal/Queen's Hand endings.
7. Build and inspect logs without launching or controlling the user's game. User performs visual testing in a separate test profile.

Manual test matrix must cover normal victory/continue/move on, partial and full postgame reputation, saving during an expedition, exiting without moving on, full shield with future hostility increases, pre-victory glade completions, trade upgrades, empty reward pools, game profiles, and coexistence with Stronger Service Buildings.

## Development integration status

The game adapter, Outpost panel, native HUD, stages, shop, trade upgrades, expeditions and departure path are implemented in 0.1.0. Compilation and core checks pass; runtime verification remains in TESTING.md. Custom cornerstone choices disable native annual-table reroll/extension. The original map relic dictionary is retained by the game, so clearance uses discovered glades and surviving relic investigation states, not dictionary removal.
