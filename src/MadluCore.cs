using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    public enum MadluMode { Hilt = 0, Sword = 1, Staff = 2, Spear = 3, Trident = 4 }

    /// <summary>All tunables in one place.</summary>
    internal static class MadluConfig
    {
        // Rotate the generated visuals if the base prefab's "forward" is not local +Y.
        public static Vector3 VisualEuler = Vector3.zero;
        // Seconds to retract / extend during a transformation.
        public const float RetractTime = 0.18f;
        public const float ExtendTime = 0.32f;
        // Obelisk deposit: relic must rest (not held) inside the obelisk bounds this long.
        public const float ObeliskDwell = 1.2f;
        public const float ObeliskPadding = 0.6f;
        // Testing: unlock every form without the Obelisk.
        public static bool UnlockAll = false;

        // Spell ids used to imbue each form. Missing ids are skipped safely.
        public static string ImbueId(MadluMode m)
        {
            switch (m)
            {
                case MadluMode.Hilt: return "Lightning";
                case MadluMode.Sword: return "Fire";
                case MadluMode.Staff: return "Gravity";
                case MadluMode.Spear: return "Shadow";   // needs a Shadow spell mod; vanilla has none
                default: return "Lightning";             // Storm; Water has no vanilla imbue
            }
        }

        public static Color Primary(MadluMode m)
        {
            switch (m)
            {
                case MadluMode.Hilt: return new Color(1f, 0.92f, 0.35f);
                case MadluMode.Sword: return new Color(1f, 0.08f, 0.05f);
                case MadluMode.Staff: return new Color(0.2f, 0.45f, 1f);
                case MadluMode.Spear: return new Color(0.1f, 0.4f, 1f);
                default: return new Color(0.1f, 0.55f, 1f);
            }
        }
    }

    internal static class MadluReflect
    {
        private const BindingFlags F = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;

        public static object Get(object o, string name)
        {
            if (o == null) return null;
            for (Type t = o.GetType(); t != null; t = t.BaseType)
            {
                PropertyInfo p = t.GetProperty(name, F);
                if (p != null && p.GetIndexParameters().Length == 0) return p.GetValue(o, null);
                FieldInfo f = t.GetField(name, F);
                if (f != null) return f.GetValue(o);
            }
            return null;
        }

        public static object GetStatic(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                PropertyInfo p = t.GetProperty(name, F);
                if (p != null && p.GetIndexParameters().Length == 0) return p.GetValue(null, null);
                FieldInfo f = t.GetField(name, F);
                if (f != null) return f.GetValue(null);
            }
            return null;
        }

        public static bool GetBool(object o, string name)
        {
            object v = Get(o, name);
            return v is bool && (bool)v;
        }

        public static bool TryCall(object o, string method, params object[] args)
        {
            if (o == null) return false;
            foreach (MethodInfo m in o.GetType().GetMethods(F))
            {
                if (m.Name != method) continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length != args.Length) continue;
                try { m.Invoke(o, args); return true; } catch { }
            }
            return false;
        }
    }

    /// <summary>
    /// Persistent unlocks. Stored per character in a small text file under the
    /// game's persistent data path, so they survive restarts and follow the save.
    /// </summary>
    internal static class MadluSave
    {
        private static string loadedFor;
        private static readonly HashSet<MadluMode> unlocked = new HashSet<MadluMode>();

        private static string CharacterKey()
        {
            try
            {
                object data = MadluReflect.GetStatic(typeof(Player), "characterData");
                foreach (string n in new[] { "ID", "id", "saveId", "name" })
                {
                    object v = MadluReflect.Get(data, n);
                    if (v != null && v.ToString().Length > 0) return Sanitize(v.ToString());
                }
            }
            catch { }
            return "default";
        }

        private static string Sanitize(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }

        private static string FilePath(string key)
        {
            string dir = Path.Combine(Application.persistentDataPath, "MadluRelic");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "unlocks_" + key + ".txt");
        }

        private static void Ensure()
        {
            string key = CharacterKey();
            if (key == loadedFor) return;
            loadedFor = key;
            unlocked.Clear();
            try
            {
                string path = FilePath(key);
                if (File.Exists(path))
                    foreach (string line in File.ReadAllLines(path))
                    {
                        MadluMode m;
                        if (Enum.TryParse(line.Trim(), out m)) unlocked.Add(m);
                    }
            }
            catch (Exception e) { Debug.LogWarning("[MADLU] load failed: " + e.Message); }
        }

        public static bool IsUnlocked(MadluMode m)
        {
            if (m == MadluMode.Hilt || MadluConfig.UnlockAll) return true;
            Ensure();
            return unlocked.Contains(m);
        }

        /// <summary>Unlocks the next locked form in order; returns it, or null if all are unlocked.</summary>
        public static MadluMode? UnlockNext()
        {
            Ensure();
            for (int i = 1; i <= 4; i++)
            {
                MadluMode m = (MadluMode)i;
                if (unlocked.Contains(m)) continue;
                unlocked.Add(m);
                try
                {
                    var lines = new List<string>();
                    foreach (MadluMode u in unlocked) lines.Add(u.ToString());
                    File.WriteAllLines(FilePath(loadedFor), lines.ToArray());
                }
                catch (Exception e) { Debug.LogWarning("[MADLU] save failed: " + e.Message); }
                return m;
            }
            return null;
        }

        /// <summary>Next unlocked mode after current, in Hilt, Sword, Staff, Spear, Trident order.</summary>
        public static MadluMode Next(MadluMode current)
        {
            for (int step = 1; step <= 5; step++)
            {
                MadluMode m = (MadluMode)(((int)current + step) % 5);
                if (IsUnlocked(m)) return m;
            }
            return MadluMode.Hilt;
        }
    }

    /// <summary>
    /// Finds the in-game Obelisk by object name and reports whether a point is inside it.
    /// Name matching avoids depending on a specific ThunderRoad Obelisk type.
    /// </summary>
    internal static class MadluObelisk
    {
        private static readonly List<Bounds> cache = new List<Bounds>();
        private static float nextScan;

        private static void Scan()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 4f;
            cache.Clear();
            foreach (Transform t in UnityEngine.Object.FindObjectsOfType<Transform>())
            {
                if (t.name.IndexOf("obelisk", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (t.parent != null && t.parent.name.IndexOf("obelisk", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                Renderer[] rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                cache.Add(b);
            }
        }

        public static bool Contains(Vector3 point)
        {
            Scan();
            foreach (Bounds b0 in cache)
            {
                Bounds b = b0;
                b.Expand(MadluConfig.ObeliskPadding * 2f);
                if (b.Contains(point)) return true;
            }
            return false;
        }
    }
}
