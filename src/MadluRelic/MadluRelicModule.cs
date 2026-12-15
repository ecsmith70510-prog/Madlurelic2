using System;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Attached to the Madlu Relic item data. The game calls OnItemLoaded for
    /// every Madlu Relic that spawns; each one gets its own controller.
    /// </summary>
    public sealed class MadluRelicModule : ItemModule
    {
        public override void OnItemLoaded(Item item)
        {
            base.OnItemLoaded(item);
            try
            {
                if (RelicUnlocks.RelicIsCrystal) AddCrystalComponent(item);
            }
            catch (Exception e)
            {
                Debug.LogWarning(MadluRelicScript.LogTag + "Adding the crystal component failed: " + e.Message);
            }
            try
            {
                if (item.gameObject.GetComponent<MadluRelicController>() == null)
                    item.gameObject.AddComponent<MadluRelicController>().Init(item);
            }
            catch (Exception e)
            {
                Debug.LogError(MadluRelicScript.LogTag + "Setting up a spawned relic failed: " + e);
            }
        }

        /// <summary>
        /// Skill crystals carry a SkillTreeCrystal component on their model. The
        /// relic's model comes from a sword, so one is added for the crystal module.
        /// </summary>
        private static void AddCrystalComponent(Item item)
        {
            Type type = typeof(Item).Assembly.GetType("ThunderRoad.SkillTreeCrystal");
            if (type == null || item.gameObject.GetComponentInChildren(type, true) != null) return;
            item.gameObject.AddComponent(type);
        }
    }
}
