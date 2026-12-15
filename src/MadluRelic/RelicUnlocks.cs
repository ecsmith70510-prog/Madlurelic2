using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Form unlocks. Sword, Staff, Spear and Trident are skills in the game's
    /// skill tree (the Obelisk at home), defined in Skills/*.json and bought with
    /// crystals like normal spells; the game saves them with the character.
    /// Hilt is always available.
    ///
    /// The player and skill APIs are not in the SDK source, so they are read by
    /// name. If that fails, every form stays unlocked so the relic still works.
    /// </summary>
    public static class RelicUnlocks
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags AnyStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        public static string SkillId(RelicForm form) => "MadluRelic_" + form;

        public static string TreeFor(RelicForm form)
        {
            switch (form)
            {
                case RelicForm.Sword: return "Fire";
                case RelicForm.Staff: return "Gravity";
                case RelicForm.Spear: return "Mind";
                case RelicForm.Trident: return "Lightning";
                default: return null;
            }
        }

        private static readonly bool[] cache = new bool[5];
        private static float cacheTime = -10f;
        private static bool failed;
        private static bool warned;

        public static bool IsUnlocked(RelicForm form)
        {
            if (form == RelicForm.Hilt) return true;
            if (failed) return true;
            if (Time.time - cacheTime > 0.5f)
            {
                cacheTime = Time.time;
                for (int i = 1; i < 5; i++) cache[i] = PlayerHasSkill(SkillId((RelicForm)i));
            }
            return failed || cache[(int)form];
        }

        private static bool PlayerHasSkill(string skillId)
        {
            try
            {
                object creature = PlayerCreature();
                if (creature == null) return false;
                MethodInfo has = creature.GetType().GetMethod("HasSkill", Any, null, new[] { typeof(string) }, null);
                if (has != null) return (bool)has.Invoke(creature, new object[] { skillId });

                // Fallback: look through any list of skills the creature owns.
                foreach (string name in new[] { "ownedSkills", "skills" })
                {
                    if (Read(creature, name) is IEnumerable list)
                        foreach (object s in list)
                            if (s is CatalogData data && data.id == skillId) return true;
                }
                Fail("Could not find Creature.HasSkill; all forms are unlocked.");
                return true;
            }
            catch (Exception e)
            {
                Fail("Checking unlocks failed (" + e.Message + "); all forms are unlocked.");
                return true;
            }
        }

        private static object PlayerCreature()
        {
            Type playerType = typeof(Item).Assembly.GetType("ThunderRoad.Player");
            if (playerType == null) { Fail("ThunderRoad.Player not found; all forms are unlocked."); return null; }
            object local = null;
            FieldInfo f = playerType.GetField("local", AnyStatic);
            if (f != null) local = f.GetValue(null);
            else
            {
                PropertyInfo p = playerType.GetProperty("local", AnyStatic);
                if (p != null) local = p.GetValue(null);
            }
            return Read(local, "creature");
        }

        // ------------------------------------------------------------ setup

        public const string TreeId = "MadluRelic";
        private static ItemData patchedRelic;

        /// <summary>True when the relic works as its own skill crystal at the Obelisk.</summary>
        public static bool RelicIsCrystal { get; private set; }

        /// <summary>
        /// Runs once after the catalog loads and the relic item exists.
        ///
        /// Preferred: the relic becomes the crystal of its own "Madlu Relic" skill
        /// tree (SkillTrees/*.json), like an elemental crystal. It gets a copy of a
        /// real crystal's ItemModuleCrystal pointed at that tree, so placing it in
        /// the Obelisk shows the four form skills to buy with cores.
        ///
        /// Fallback, if no crystal can be copied: each form skill is moved into the
        /// matching elemental tree (Fire, Gravity, Mind, Lightning) instead.
        ///
        /// Either way, each skill borrows icon and orb settings from a tier-1 skill
        /// of its element, because custom icons can't be made without Unity.
        /// </summary>
        public static void SetupProgression(ItemData relic)
        {
            // Runs again if the catalog was rebuilt and the relic re-added.
            if (relic == null || ReferenceEquals(relic, patchedRelic)) return;
            List<CatalogData> skills = Catalog.GetDataList(Cats.Skill);
            List<CatalogData> trees = Catalog.GetDataList(Cats.SkillTree);
            if (skills == null || skills.Count == 0 || trees == null || trees.Count == 0) return;
            patchedRelic = relic;

            CatalogData relicTree = trees.Find(t => t != null && t.id == TreeId);
            CatalogData lightningTree = FindTree(trees, "Lightning");
            object crystalModule = null;
            try
            {
                if (relicTree != null) crystalModule = MakeCrystalModule(relic, relicTree, lightningTree);
            }
            catch (Exception e)
            {
                Debug.LogWarning(MadluRelicScript.LogTag + "Making the relic a crystal failed: " + e.Message);
            }
            RelicIsCrystal = crystalModule != null;

            if (RelicIsCrystal)
            {
                relic.modules.Add((ItemModule)crystalModule);
                CopyTreeLooks(lightningTree, relicTree);
                Write(relicTree, "crystalItemData", relic);
                Debug.Log(MadluRelicScript.LogTag + "Madlu Relic is the crystal for the '" + TreeId +
                          "' skill tree: place it in the Obelisk to unlock forms.");
            }
            else
            {
                Debug.LogWarning(MadluRelicScript.LogTag + "Using the fallback: form skills go in the elemental skill trees.");
            }

            for (int i = 1; i < 5; i++)
            {
                RelicForm form = (RelicForm)i;
                CatalogData skill = skills.Find(s => s != null && s.id == SkillId(form));
                if (skill == null)
                {
                    Debug.LogWarning(MadluRelicScript.LogTag + "Skill " + SkillId(form) +
                                     " is missing; check the Skills folder was copied with the mod.");
                    continue;
                }
                CatalogData elementTree = FindTree(trees, TreeFor(form));
                CatalogData tree = RelicIsCrystal ? relicTree : elementTree;
                if (tree != null)
                {
                    Write(skill, "primarySkillTreeId", tree.id);
                    Write(skill, "primarySkillTree", tree);
                }
                CatalogData template = FindTemplate(skills, elementTree != null ? elementTree.id : TreeFor(form));
                if (template != null) CopyLooks(template, skill);
                Debug.Log(MadluRelicScript.LogTag + SkillId(form) + " -> tree '" + (tree != null ? tree.id : "?") +
                          "', icon from '" + (template != null ? template.id : "none") + "'.");
            }
        }

        /// <summary>
        /// Copies a real crystal's ItemModuleCrystal (so its effects are already
        /// loaded) and points it at the Madlu Relic tree, with merging turned off.
        /// </summary>
        private static object MakeCrystalModule(ItemData relic, CatalogData relicTree, CatalogData preferredTree)
        {
            object template = null;
            if (preferredTree != null && Read(preferredTree, "crystalItemData") is ItemData preferredCrystal)
                template = FindCrystalModule(preferredCrystal);
            if (template == null)
            {
                foreach (CatalogData data in Catalog.GetDataList(Cats.Item))
                {
                    if (data is ItemData item && item.id != relic.id)
                    {
                        template = FindCrystalModule(item);
                        if (template != null) break;
                    }
                }
            }
            if (template == null) return null;

            MethodInfo clone = typeof(object).GetMethod("MemberwiseClone", Any);
            object module = clone.Invoke(template, null);
            Write(module, "treeName", TreeId);
            Write(module, "skillTreeData", relicTree);
            Write(module, "allowMerge", false);
            WriteNull(module, "higherTierCrystalId");
            Write(module, "itemData", relic);
            return module;
        }

        private static object FindCrystalModule(ItemData item)
        {
            if (item.modules == null) return null;
            foreach (ItemModule m in item.modules)
                if (m != null && m.GetType().Name == "ItemModuleCrystal") return m;
            return null;
        }

        private static void CopyTreeLooks(CatalogData from, CatalogData to)
        {
            if (from == null) return;
            foreach (string name in new[] { "orbIconAddress", "infuserTopParticleAddress", "infuserBeamAudioAddress",
                                            "musicAddress", "videoAddress", "iconEnabledAddress", "iconDisabledAddress" })
            {
                object current = Read(to, name);
                if (current is string s && s.Length > 0) continue;
                object value = Read(from, name);
                if (value != null) Write(to, name, value);
            }
        }

        private static CatalogData FindTree(List<CatalogData> trees, string name)
        {
            foreach (CatalogData t in trees)
                if (t != null && string.Equals(t.id, name, StringComparison.OrdinalIgnoreCase)) return t;
            foreach (CatalogData t in trees)
            {
                if (t == null) continue;
                string display = Read(t, "displayName") as string ?? "";
                if (t.id.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    display.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0) return t;
            }
            return null;
        }

        private static CatalogData FindTemplate(List<CatalogData> skills, string treeId)
        {
            CatalogData best = null;
            int bestTier = int.MaxValue;
            foreach (CatalogData s in skills)
            {
                if (s == null || s.id.StartsWith("MadluRelic_")) continue;
                if (!string.Equals(Read(s, "primarySkillTreeId") as string, treeId, StringComparison.OrdinalIgnoreCase)) continue;
                if (Read(s, "showInTree") is bool shown && !shown) continue;
                int tier = Read(s, "tier") is int t ? t : 99;
                if (tier < bestTier && tier >= 1) { best = s; bestTier = tier; }
            }
            return best;
        }

        private static void CopyLooks(CatalogData from, CatalogData to)
        {
            foreach (string name in new[] { "icon", "orbIconAddress", "buttonSpriteSheetAddress",
                                            "buttonEnabledIconAddress", "buttonDisabledIconAddress",
                                            "meshAddress", "meshSize", "shardId", "prefabAddress",
                                            "orbLinkEffectId", "orbLinkEffectData" })
            {
                object current = Read(to, name);
                bool empty = current == null || (current is string s && s.Length == 0) ||
                             (current is UnityEngine.Object o && o == null);
                if (!empty && name != "meshSize") continue;
                object value = Read(from, name);
                if (value != null) Write(to, name, value);
            }
        }

        // ------------------------------------------------------------ helpers

        private static object Read(object target, string name)
        {
            if (target == null) return null;
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(target);
                PropertyInfo p = t.GetProperty(name, Any | BindingFlags.DeclaredOnly);
                if (p != null && p.GetIndexParameters().Length == 0 && p.CanRead) return p.GetValue(target);
            }
            return null;
        }

        private static void Write(object target, string name, object value)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
                if (f != null && f.FieldType.IsInstanceOfType(value)) { f.SetValue(target, value); return; }
            }
        }

        private static void WriteNull(object target, string name)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
                if (f != null && !f.FieldType.IsValueType) { f.SetValue(target, null); return; }
            }
        }

        private static void Fail(string message)
        {
            failed = true;
            if (warned) return;
            warned = true;
            Debug.LogWarning(MadluRelicScript.LogTag + message);
        }
    }
}
