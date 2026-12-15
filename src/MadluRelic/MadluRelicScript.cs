using System;
using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Entry point. The game finds this class in MadluRelic.dll and runs it.
    /// Once the item catalog has loaded, it adds the "Madlu Relic" item to the
    /// spawn book by copying the game's own sword data (so it has a working
    /// model, handle, colliders and damage) and attaching MadluRelicModule.
    /// </summary>
    public sealed class MadluRelicScript : ThunderScript
    {
        public const string ItemId = "MadluRelic";
        public const string LogTag = "[MadluRelic] ";

        private float nextCheckTime;
        private bool loggedWaiting;

        public override void ScriptLoaded(ModManager.ModData modData)
        {
            base.ScriptLoaded(modData);
            Debug.Log(LogTag + "Loaded v" + MadluRelicVersion.Text);
        }

        public override void ScriptUpdate()
        {
            base.ScriptUpdate();
            if (Time.unscaledTime < nextCheckTime) return;
            nextCheckTime = Time.unscaledTime + 2f;
            try
            {
                EnsureRegistered();
            }
            catch (Exception e)
            {
                Debug.LogError(LogTag + "Registering the item failed: " + e);
                nextCheckTime = Time.unscaledTime + 30f;
            }
        }

        private void EnsureRegistered()
        {
            if (!Catalog.IsJsonLoaded()) return;
            List<CatalogData> items = Catalog.GetDataList(Cats.Item);
            if (items == null || items.Count == 0)
            {
                if (!loggedWaiting)
                {
                    loggedWaiting = true;
                    Debug.Log(LogTag + "Waiting for the item catalog.");
                }
                return;
            }

            // Already registered (the catalog can be rebuilt, which drops it).
            for (int i = 0; i < items.Count; i++)
                if (items[i] != null && items[i].id == ItemId)
                {
                    RelicUnlocks.SetupProgression(items[i] as ItemData);
                    return;
                }

            ItemData baseSword = PickBaseSword(items);
            if (baseSword == null)
            {
                Debug.LogWarning(LogTag + "No sword found in the catalog to build Madlu Relic from.");
                nextCheckTime = Time.unscaledTime + 30f;
                return;
            }

            ItemData relic = (ItemData)baseSword.Clone();
            relic.id = ItemId;
            relic.localizationId = null;
            relic.displayName = "Madlu Relic";
            relic.description = "A transforming magical relic. Press A while holding it to change form: Hilt (Lightning), Sword (Fire), Staff (Gravity), Spear (Shadow), Trident (Water / Storm).";
            relic.author = "Madlu Relic";
            relic.drainImbueWhenIdle = false;
            // Our module goes first so it runs before any other module on spawn
            // (it adds the parts a skill-crystal module expects).
            relic.modules = new List<ItemModule> { new MadluRelicModule { itemData = relic } };
            if (baseSword.modules != null) relic.modules.AddRange(baseSword.modules);
            try { relic.Init(); }
            catch { relic.hashId = Animator.StringToHash(ItemId.ToLower()); }

            CatalogCategory category = Catalog.GetCategoryData(Cats.Item);
            bool added = category != null && category.AddCatalogData(relic);
            if (added) RelicUnlocks.SetupProgression(relic);
            Debug.Log(LogTag + (added ? "Added" : "Could not add") + " Madlu Relic (based on '" +
                      baseSword.id + "', spawn book category '" + relic.category + "').");
        }

        /// <summary>
        /// Chooses a one-handed sword from the game's catalog. Item ids differ
        /// between game versions, so this scores candidates instead of naming one.
        /// </summary>
        private static ItemData PickBaseSword(List<CatalogData> items)
        {
            ItemData best = null;
            int bestScore = int.MinValue;
            for (int i = 0; i < items.Count; i++)
            {
                ItemData data = items[i] as ItemData;
                if (data == null || data.id == ItemId) continue;
                if (data.type != ItemData.Type.Weapon) continue;
                if (string.IsNullOrEmpty(data.prefabAddress)) continue;
                string id = data.id ?? "";
                string cat = data.category ?? "";
                bool swordCategory = cat.IndexOf("sword", StringComparison.OrdinalIgnoreCase) >= 0;
                bool swordId = id.IndexOf("sword", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!swordCategory && !swordId) continue;

                int score = 0;
                if (swordCategory) score += 4;
                if (swordId) score += 2;
                if (id.IndexOf("common", StringComparison.OrdinalIgnoreCase) >= 0) score += 2;
                if (id.IndexOf("short", StringComparison.OrdinalIgnoreCase) >= 0) score += 1;
                foreach (string avoid in new[] { "two", "great", "long", "dagger", "wood", "broken", "test", "golem" })
                    if (id.IndexOf(avoid, StringComparison.OrdinalIgnoreCase) >= 0) score -= 3;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = data;
                }
            }
            return best;
        }

        public override void ScriptUnload()
        {
            base.ScriptUnload();
        }
    }

    public static class MadluRelicVersion
    {
        public const string Text = "0.3.0-test";
    }
}
