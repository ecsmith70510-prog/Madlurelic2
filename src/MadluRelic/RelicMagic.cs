using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Imbues the relic with the game's own spells, so existing magic skills and
    /// effects work with it. The Imbue API is not in the SDK source, so it is
    /// called by name through reflection, and failures are logged, not thrown.
    ///
    /// Hilt: Lightning. Sword: Fire. Staff: Gravity. Trident: Lightning (storm).
    /// Spear: Shadow is not a game spell, so the spear is left unimbued and its
    /// shadow look comes from the model and aura instead.
    /// </summary>
    public sealed class RelicMagic
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private readonly Component item;
        private string currentSpellId;
        private float nextTopUp;
        private bool warned;

        public RelicMagic(Component item)
        {
            this.item = item;
        }

        public static string SpellFor(RelicForm form)
        {
            switch (form)
            {
                case RelicForm.Hilt: return "Lightning";
                case RelicForm.Sword: return "Fire";
                case RelicForm.Staff: return "Gravity";
                case RelicForm.Trident: return "Lightning";
                default: return null;
            }
        }

        public void SetForm(RelicForm form)
        {
            currentSpellId = SpellFor(form);
            foreach (object imbue in Imbues()) Clear(imbue);
            nextTopUp = 0f;
            Update();
        }

        /// <summary>Call every frame: keeps the imbue charged while a spell is chosen.</summary>
        public void Update()
        {
            if (string.IsNullOrEmpty(currentSpellId) || Time.time < nextTopUp) return;
            nextTopUp = Time.time + 1f;
            try
            {
                CatalogData spell = FindSpell(currentSpellId);
                if (spell == null) { Warn("Spell '" + currentSpellId + "' not found in the catalog."); return; }
                foreach (object imbue in Imbues())
                {
                    float max = ReadFloat(imbue, "maxEnergy", 100f);
                    float energy = ReadFloat(imbue, "energy", 0f);
                    string active = ActiveSpellId(imbue);
                    if (active != null && !string.Equals(active, currentSpellId, StringComparison.OrdinalIgnoreCase))
                        Clear(imbue);
                    else if (active != null && energy > max * 0.6f)
                        continue;
                    Transfer(imbue, spell, max);
                }
            }
            catch (Exception e)
            {
                Warn("Imbue update failed: " + e.Message);
            }
        }

        // ------------------------------------------------------------ reflection

        private IEnumerable<object> Imbues()
        {
            object list = Read(item, "imbues");
            if (list is IEnumerable enumerable)
                foreach (object imbue in enumerable)
                    if (imbue != null) yield return imbue;
        }

        private static CatalogData FindSpell(string id)
        {
            List<CatalogData> skills = Catalog.GetDataList(Category.Skill);
            if (skills == null) return null;
            foreach (CatalogData data in skills)
                if (data != null && string.Equals(data.id, id, StringComparison.OrdinalIgnoreCase)
                    && data.GetType().Name.IndexOf("Spell", StringComparison.OrdinalIgnoreCase) >= 0)
                    return data;
            return null;
        }

        private void Transfer(object imbue, CatalogData spell, float amount)
        {
            foreach (MethodInfo m in imbue.GetType().GetMethods(Any))
            {
                if (m.Name != "Transfer") continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length == 0 || !ps[0].ParameterType.IsInstanceOfType(spell)) continue;
                object[] args = new object[ps.Length];
                args[0] = spell;
                bool firstFloat = true;
                for (int i = 1; i < ps.Length; i++)
                {
                    Type t = ps[i].ParameterType;
                    if (t == typeof(float) && firstFloat) { args[i] = amount; firstFloat = false; }
                    else if (ps[i].HasDefaultValue) args[i] = ps[i].DefaultValue;
                    else args[i] = t.IsValueType ? Activator.CreateInstance(t) : null;
                }
                m.Invoke(imbue, args);
                return;
            }
            Warn("Imbue.Transfer(spell, energy) not found.");
        }

        private void Clear(object imbue)
        {
            try
            {
                MethodInfo unload = imbue.GetType().GetMethod("UnloadCurrentSpell", Any, null, Type.EmptyTypes, null);
                if (unload != null) { unload.Invoke(imbue, null); return; }
                MethodInfo setEnergy = imbue.GetType().GetMethod("SetEnergyInstant", Any, null, new[] { typeof(float) }, null);
                if (setEnergy != null) setEnergy.Invoke(imbue, new object[] { 0f });
            }
            catch (Exception e)
            {
                Warn("Clearing imbue failed: " + e.Message);
            }
        }

        private static string ActiveSpellId(object imbue)
        {
            object spell = Read(imbue, "spellCastBase");
            return spell is CatalogData data ? data.id : null;
        }

        private static float ReadFloat(object target, string name, float fallback)
        {
            object value = Read(target, name);
            return value is float f ? f : fallback;
        }

        private static object Read(object target, string name)
        {
            if (target == null) return null;
            Type type = target.GetType();
            FieldInfo field = type.GetField(name, Any);
            if (field != null) return field.GetValue(target);
            PropertyInfo prop = type.GetProperty(name, Any);
            return prop != null && prop.GetIndexParameters().Length == 0 ? prop.GetValue(target) : null;
        }

        private void Warn(string message)
        {
            if (warned) return;
            warned = true;
            Debug.LogWarning(MadluRelicScript.LogTag + message);
        }
    }
}
