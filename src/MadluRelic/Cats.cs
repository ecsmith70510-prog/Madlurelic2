using System;
using ThunderRoad;

namespace MadluRelic
{
    /// <summary>
    /// Catalog categories looked up by name when the game runs. Enum values are
    /// compiled in as numbers, and the game's Category list can change order
    /// between versions, so names are safer than the numbers from the SDK.
    /// </summary>
    public static class Cats
    {
        public static readonly Category Item = Get("Item", Category.Item);
        public static readonly Category Skill = Get("Skill", Category.Skill);
        public static readonly Category SkillTree = Get("SkillTree", Category.SkillTree);

        private static Category Get(string name, Category fallback)
        {
            try { return (Category)Enum.Parse(typeof(Category), name); }
            catch { return fallback; }
        }
    }
}
