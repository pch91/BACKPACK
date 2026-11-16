# Game storage audit

- Game: Stationeers 0.2.6429.27802 (Unity 2022.3.62f3)
- Method: prefab data read **offline** from `resources.assets` + `sharedassets0/1/2.assets` with AssetsTools.NET (copies of the files; game untouched), plus the decompiled `Assembly-CSharp.dll`.
- Raw data: [prefab-slots-raw.txt](prefab-slots-raw.txt). Format: `DYN|STR` (DYN = has `SlotType`, i.e. a carriable DynamicThing) `| class | prefab | SlotType | slot count | slots with specific-prefab restriction | per-slot Slot.Class | asset file`.
- Totals: 296 prefabs with slots, 134 DynamicThings, 162 structures/others (structures are not relevant for nesting).
- NOT verified: anything that needs the running game (whether a given item is actually accepted by a `None` slot, `CanPickup` of crates).

## Current mod rules (BackpackPatch.IsForbidden)
Block when item `SlotType`/container `SlotType` is: Back into Back/Belt/Uniform/CardboardBox; Belt into Belt/Uniform or into a Back container's non-belt slot; Uniform into Uniform; CardboardBox (not InsulatedCanisterPackage) into Back/Belt/Uniform/CardboardBox.
Reserved belt slot: `Backpack` and `Jetpack` instances only (last slot by default).

## Containers and coverage

| Prefab(s) | Class | SlotType | Slots | Covered? |
|---|---|---|---|---|
| ItemHardBackpack | Backpack | Back | 20 x None | yes (Back) |
| ItemJetpackBasic, ItemSpacepack | Jetpack | Back | 10 (slot0 GasCanister, 9 None) | yes |
| ItemHardJetpack, ItemDebugJetpack | Jetpack | Back | 15 (slot0 GasCanister, 14 None) | yes |
| ItemJetpackTurbine | JetpackElectric | Back | 10 (slot0 Battery, 9 None) | yes |
| ItemMiningBackPack / ItemHardMiningBackPack | MiningBelt | Back | 24 / 28 x Ore | yes (Back). **No belt slot reserved**: class is MiningBelt, not Backpack, and all slots are Ore-only |
| ItemToolBelt, ItemEmergencyToolBelt | ToolBelt | Belt | 8 x Tool | yes (Belt) |
| ItemMkIIToolbelt | ToolBeltMk2 | Belt | 10 Tool + 2 None | yes |
| ItemSurvivalBelt | SurvivalToolbelt | Belt | 12 (2 None) | yes |
| ItemMiningBelt / ItemMiningBeltMKII | MiningBelt(Mk2) | Belt | Tool + Ore | yes |
| ItemCableToolBelt | CableToolBelt | Belt | 2 Tool + 6 None (6 restricted by prefab hash) | yes |
| All Uniform prefabs (ItemClothingBagOveralls_*, UniformMarine, ...) | Uniform | Uniform | 4-5 (2 None, AccessCard, CreditCard) | yes (Uniform) |
| CardboardBox, CardboardBoxLarge, ItemEmergencySuppliesBox, DisposableCardboardBox variants (ItemCerealBarBox/Bag, ItemMiningPackage, ItemPortablesPackage, ItemResidentialPackage, ItemWaterBottleBag/Package) | CardboardBox family | None | 6 or 10 x None | yes (`is CardboardBox`) |
| ItemInsulatedCanisterPackage | InsulatedCanisterPackage | None | 1 x None | exempt by design |
| **ItemSuitHard, ItemSuitNormal, ItemSuitSpace, ItemSuitInsulated, ItemSuitEmergency, ItemSuitAdvancedAC, ItemSuitHARM** | HardSuit / NormalSuit / SpaceSuit / InsulatedSuit / EmergencySuit / AdvancedACSuit / HARMSuit | **Suit** | 9-11, **last slot is `Back`** | **GAP** |
| ItemHardSuit | AdvancedSuit | Suit | 8, no Back slot | n/a (cannot hold a backpack) |
| ItemEvaSuit, ItemEmergencyEvaSuit, ItemIcarusSuit | Suit | Suit | 6, no Back slot | n/a |
| **ItemMarineBodyArmor** | BodyArmor | Suit | 3 AutoInjector + **3 x None** | **GAP** (can hold anything in the None slots) |
| **PortableComposter** | DynamicComposter | None | 2 x None, Battery, LiquidCanister | **GAP** (2 None slots) |
| **DynamicPortal** | PortablePortal | None | Battery + 1 x None | **GAP** (1 None slot) |
| DynamicGasTankAdvanced, DynamicGasCanisterEmpty | DynamicGasCanister | Portables | 1 x None | probably internal gas slot, verify |
| ItemCableGun | CableGun | Tool | Battery + None (restricted by hash) | fine (restricted) |
| ItemCableCoil | MultiMergeConstructor | Tool | 1 x None | verify |
| **CrateMkII, DynamicCrate, DynamicPayloadDeliveryContainer** | Container | **Crate** | 10 x None | **GAP if they can enter a slot**: class is DraggableThing; `Thing.CanEnter` requires `CanPickup`, not verified |
| ItemBurgerBox, ItemEggCarton | FoodContainer | None | 1 (restricted) / 6 x Egg | fine (typed slots) |
| Tablets, tools, drills, lamps, canisters, helmets | various | Tool/Helmet/Portables/... | Battery, GasCanister, Tool, Ore... | fine: typed slots cannot hold backpacks or belts |
| Lander, LanderCapsuleSmall, Rover_MkI, Shuttle, Robot | various | None | Crate/Entity/None slots | not carriable, ignore |
| Character (Human) | Human | Entity | 11 (Helmet, Suit, Back, Uniform, Belt, ...) | the player, ignore |

## Confirmed by data
1. **Suit loophole (high):** 7 suits have a `Back` slot with no prefab restriction in the asset (code restricts via `SuitBase.IsAllowedBackpackPrefab`). A suit has `SlotType` Suit, which `IsForbidden` does not block, and a backpack has 20 `None` slots. Chain possible: backpack > suit > backpack > suit ...
2. **Marine body armor:** SlotType Suit, 3 `None` slots, not blocked.
3. **PortableComposter and DynamicPortal** have `None` slots and are not blocked.
4. **Mining backpacks** do not get the reserved belt slot (all-Ore slots), and are still blocked from nesting.

## Not confirmed (needs the game)
- Whether `None` slots accept a suit/body armor/composter/portal in practice (slot-class matching is not in `Thing.CanEnter`; check `Slot`/inventory code or test in game).
- `CanPickup` for crates.
- Whether mining backpacks should get a belt slot (design decision).

## Vanilla restrictions already present
- `CardboardBox.CanEnterCarboardBox`: a box cannot go into a box (`CantNestBoxes`).
- `Backpack.CanEnter`: into a suit's back slot only if `SuitBase.IsAllowedBackpackPrefab`.
- `Thing.CanEnter`: `CanPickup`, own hierarchy, not itself, `Slot.TakesSpecificItem(PrefabHash)`.
- `DraggableThing.CanEnter`: slot must allow dragging.
- Overriding classes: DraggableThing, WearableItem, Appliance, Backpack, CardboardBox, GasMask, InsulatedCanisterPackage.

## Recommended generic rule (recommendation only)
"A DynamicThing that has at least one slot whose Type is `None` (or `Back`/`Belt`/`Uniform`/`Crate`) cannot enter another container, except a belt into the reserved belt slot and the existing InsulatedCanisterPackage exemption." This covers suits-with-Back-slot, body armor, composter, portal and crates in one rule, plus modded containers. Typed-slot items (tools, batteries, canisters) stay unaffected so the game stays playable.

## Open questions for the user
1. Block suits in backpacks always, or only when the suit holds something?
2. Give mining backpacks a belt slot?
3. Crates: block (if they can enter at all)?
