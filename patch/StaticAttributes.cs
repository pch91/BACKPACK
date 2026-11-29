using System;
using System.Collections.Generic;

namespace BACKPACK.patch
{
    public static class StaticAttributes
    {
        /// <summary>Configured belt slot (1-based). 0 means the last slot.</summary>
        public static int BeltPosition;

        /// <summary>Empty boxes and crates may be stored inside other storage.</summary>
        public static bool AllowEmptyBoxes = true;

        /// <summary>Packs (see PackList) may go inside any storage, even with contents.</summary>
        public static bool AllowPacks = true;

        private static HashSet<string> allowList = Parse(null);
        private static HashSet<string> packList = Parse(null);

        private static HashSet<string> Parse(string csv)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(csv))
            {
                foreach (string part in csv.Split(','))
                {
                    string name = part.Trim();
                    if (name.Length > 0)
                    {
                        set.Add(name);
                    }
                }
            }
            return set;
        }

        public static void SetAllowList(string csv)
        {
            allowList = Parse(csv);
        }

        public static void SetPackList(string csv)
        {
            packList = Parse(csv);
        }

        public static bool IsAllowListed(string prefabName)
        {
            return prefabName != null && allowList.Count > 0 && allowList.Contains(prefabName);
        }

        /// <summary>A disposable pack: no recipe, trader or code creates it (docs/audit/pack-producibility.md).</summary>
        public static bool IsPack(string prefabName)
        {
            return prefabName != null && packList.Contains(prefabName);
        }
    }
}
