using Assets.Scripts.Objects;
using Assets.Scripts.Objects.Items;
using Objects.Items;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace BACKPACK.patch
{
    /// <summary>
    /// Read-only audit of every prefab that can hold items. It never changes gameplay.
    /// Enabled with the "Audit Log" config option. The output goes to the BepInEx log.
    /// </summary>
    internal static class AuditLog
    {
        private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static bool done;

        /// <summary>Hooks Prefab.OnPrefabsLoaded (found by reflection) and runs now if prefabs already exist.</summary>
        public static void Register()
        {
            try
            {
                bool hooked = false;
                Type prefabType = typeof(Prefab);
                MethodInfo handler = typeof(AuditLog).GetMethod("OnPrefabsLoaded", BindingFlags.Static | BindingFlags.NonPublic);

                EventInfo evt = prefabType.GetEvent("OnPrefabsLoaded", StaticAny);
                if (evt != null)
                {
                    evt.AddEventHandler(null, Delegate.CreateDelegate(evt.EventHandlerType, handler));
                    hooked = true;
                }
                else
                {
                    FieldInfo field = prefabType.GetField("OnPrefabsLoaded", StaticAny);
                    if (field != null && typeof(Delegate).IsAssignableFrom(field.FieldType))
                    {
                        Delegate current = field.GetValue(null) as Delegate;
                        Delegate added = Delegate.CreateDelegate(field.FieldType, handler);
                        field.SetValue(null, current == null ? added : Delegate.Combine(current, added));
                        hooked = true;
                    }
                }

                if (!hooked)
                {
                    BackpackPlugin.Log("Audit: Prefab.OnPrefabsLoaded not found, trying to run the audit right away.", BackpackPlugin.Logs.ERROR);
                }

                // The plugin may load after the prefabs: if they are already there, run now.
                if (!hooked || GetPrefabs().Count > 0)
                {
                    OnPrefabsLoaded();
                }
            }
            catch (Exception e)
            {
                BackpackPlugin.Log("Audit registration failed: " + e, BackpackPlugin.Logs.ERROR);
            }
        }

        private static List<Thing> GetPrefabs()
        {
            var result = new List<Thing>();
            object value = null;
            FieldInfo field = typeof(Prefab).GetField("AllPrefabs", StaticAny);
            if (field != null)
            {
                value = field.GetValue(null);
            }
            else
            {
                PropertyInfo prop = typeof(Prefab).GetProperty("AllPrefabs", StaticAny);
                if (prop != null)
                {
                    value = prop.GetValue(null, null);
                }
            }

            IEnumerable list = value as IEnumerable;
            if (list != null)
            {
                foreach (object o in list)
                {
                    Thing t = o as Thing;
                    if (t != null)
                    {
                        result.Add(t);
                    }
                }
            }
            return result;
        }

        private static void OnPrefabsLoaded()
        {
            try
            {
                if (done || !BackpackPlugin.AuditLogEnabled.Value)
                {
                    return;
                }

                List<Thing> prefabs = GetPrefabs();
                if (prefabs.Count == 0)
                {
                    BackpackPlugin.Log("Audit: no prefabs found (Prefab.AllPrefabs missing or empty).", BackpackPlugin.Logs.ERROR);
                    return;
                }
                done = true;

                var rows = new List<Row>();
                foreach (Thing thing in prefabs)
                {
                    DynamicThing dyn = thing as DynamicThing;
                    if (dyn == null || dyn.Slots == null || dyn.Slots.Count == 0)
                    {
                        continue;
                    }

                    var types = new StringBuilder();
                    for (int i = 0; i < dyn.Slots.Count; i++)
                    {
                        if (i > 0)
                        {
                            types.Append(", ");
                        }
                        types.Append(dyn.Slots[i] == null ? "null" : dyn.Slots[i].Type.ToString());
                    }

                    rows.Add(new Row
                    {
                        Name = dyn.PrefabName,
                        Class = dyn.GetType().Name,
                        SlotType = dyn.SlotType.ToString(),
                        Count = dyn.Slots.Count,
                        SlotTypes = types.ToString(),
                        CoveredBy = CoveredBy(dyn)
                    });
                }

                rows.Sort((a, b) =>
                {
                    int c = string.CompareOrdinal(a.Class, b.Class);
                    return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
                });

                BackpackPlugin.Log("=== BACKPACK audit: storage-capable prefabs (name | class | SlotType | slots | slot types) ===");
                foreach (Row r in rows)
                {
                    BackpackPlugin.Log(r.Name + " | " + r.Class + " | " + r.SlotType + " | " + r.Count + " | " + r.SlotTypes);
                }

                WriteSummary(rows, prefabs.Count);
            }
            catch (Exception e)
            {
                BackpackPlugin.Log("Audit failed: " + e, BackpackPlugin.Logs.ERROR);
            }
        }

        private static void WriteSummary(List<Row> rows, int prefabTotal)
        {
            var perClass = new SortedDictionary<string, int[]>(StringComparer.Ordinal); // [total, covered]
            foreach (Row r in rows)
            {
                int[] counts;
                if (!perClass.TryGetValue(r.Class, out counts))
                {
                    counts = new int[2];
                    perClass[r.Class] = counts;
                }
                counts[0]++;
                if (r.CoveredBy != null)
                {
                    counts[1]++;
                }
            }

            BackpackPlugin.Log("=== BACKPACK audit summary ===");
            BackpackPlugin.Log("Prefabs scanned: " + prefabTotal + ", storage-capable DynamicThings: " + rows.Count);
            BackpackPlugin.Log("Per class (class: prefabs, covered by current IsForbidden rules):");
            foreach (KeyValuePair<string, int[]> kv in perClass)
            {
                BackpackPlugin.Log("  " + kv.Key + ": " + kv.Value[0] + " prefabs, " + kv.Value[1] + " covered");
            }

            BackpackPlugin.Log("NOT covered by the current rules (can hold items but can still enter other containers):");
            foreach (KeyValuePair<string, int[]> kv in perClass)
            {
                if (kv.Value[1] == kv.Value[0])
                {
                    continue;
                }
                var names = new StringBuilder();
                foreach (Row r in rows)
                {
                    if (r.Class == kv.Key && r.CoveredBy == null)
                    {
                        if (names.Length > 0)
                        {
                            names.Append(", ");
                        }
                        names.Append(r.Name);
                    }
                }
                BackpackPlugin.Log("  " + kv.Key + " (" + (kv.Value[0] - kv.Value[1]) + "): " + names);
            }
            BackpackPlugin.Log("=== end of BACKPACK audit ===");
        }

        /// <summary>
        /// Mirrors BackpackPatch.IsForbidden from the item's side: returns the rule that can block this
        /// prefab from entering some container, or null if no current rule ever blocks it.
        /// </summary>
        private static string CoveredBy(DynamicThing item)
        {
            Slot.Class t = item.SlotType;
            if (t == Slot.Class.Back || t == Slot.Class.Belt || t == Slot.Class.Uniform)
            {
                return "SlotType " + t;
            }
            if (item is CardboardBox && !(item is InsulatedCanisterPackage))
            {
                return "CardboardBox";
            }
            return null;
        }

        private sealed class Row
        {
            public string Name;
            public string Class;
            public string SlotType;
            public int Count;
            public string SlotTypes;
            public string CoveredBy;
        }
    }
}
