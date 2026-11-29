# Pack producibility

- Game: Stationeers 0.2.6429.27802. Method: decompiled `Assembly-CSharp.dll` (ilspycmd, ~3600 files) + every XML under `StreamingAssets` (`Data/`, `Worlds/`) + the user's own mods' `GameData`.
- Question: can a player get a pack without a start kit? "Pack" = disposable box (`DisposableCardboardBox`, `EmergencySuppliesBox`): unpack-only, destroyed when emptied (`DisposableCardboardBox.DestroyIfEmpty`).

## Result

| Prefab | Class | Producible? | Evidence |
|---|---|---|---|
| CardboardBox | CardboardBox | **yes** | `Data/autolathe.xml`: 2 Silicon. Traders also sell goods inside it (`Data/tradeables.xml`) |
| CardboardBoxLarge | CardboardBox | **yes** | `Data/autolathe.xml`: 4 Silicon, TierTwo. Game code also creates one: `Human.MovePlayerStuffToBox` (`Human.cs:3225`, hash of "CardboardBoxLarge", the "player belongings" box) |
| ItemCerealBarBag, ItemCerealBarBox | DisposableCardboardBox | **no** | only in `Data/startconditions.xml` (+ Tutorial4 world spawn list) |
| ItemMiningPackage, ItemPortablesPackage, ItemResidentialPackage | DisposableCardboardBox | **no** | only in `Data/startconditions.xml` |
| ItemWaterBottleBag, ItemWaterBottlePackage | DisposableCardboardBox | **no** | only in `Data/startconditions.xml` (Bag also in Tutorial4 spawn list) |
| ItemInsulatedCanisterPackage | InsulatedCanisterPackage | **no** | only in `Data/startconditions.xml`; no code reference |
| ItemEmergencySuppliesBox | EmergencySuppliesBox | **no** | in no data XML at all (only `Language/`); no code reference |

No recipe XML (autolathe, electronics, packaging, pipe bender, tool/rocket manufactory, furnaces, centrifuge, recycling...), no trade, no respawn condition and no C# string/type reference creates any of the "no" rows. `Packaging.xml` only makes canned food.

## How the game can create a prefab (all call sites of `Thing.Create` / `OnServer.Create`, checked)

Data driven: `Fabricator`/`SimpleFabricatorBase` (recipe XML), `SellDataInstance`/`TradeDataHelper` (tradeables XML), `ThingSpawnData`/`WorldManager`/`SpawnPositionListData` (start conditions and world spawn XML), `XmlSaveLoad` and network messages (existing things). Hard-coded: ore, plants, organs, body bag, batteries, crate presets (`Container.cs`, no boxes in them), debris. The only box created by code is the large box above.

## Not covered

- Items pre-placed inside scenes or serialized prefabs (`level0-2`, `sharedassets*`): not scanned. Finite loot anyway.
- Admin console `thing spawn` (`ThingCommand.cs`) creates anything. Cheat, not production.
- Other people's mods: only the user's own mods were checked (their `GameData` mentions the packs only in `startconditions.xml`). Remove a name from the `Pack List` config if a mod adds a recipe or trade for it.

## Rule built on it (v0.2.0)

Vanilla: `CardboardBox.CanEnterCarboardBox` refuses any box into a box (`CantNestBoxes`) before `Thing.CanEnter` runs. `InsulatedCanisterPackage` overrides it to always succeed (precedent).

Owner's rule: the items that nothing produces and that vanish once unpacked exist only to be handed out at start, so they may go inside backpacks, belts, uniforms and boxes, with contents. What stays locked is what players can manufacture: `CardboardBox` and `CardboardBoxLarge` (and crates).

| Move | Result |
|---|---|
| pack (any contents) into backpack, belt, uniform, box, large box, crate | allowed (`CanEnterBoxPatch` lifts `CantNestBoxes` for box targets, `Evaluate` returns Allow) |
| `CardboardBox` / `CardboardBoxLarge` / crate with contents into any storage | refused, "Empty it first" (unchanged) |
| empty `CardboardBox` / `CardboardBoxLarge` | allowed as before (`Allow Empty Boxes And Crates`) |

Config (section "2 - Storage rules"): `Allow Packs` (default true), `Pack List` (the 9 prefabs above).

Why it cannot become infinite storage: the number of packs is fixed by the start kit and each one is destroyed when emptied (`DestroyIfEmpty`). A pack has no way to hold a backpack, belt or uniform (hard storage stays blocked) nor a manufacturable box with contents. Pack into pack is allowed too (still finite).

Side effect to know: a manufacturable box that holds a pack counts as "with contents", so it cannot go into a backpack.
Not tested in game: hooks resolve against the real `Assembly-CSharp.dll` (parameter names, return type), the mod compiles, nothing else.
