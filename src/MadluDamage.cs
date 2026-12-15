using System;
using System.Collections.Generic;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Per-form damage applied from code (no Unity-authored Damagers needed).
    /// All ThunderRoad damage types are reached through reflection so a renamed
    /// API logs a warning instead of breaking the build.
    /// </summary>
    internal static class MadluDamage
    {
        // Base damage and damage-type name per form.
        public static float Base(MadluMode m)
        {
            switch (m)
            {
                case MadluMode.Hilt: return 3f;
                case MadluMode.Sword: return 12f;
                case MadluMode.Staff: return 14f;
                case MadluMode.Spear: return 16f;
                default: return 15f;
            }
        }

        public static string TypeName(MadluMode m)
        {
            switch (m)
            {
                case MadluMode.Sword: return "Slash";
                case MadluMode.Staff: return "Blunt";
                case MadluMode.Hilt: return "Blunt";
                default: return "Pierce"; // Spear, Trident
            }
        }

        private static readonly Dictionary<int, float> lastHit = new Dictionary<int, float>();
        private static bool warned;

        /// <summary>Returns true if damage was dispatched.</summary>
        public static bool Hit(MadluMode mode, Collision c, Creature owner)
        {
            RagdollPart part = c.collider != null ? c.collider.GetComponentInParent<RagdollPart>() : null;
            if (part == null) return false;
            object ragdoll = MadluReflect.Get(part, "ragdoll");
            Creature target = MadluReflect.Get(ragdoll, "creature") as Creature;
            if (target == null || target == owner) return false;

            float speed = c.relativeVelocity.magnitude;
            if (speed < 1.5f) return false;
            int id = target.GetInstanceID();
            float last;
            if (lastHit.TryGetValue(id, out last) && Time.time - last < 0.25f) return false;
            lastHit[id] = Time.time;

            float amount = Base(mode) * Mathf.Clamp(speed / 4f, 0.5f, 2f);
            try
            {
                Assembly asm = typeof(Creature).Assembly;
                Type dmgType = asm.GetType("ThunderRoad.DamageType");
                Type dmgStruct = asm.GetType("ThunderRoad.DamageStruct");
                Type collInst = asm.GetType("ThunderRoad.CollisionInstance");
                if (dmgType != null && dmgStruct != null && collInst != null)
                {
                    object kind = Enum.Parse(dmgType, TypeName(mode));
                    object ds = Activator.CreateInstance(dmgStruct, new object[] { kind, amount });
                    FieldInfo hitPart = dmgStruct.GetField("hitRagdollPart", BindingFlags.Instance | BindingFlags.Public);
                    if (hitPart != null) hitPart.SetValue(ds, part);
                    object ci = Activator.CreateInstance(collInst, new object[] { ds });
                    if (MadluReflect.TryCall(target, "Damage", ci)) return true;
                }
            }
            catch (Exception e)
            {
                if (!warned) { warned = true; Debug.LogWarning("[MADLU] typed damage failed: " + e.GetBaseException().Message); }
            }
            // Fallback: plain float damage if this build exposes it.
            return MadluReflect.TryCall(target, "Damage", amount);
        }
    }
}
