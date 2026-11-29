using Assets.Scripts;
using Assets.Scripts.Localization2;
using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Clothing;
using Assets.Scripts.Objects.Items;
using HarmonyLib;
using Objects.Items;
using System;
using UnityEngine;

namespace BACKPACK.patch
{
    /// <summary>
    /// Rules:
    ///  0. Crates are chests: they hold anything (boxes, packs, backpacks, belts, uniforms), and a crate
    ///     slot (lander, rover, crate mount) holds a crate even when full. The rules below do not apply to them.
    ///  1. Storage cannot be placed inside other storage (no infinite inventory):
    ///       - "hard" storage (backpacks, belts, uniforms) never goes inside storage;
    ///       - boxes and crates (CardboardBox, CardboardBoxLarge, crates: all manufacturable) may go
    ///         inside storage only when empty;
    ///       - packs (disposable start-kit boxes nothing can manufacture, they vanish when unpacked)
    ///         may go inside any storage, with contents (docs/audit/pack-producibility.md);
    ///       - other items with free-form slots (suits, body armor, composter, portal...)
    ///         may go inside storage unless they currently hold storage-like contents.
    ///  2. Backpacks and jetpacks get one slot reserved for a belt, so the player can carry
    ///     one belt on the body and one inside the pack. Mining backpacks (Ore-only slots)
    ///     do not get one.
    /// Data behind these rules: docs/audit/game-storage-audit.md
    /// </summary>
    [HarmonyPatch]
    class BackpackPatch
    {
        static readonly Assets.Scripts.Localization2.GameString eMsgStorageNotSupported =
            Assets.Scripts.Localization2.GameString.Create(new string[]
            {
                "sogsstoragensupport",
                "Storage cannot be placed inside other storage"
            });

        static readonly Assets.Scripts.Localization2.GameString eMsgEmptyFirst =
            Assets.Scripts.Localization2.GameString.Create(new string[]
            {
                "sogsstorageemptyfirst",
                "Empty it first: storage with contents cannot be placed inside other storage"
            });

        // ------------------------------------------------------------------------------------
        // Starting gear / spawn data: send belts to the reserved belt slot
        // ------------------------------------------------------------------------------------
        [HarmonyPatch(typeof(DynamicSpawnData), "GetSlotIn")]
        [HarmonyPostfix]
        private static void SpawnSlotPatch(ref DynamicSpawnData __instance, Thing parent, ref Slot __result)
        {
            try
            {
                if (!(parent is Backpack || parent is Jetpack) || StaticAttributes.BeltPosition != 0)
                {
                    return;
                }

                int lastIndex = parent.Slots.Count - 1;
                if (lastIndex < 0)
                {
                    return;
                }

                if (BackpackPlugin.IsDebug)
                {
                    BackpackPlugin.Log("GetSlotIn: parent=" + parent.PrefabName
                        + " prefab=" + __instance.PrefabId
                        + " slotIndex=" + __instance.SlotIndex
                        + " slotClass=" + __instance.SlotClass, BackpackPlugin.Logs.DEBUG);
                }

                // Spawn data that targets the last slot: take the last free slot that accepts its class.
                if (__instance.SlotIndex == lastIndex)
                {
                    for (int i = 0; i < parent.Slots.Count; i++)
                    {
                        Slot candidate = parent.Slots[i];
                        if (candidate.Get() == null
                            && (candidate.Type == __instance.SlotClass || candidate.Type == Slot.Class.None))
                        {
                            __result = parent.GetSlot(i);
                        }
                    }
                }

                // Prefer a free slot of the right class (this is where belts find the reserved slot).
                if (__instance.SlotClass != Slot.Class.None)
                {
                    Slot slot = parent.GetNextFreeSlot(__instance.SlotClass);
                    if (slot != null)
                    {
                        __result = slot;
                        return;
                    }
                }
                else
                {
                    DynamicThing prefab = Prefab.Find(__instance.PrefabId) as DynamicThing;
                    if (prefab != null)
                    {
                        Slot slot = parent.GetNextFreeSlot(prefab.SlotType);
                        if (slot != null)
                        {
                            __result = slot;
                            return;
                        }
                    }
                }

                // No free belt slot found: fall back to the last slot.
                if (__instance.SlotClass == Slot.Class.Belt && __instance.SlotIndex != lastIndex)
                {
                    __result = parent.GetSlot(lastIndex);
                }
            }
            catch (Exception e)
            {
                BackpackPlugin.Log("SpawnSlotPatch failed: " + e, BackpackPlugin.Logs.ERROR);
            }
        }

        // ------------------------------------------------------------------------------------
        // No storage inside storage
        // ------------------------------------------------------------------------------------
        private enum Verdict
        {
            Allow,
            Block,
            BlockEmptyFirst,
        }

        /// <summary>
        /// Vanilla refuses any box inside any box (CardboardBox.CanEnterCarboardBox, "CantNestBoxes") before
        /// Thing.CanEnter runs. Lift that refusal for packs: they cannot be manufactured and vanish when unpacked.
        /// </summary>
        [HarmonyPatch(typeof(CardboardBox), "CanEnterCarboardBox")]
        [HarmonyPostfix]
        private static void CanEnterBoxPatch(CardboardBox __instance, Slot destinationSlot, ref CanEnterResult __result)
        {
            try
            {
                if (__result.Result || destinationSlot == null)
                {
                    return;
                }

                if (IsPack(__instance) && IsStorageSlot(destinationSlot))
                {
                    __result = CanEnterResult.Succeed;
                }
            }
            catch (Exception e)
            {
                BackpackPlugin.Log("CanEnterBoxPatch failed: " + e, BackpackPlugin.Logs.ERROR);
            }
        }

        /// <summary>A pack: disposable box that nothing can manufacture, so it may go inside any storage.</summary>
        private static bool IsPack(Thing item)
        {
            return StaticAttributes.AllowPacks
                && item is CardboardBox
                && StaticAttributes.IsPack(item.PrefabName);
        }

        [HarmonyPatch(typeof(Thing), "CanEnter")]
        [HarmonyPostfix]
        private static void CanEnterPatch(Thing __instance, Slot destinationSlot, ref CanEnterResult __result)
        {
            try
            {
                if (destinationSlot == null)
                {
                    return;
                }

                Verdict verdict = Evaluate(__instance, destinationSlot);
                if (verdict == Verdict.Allow)
                {
                    return;
                }

                if (BackpackPlugin.IsDebug)
                {
                    BackpackPlugin.Log("CanEnter: " + verdict + " " + __instance.GetType().Name
                        + " (" + __instance.PrefabName + ") into "
                        + destinationSlot.Parent.GetType().Name + " slot " + destinationSlot.Type, BackpackPlugin.Logs.DEBUG);
                }

                __result = CanEnterResult.Fail(verdict == Verdict.BlockEmptyFirst
                    ? eMsgEmptyFirst
                    : eMsgStorageNotSupported);
            }
            catch (Exception e)
            {
                // Never break the inventory because of this mod: on error, keep the game's answer.
                BackpackPlugin.Log("CanEnterPatch failed: " + e, BackpackPlugin.Logs.ERROR);
            }
        }

        private enum Kind
        {
            None,   // not storage
            Hard,   // backpacks, belts, uniforms: never inside storage
            Pack,   // boxes and crates: inside storage only when empty
            Soft,   // suits, armor, composter...: inside storage unless holding storage-like contents
        }

        private static Verdict Evaluate(Thing item, Slot destinationSlot)
        {
            DynamicThing moved = item as DynamicThing;
            DynamicThing container = destinationSlot.Parent as DynamicThing;
            if (moved == null || container == null)
            {
                return Verdict.Allow;
            }

            // The player's own body (worn or held items) is vanilla behavior.
            if (container is Entity)
            {
                return Verdict.Allow;
            }

            if (StaticAttributes.IsAllowListed(moved.PrefabName))
            {
                return Verdict.Allow;
            }

            // A crate is a chest: a big open space, like a wardrobe. Anything may go inside it: boxes and
            // packs with contents, backpacks, belts, uniforms. Another crate is the one exception, so a
            // crate cannot be chained inside a crate (it keeps the empty-only rule below).
            if (container is Assets.Scripts.Objects.Container && !(moved is Assets.Scripts.Objects.Container))
            {
                return Verdict.Allow;
            }

            // Crate slots (landers, rovers, crate mounts) exist to hold crates: a full crate belongs there.
            if (destinationSlot.Type == Slot.Class.Crate)
            {
                return Verdict.Allow;
            }

            // Reserved belt slot of a backpack or jetpack: this is the whole point, belts are welcome.
            if ((container is Backpack || container is Jetpack)
                && destinationSlot.Type == Slot.Class.Belt
                && moved.SlotType == Slot.Class.Belt)
            {
                return Verdict.Allow;
            }

            // Back slot of a suit: vanilla lets a backpack go there. Only refuse when the suit
            // itself is stored inside another container (that would close a nesting loop).
            if (container is SuitBase && destinationSlot.Type == Slot.Class.Back)
            {
                return (Classify(moved) != Kind.None && IsStored(container)) ? Verdict.Block : Verdict.Allow;
            }

            // Everything below only concerns free-form storage slots.
            if (!IsStorageSlot(destinationSlot))
            {
                return Verdict.Allow;
            }

            switch (Classify(moved))
            {
                case Kind.Hard:
                    return Verdict.Block;

                case Kind.Pack:
                    if (moved is InsulatedCanisterPackage || IsPack(moved))
                    {
                        return Verdict.Allow;
                    }
                    return (StaticAttributes.AllowEmptyBoxes && !moved.HasOccupiedSlot)
                        ? Verdict.Allow
                        : Verdict.BlockEmptyFirst;

                case Kind.Soft:
                    return HoldsStorageContents(moved) ? Verdict.BlockEmptyFirst : Verdict.Allow;

                default:
                    return Verdict.Allow;
            }
        }

        /// <summary>A slot that can hold any kind of item (no specific-prefab restriction).</summary>
        private static bool IsStorageSlot(Slot slot)
        {
            if (slot.SpecificTypePrefabHashes != null && slot.SpecificTypePrefabHashes.Length > 0)
            {
                return false;
            }

            switch (slot.Type)
            {
                case Slot.Class.None:
                case Slot.Class.Back:
                case Slot.Class.Belt:
                case Slot.Class.Uniform:
                case Slot.Class.Crate:
                    return true;
                default:
                    return false;
            }
        }

        private static Kind Classify(DynamicThing thing)
        {
            if (thing is Entity)
            {
                return Kind.None;
            }

            switch (thing.SlotType)
            {
                case Slot.Class.Back:
                case Slot.Class.Belt:
                case Slot.Class.Uniform:
                    return Kind.Hard;
                case Slot.Class.Crate:
                    return Kind.Pack;
            }

            if (thing is CardboardBox || thing is Assets.Scripts.Objects.Container)
            {
                return Kind.Pack;
            }

            // Any other item with at least one free-form storage slot (suits with a back slot,
            // body armor, portable composter, portal...).
            for (int i = 0; i < thing.Slots.Count; i++)
            {
                if (IsStorageSlot(thing.Slots[i]))
                {
                    return Kind.Soft;
                }
            }

            return Kind.None;
        }

        private static bool HoldsStorageContents(DynamicThing thing)
        {
            for (int i = 0; i < thing.Slots.Count; i++)
            {
                Slot slot = thing.Slots[i];
                if (IsStorageSlot(slot) && slot.Get() != null)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True when the thing sits inside another item (not on the player's body).</summary>
        private static bool IsStored(DynamicThing thing)
        {
            Slot parentSlot = thing.ParentSlot;
            if (parentSlot == null)
            {
                return false;
            }
            DynamicThing parent = parentSlot.Parent as DynamicThing;
            return parent != null && !(parent is Entity);
        }

        // ------------------------------------------------------------------------------------
        // Reserved belt slot
        // ------------------------------------------------------------------------------------
        [HarmonyPatch(typeof(Thing), "Awake")]
        [HarmonyPrefix]
        private static void ReserveBeltSlotPatch(Thing __instance)
        {
            try
            {
                // Backpack and Jetpack only: mining backpacks (class MiningBelt, Ore-only slots)
                // intentionally get no belt slot.
                if (!(__instance is Backpack || __instance is Jetpack))
                {
                    return;
                }

                int count = __instance.Slots.Count;
                if (count == 0)
                {
                    return;
                }

                int position = StaticAttributes.BeltPosition;
                int index = (position >= 1 && position <= count) ? position - 1 : count - 1;

                Slot slot = __instance.Slots[index];
                slot.StringKey = "Belt";
                slot.StringHash = Animator.StringToHash(slot.StringKey);
                slot.Type = Slot.Class.Belt;

                if (BackpackPlugin.IsDebug)
                {
                    BackpackPlugin.Log("Reserved belt slot " + (index + 1) + "/" + count
                        + " on " + __instance.PrefabName, BackpackPlugin.Logs.DEBUG);
                }
            }
            catch (Exception e)
            {
                BackpackPlugin.Log("ReserveBeltSlotPatch failed: " + e, BackpackPlugin.Logs.ERROR);
            }
        }
    }
}
