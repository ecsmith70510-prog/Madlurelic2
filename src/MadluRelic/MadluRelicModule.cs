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
                if (item.gameObject.GetComponent<MadluRelicController>() == null)
                    item.gameObject.AddComponent<MadluRelicController>().Init(item);
            }
            catch (Exception e)
            {
                Debug.LogError(MadluRelicScript.LogTag + "Setting up a spawned relic failed: " + e);
            }
        }
    }
}
