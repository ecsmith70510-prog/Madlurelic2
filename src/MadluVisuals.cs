using System;
using System.Collections.Generic;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>Procedural geometry for the five forms. Everything extends along local +Y.</summary>
    internal sealed class MadluForm
    {
        public GameObject Extend;                 // scaled along Y during transformation
        public readonly List<Material> Glow = new List<Material>();
        public readonly List<Collider> Colliders = new List<Collider>();
        public LineRenderer[] Arcs;               // Hilt lightning
        public Transform Tip;
    }

    internal sealed class MadluVisuals
    {
        private readonly Material template;
        private readonly Transform root;
        public const float GripHalf = 0.11f;

        public MadluVisuals(Transform root, Material template)
        {
            this.root = root; this.template = template;
        }

        // ---------- materials ----------
        public Material Mat(Color c, float emission, bool metal = false)
        {
            Material m = template != null ? new Material(template) : new Material(Shader.Find("Sprites/Default"));
            SetColor(m, c);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                SetEmission(m, c * emission);
            }
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal ? 0.9f : 0f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", metal ? 0.7f : 0.3f);
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static void SetEmission(Material m, Color c)
        {
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c);
        }

        // ---------- primitives ----------
        private GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale,
            Material m, bool collider, MadluForm form)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            Collider c = g.GetComponent<Collider>();
            if (c != null) { if (collider && form != null) form.Colliders.Add(c); else UnityEngine.Object.Destroy(c); }
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        // Cylinder: Unity's is 2 tall, so scale.y = length / 2.
        private GameObject Rod(Transform parent, float y0, float length, float radius, Material m,
            bool collider, MadluForm form)
        {
            return Prim(PrimitiveType.Cylinder, parent, new Vector3(0, y0 + length * 0.5f, 0),
                new Vector3(radius * 2f, length * 0.5f, radius * 2f), m, collider, form);
        }

        private GameObject Box(Transform parent, Vector3 center, Vector3 size, Material m,
            bool collider, MadluForm form)
        {
            return Prim(PrimitiveType.Cube, parent, center, size, m, collider, form);
        }

        public static Mesh Torus(float radius, float tube, int seg = 36, int side = 12)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 c = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
                for (int j = 0; j <= side; j++)
                {
                    float b = j / (float)side * Mathf.PI * 2f;
                    Vector3 n = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                    v.Add(c + n * tube);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a = i * (side + 1) + j, b = a + side + 1;
                    t.Add(a); t.Add(b); t.Add(a + 1);
                    t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
            Mesh m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
            return m;
        }

        private GameObject Ring(Transform parent, Vector3 pos, float radius, float tube, Material m,
            Quaternion rot)
        {
            GameObject g = new GameObject("Ring");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot;
            g.AddComponent<MeshFilter>().sharedMesh = Torus(radius, tube);
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        // ---------- shared grip ----------
        public GameObject BuildGrip(out List<Material> glow)
        {
            glow = new List<Material>();
            GameObject g = new GameObject("Madlu_Grip");
            g.transform.SetParent(root, false);
            g.transform.localEulerAngles = MadluConfig.VisualEuler;
            Material dark = Mat(new Color(0.08f, 0.08f, 0.1f), 0f, true);
            Material gold = Mat(new Color(0.85f, 0.65f, 0.2f), 0f, true);
            Material core = Mat(new Color(1f, 0.92f, 0.35f), 2f);
            glow.Add(core);
            Rod(g.transform, -GripHalf, GripHalf * 2f, 0.017f, dark, false, null);
            Rod(g.transform, -GripHalf - 0.01f, 0.02f, 0.024f, gold, false, null);   // pommel
            Rod(g.transform, GripHalf - 0.005f, 0.02f, 0.026f, gold, false, null);   // collar
            Prim(PrimitiveType.Sphere, g.transform, new Vector3(0, GripHalf + 0.03f, 0),
                Vector3.one * 0.03f, core, false, null);
            return g;
        }

        // ---------- forms ----------
        public MadluForm Build(MadluMode mode, Transform gripRoot)
        {
            var f = new MadluForm();
            f.Extend = new GameObject("Madlu_" + mode);
            f.Extend.transform.SetParent(gripRoot, false);
            f.Extend.transform.localPosition = new Vector3(0, GripHalf + 0.04f, 0);
            Transform e = f.Extend.transform;
            Color c = MadluConfig.Primary(mode);
            Material glow = Mat(c, 2.5f); f.Glow.Add(glow);
            Material steel = Mat(new Color(0.55f, 0.58f, 0.62f), 0f, true);

            switch (mode)
            {
                case MadluMode.Hilt:
                    // Short emitter plus two crackling arcs.
                    Rod(e, 0, 0.06f, 0.012f, glow, true, f);
                    f.Tip = new GameObject("Tip").transform; f.Tip.SetParent(e, false);
                    f.Tip.localPosition = new Vector3(0, 0.07f, 0);
                    f.Arcs = new LineRenderer[2];
                    for (int i = 0; i < 2; i++)
                    {
                        var go = new GameObject("Arc" + i); go.transform.SetParent(e, false);
                        var lr = go.AddComponent<LineRenderer>();
                        lr.useWorldSpace = false; lr.positionCount = 6;
                        lr.startWidth = 0.008f; lr.endWidth = 0.002f;
                        lr.sharedMaterial = glow; f.Arcs[i] = lr;
                    }
                    break;

                case MadluMode.Sword:
                    // Straight, slim red blade with steel guard.
                    Box(e, new Vector3(0, 0.005f, 0), new Vector3(0.16f, 0.018f, 0.03f), steel, false, f);
                    Box(e, new Vector3(0, 0.50f, 0), new Vector3(0.035f, 0.95f, 0.008f), glow, true, f);
                    f.Tip = Mk(e, 1.0f);
                    break;

                case MadluMode.Staff:
                    // Dark silver shaft, blue bands, circular gravity core ring.
                    Material silver = Mat(new Color(0.25f, 0.27f, 0.32f), 0f, true);
                    Rod(e, 0, 1.45f, 0.016f, silver, true, f);
                    for (int i = 0; i < 4; i++) Rod(e, 0.15f + i * 0.28f, 0.025f, 0.021f, glow, false, f);
                    Ring(e, new Vector3(0, 1.58f, 0), 0.11f, 0.014f, silver, Quaternion.Euler(90, 0, 0));
                    Ring(e, new Vector3(0, 1.58f, 0), 0.075f, 0.007f, glow, Quaternion.Euler(90, 0, 0));
                    Prim(PrimitiveType.Sphere, e, new Vector3(0, 1.58f, 0), Vector3.one * 0.05f, glow, false, f);
                    f.Colliders.Add(AddCap(e, 1.58f, 0.13f));
                    f.Tip = Mk(e, 1.58f);
                    break;

                case MadluMode.Spear:
                    // Long thin black shaft, blue glowing details, leaf head.
                    Material black = Mat(new Color(0.02f, 0.02f, 0.03f), 0f, true);
                    Rod(e, 0, 1.75f, 0.011f, black, true, f);
                    for (int i = 0; i < 5; i++) Rod(e, 0.2f + i * 0.3f, 0.012f, 0.0135f, glow, false, f);
                    Box(e, new Vector3(0, 1.93f, 0), new Vector3(0.05f, 0.30f, 0.008f), black, true, f);
                    Box(e, new Vector3(0, 1.93f, 0), new Vector3(0.012f, 0.28f, 0.01f), glow, false, f);
                    f.Tip = Mk(e, 2.08f);
                    break;

                default: // Trident
                    Material blue = Mat(new Color(0.08f, 0.3f, 0.75f), 0f, true);
                    Material gilt = Mat(new Color(0.9f, 0.75f, 0.35f), 0f, true);
                    Rod(e, 0, 1.35f, 0.015f, blue, true, f);
                    for (int i = 0; i < 3; i++) Rod(e, 0.2f + i * 0.4f, 0.03f, 0.02f, gilt, false, f);
                    Box(e, new Vector3(0, 1.38f, 0), new Vector3(0.26f, 0.025f, 0.02f), blue, true, f);
                    for (int i = -1; i <= 1; i++)
                    {
                        float len = i == 0 ? 0.34f : 0.24f;
                        float x = i * 0.12f;
                        GameObject prong = Rod(e, 1.39f, len, 0.009f, blue, true, f);
                        prong.transform.localPosition = new Vector3(x, 1.39f + len * 0.5f, 0);
                        Prim(PrimitiveType.Sphere, e, new Vector3(x, 1.39f + len, 0),
                            new Vector3(0.022f, 0.05f, 0.012f), glow, false, f);
                    }
                    f.Tip = Mk(e, 1.75f);
                    break;
            }
            return f;
        }

        private static Transform Mk(Transform parent, float y)
        {
            var t = new GameObject("Tip").transform; t.SetParent(parent, false);
            t.localPosition = new Vector3(0, y, 0); return t;
        }

        private static Collider AddCap(Transform parent, float y, float radius)
        {
            var g = new GameObject("RingCol"); g.transform.SetParent(parent, false);
            g.transform.localPosition = new Vector3(0, y, 0);
            var c = g.AddComponent<SphereCollider>(); c.radius = radius; return c;
        }
    }

    /// <summary>Synthesised transformation sounds, so no audio files are required.</summary>
    internal static class MadluAudio
    {
        private static readonly Dictionary<MadluMode, AudioClip> cache = new Dictionary<MadluMode, AudioClip>();

        public static AudioClip Transform(MadluMode m)
        {
            AudioClip clip;
            if (cache.TryGetValue(m, out clip) && clip) return clip;
            const int rate = 44100; float len = 0.7f; int n = (int)(rate * len);
            float start = 180f, end = 520f;
            switch (m)
            {
                case MadluMode.Hilt: start = 900f; end = 300f; break;       // zap down
                case MadluMode.Sword: start = 200f; end = 760f; break;
                case MadluMode.Staff: start = 120f; end = 240f; break;      // low hum
                case MadluMode.Spear: start = 700f; end = 160f; break;
                default: start = 260f; end = 880f; break;
            }
            float[] d = new float[n]; float phase = 0f; var rng = new System.Random((int)m + 7);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(start, end, t * t);
                phase += 2f * Mathf.PI * f / rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f));
                float noise = ((float)rng.NextDouble() * 2f - 1f) * (m == MadluMode.Hilt ? 0.35f : 0.12f);
                d[i] = (Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 2.01f) * 0.2f + noise) * env * 0.6f;
            }
            clip = AudioClip.Create("MadluTransform_" + m, n, 1, rate, false);
            clip.SetData(d, 0); cache[m] = clip; return clip;
        }
    }
}
