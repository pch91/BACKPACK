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

        private static HashSet<string> allowList = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static void SetAllowList(string csv)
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
            allowList = set;
        }

        public static bool IsAllowListed(string prefabName)
        {
            return prefabName != null && allowList.Count > 0 && allowList.Contains(prefabName);
        }
    }
}
