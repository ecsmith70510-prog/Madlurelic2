// Compile-time stand-in for the game's ThunderRoad.dll.
//
// This assembly is ONLY used to compile MadluRelic.dll. It is never shipped:
// in the game, the real ThunderRoad.dll is loaded instead. Every type and
// member declared here was copied from the official Blade & Sorcery SDK
// source (Assets/SDK/Scripts), so its name, declaring type and signature
// match the real game. Anything not in the SDK source is accessed at runtime
// through reflection in MadluRelic instead of being declared here.
//
// Keep this file minimal: a member declared here with the wrong signature
// compiles fine but fails when the game runs.

using System.Collections.Generic;
using UnityEngine;

namespace ThunderRoad
{
    // Catalog/Category.cs - order matters, values are compiled as integers.
    public enum Category
    {
        Text, Wave, Creature, CreatureTable, LootTable, Container, Item, Brain,
        Effect, Material, Interactable, Damager, HandPose, Expression, Level,
        Menu, ColliderGroup, DamageModifier, Skill, BehaviorTree, EffectGroup,
        Liquid, MusicGroup, Music, Animation, Voice, AreaConnectionType, Area,
        AreaTable, AreaCollection, Shop, Custom, Keyboard, GameMode, Status,
        Stance, EntityModule, SkillTree, EnemyConfig, LootConfig,
    }

    // ModManager.cs
    public class ModManager
    {
        public class ModData
        {
            public string Name;
            public string folderName;
            public string fullPath;
        }
    }

    // Not in the SDK source; members confirmed by SHRINE, which was compiled
    // against the game's real ThunderRoad.dll.
    public class ThunderScript
    {
        public virtual void ScriptLoaded(ModManager.ModData modData) { }
        public virtual void ScriptUpdate() { }
        public virtual void ScriptUnload() { }
    }

    // Catalog/CatalogData.cs
    public class CatalogData
    {
        public string id;
        public int hashId;
        public virtual CatalogData Clone() { return null; }
        public virtual void Init() { }
    }

    // Catalog/CatalogCategory.cs
    public class CatalogCategory
    {
        public List<CatalogData> catalogDatas;
        public bool AddCatalogData(CatalogData catalogData) { return false; }
    }

    // Catalog/Catalog.cs
    public static class Catalog
    {
        public static bool IsJsonLoaded() { return false; }
        public static CatalogCategory GetCategoryData(Category category) { return null; }
        public static List<CatalogData> GetDataList(Category category) { return null; }
    }

    // Catalog/Item/ItemData.cs
    public class ItemData : CatalogData
    {
        public enum Type
        {
            Misc, Weapon, Quiver, Potion, Prop, Body, Shield, Wardrobe, Spell,
            Crystal, Valuable, Tool, Food, Note,
        }

        public string localizationId;
        public string displayName;
        public string description;
        public string author;
        public string category;
        public string prefabAddress;
        public bool drainImbueWhenIdle;
        public Type type;
        public List<ItemModule> modules;
    }

    // Catalog/Item/ItemModule.cs
    public class ItemModule
    {
        public ItemData itemData;
        protected Item item;
        public virtual void OnItemLoaded(Item item) { }
    }

    // Real hierarchy: Item : ThunderEntity : ThunderBehaviour : MonoBehaviour.
    // Only the names are used here; all Item members are reached by reflection.
    public class Item : MonoBehaviour { }
    public class Interactable : MonoBehaviour
    {
        // Misc/Interactable.cs
        public enum Action { UseStart, UseStop, AlternateUseStart, AlternateUseStop, Grab, Ungrab }
    }
    public class Handle : Interactable { }
    public class RagdollHand : MonoBehaviour { }

    // Misc/Damager.cs (real base: MonoBehaviour)
    public class Damager : MonoBehaviour { }

    // Misc/ColliderGroup.cs (real base: ThunderBehaviour)
    public class ColliderGroup : MonoBehaviour
    {
        public Renderer imbueEffectRenderer;
        public Renderer imbueEmissionRenderer;
        public List<Collider> colliders;
    }
}
