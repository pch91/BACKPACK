using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using BACKPACK.patch;
using System;
using UnityEngine;

namespace BACKPACK
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class BackpackPlugin : BaseUnityPlugin
    {
        public static BackpackPlugin Instance;

        // Disposable boxes that no fabricator recipe, trade or game code creates (only start kits).
        private const string DefaultPacks =
            "ItemCerealBarBag,ItemCerealBarBox,ItemMiningPackage,ItemPortablesPackage," +
            "ItemResidentialPackage,ItemWaterBottleBag,ItemWaterBottlePackage," +
            "ItemInsulatedCanisterPackage,ItemEmergencySuppliesBox";

        private static ManualLogSource source;
        private static Logs currentLevel = Logs.INFO;

        // The higher the value, the more detailed. A message is written if level <= the configured level.
        public enum Logs
        {
            ERROR = 0,
            INFO = 1,
            DEBUG = 2,
        }

        public static ConfigEntry<bool> ModEnabled;
        public static ConfigEntry<bool> BackpackSystemEnabled;
        public static ConfigEntry<string> LogLevelConfig;
        public static ConfigEntry<int> BeltSlotPosition;
        public static ConfigEntry<bool> AllowEmptyBoxesConfig;
        public static ConfigEntry<bool> AllowPacksConfig;
        public static ConfigEntry<string> PackListConfig;
        public static ConfigEntry<string> AllowListConfig;
        public static ConfigEntry<bool> AuditLogEnabled;

        /// <summary>True when debug logging is on. Check it before building expensive debug strings.</summary>
        public static bool IsDebug
        {
            get { return currentLevel >= Logs.DEBUG; }
        }

        public static void Log(string line, Logs level = Logs.INFO)
        {
            if ((int)level > (int)currentLevel)
            {
                return;
            }

            if (source == null)
            {
                Debug.Log("[BACKPACK] " + line);
                return;
            }

            switch (level)
            {
                case Logs.ERROR:
                    source.LogError(line);
                    break;
                case Logs.DEBUG:
                    source.LogDebug(line);
                    break;
                default:
                    source.LogInfo(line);
                    break;
            }
        }

        private void Awake()
        {
            try
            {
                Instance = this;
                source = Logger;

                LoadConfiguration();
                Log("Starting " + PluginInfo.Name + " " + PluginInfo.Version, Logs.INFO);

                // Read-only audit of storage-capable prefabs. Does not change gameplay.
                if (AuditLogEnabled.Value)
                {
                    AuditLog.Register();
                }

                if (!ModEnabled.Value)
                {
                    Log("Mod is disabled in configuration", Logs.INFO);
                    return;
                }

                var harmony = new Harmony(PluginInfo.Guid);
                if (BackpackSystemEnabled.Value)
                {
                    Log("Loading backpack system", Logs.INFO);
                    harmony.PatchAll(typeof(BackpackPatch));
                }

                Log("Patches applied", Logs.INFO);
            }
            catch (Exception e)
            {
                Logger.LogError("Failed to load " + PluginInfo.Name + ": " + e);
            }
        }

        private void LoadConfiguration()
        {
            LogLevelConfig = Config.Bind("0 - General", "Log Level", "INFO",
                "ERROR, INFO or DEBUG.");
            ModEnabled = Config.Bind("0 - General", "Enable Mod", true,
                "Turns the whole mod on or off.");
            AuditLogEnabled = Config.Bind("0 - General", "Audit Log", false,
                "When true, writes one line per storage-capable prefab to the BepInEx log once prefabs load, " +
                "plus a summary. Does not change gameplay. Use it to find storage that is not covered by the rules.");
            BackpackSystemEnabled = Config.Bind("0 - General", "Enable Backpack System", true,
                "Turns the storage-inside-storage restrictions and the reserved belt slot on or off.");

            BeltSlotPosition = Config.Bind("1 - Backpack", "Belt Slot Position", 0,
                "Which backpack/jetpack slot is reserved for a belt (1 = first slot). " +
                "0 = the last slot. If the number is larger than the slot count, the last slot is used. " +
                "Only change this if you modify the starting gear or use mods that change it, " +
                "so that spawned belts land in the right slot.");

            AllowEmptyBoxesConfig = Config.Bind("2 - Storage rules", "Allow Empty Boxes And Crates", true,
                "Empty cardboard boxes and crates can be stored inside backpacks, belts and uniforms. " +
                "Boxes and crates with contents are refused (packs are the exception, see 'Allow Packs'). " +
                "Backpacks, belts and uniforms never go inside storage.");
            AllowPacksConfig = Config.Bind("2 - Storage rules", "Allow Packs", true,
                "Packs (the 'Pack List') can be put inside backpacks, belts, uniforms, boxes and crates even with contents. " +
                "Packs are disposable boxes that nothing in the game can manufacture and that vanish when unpacked, " +
                "so they cannot be used to build infinite storage.");
            PackListConfig = Config.Bind("2 - Storage rules", "Pack List", DefaultPacks,
                "Comma-separated PrefabNames of packs: disposable boxes with no recipe, trader or code that creates them " +
                "(verified in game 0.2.6429, see docs/audit/pack-producibility.md). " +
                "Remove a name here if a mod adds a recipe or trade for it.");
            AllowListConfig = Config.Bind("2 - Storage rules", "Allow List", "",
                "Comma-separated PrefabNames that are always allowed inside storage (compatibility escape hatch), " +
                "for example: ItemCableCoil,DynamicGasCanisterEmpty");

            Logs parsed;
            if (!Enum.TryParse(LogLevelConfig.Value.Trim().ToUpperInvariant(), out parsed))
            {
                parsed = Logs.INFO;
            }
            currentLevel = parsed;

            StaticAttributes.BeltPosition = BeltSlotPosition.Value;
            StaticAttributes.AllowEmptyBoxes = AllowEmptyBoxesConfig.Value;
            StaticAttributes.AllowPacks = AllowPacksConfig.Value;
            StaticAttributes.SetPackList(PackListConfig.Value);
            StaticAttributes.SetAllowList(AllowListConfig.Value);
        }
    }

    internal static class PluginInfo
    {
        public const string Guid = "net.pch91.stationeers.backpack";
        public const string Name = "BACKPACK";
        public const string Version = "0.2.1";
    }
}
