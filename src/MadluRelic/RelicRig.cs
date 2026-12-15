using System;
using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Turns the base sword into Madlu Relic: finds the grip and blade axis,
    /// hides the sword's own model, builds the five form models, and moves the
    /// sword's blade colliders and damagers to fit whichever form is active.
    /// </summary>
    public sealed class RelicRig
    {
        private sealed class FormView
        {
            public GameObject root;
            public RelicModels.FormMeshes meshes;
            public MeshRenderer metal, accent, glow;
        }

        private sealed class ColliderInfo
        {
            public Collider collider;
            public Vector3 itemCenter;   // original centre, item space
            public float along;          // distance along the blade axis from the grip
            public Vector3 boxSize;
            public float capsuleHeight;
            public bool blade;           // beyond the hand, so part of the striking surface
        }

        private sealed class DamagerInfo
        {
            public Transform transform;
            public Vector3 itemPosition;
            public float along;
        }

        private readonly Transform item;
        private readonly List<Renderer> baseRenderers = new List<Renderer>();
        private readonly List<ColliderInfo> colliders = new List<ColliderInfo>();
        private readonly List<DamagerInfo> damagers = new List<DamagerInfo>();
        private readonly List<ColliderGroup> colliderGroups = new List<ColliderGroup>();
        private readonly FormView[] views = new FormView[5];

        private Vector3 grip;       // item space
        private Vector3 axis;       // item space, unit, grip -> tip
        private float baseReach;    // grip -> farthest blade collider
        private Transform modelRoot;
        private MaterialPropertyBlock block = new MaterialPropertyBlock();

        public bool Ready { get; private set; }
        public Transform ModelRoot => modelRoot;
        public Vector3 GripWorld => item.TransformPoint(grip);
        public Vector3 AxisWorld => item.TransformDirection(axis);

        public RelicRig(Transform item)
        {
            this.item = item;
        }

        public void Build()
        {
            FindBaseRenderers();
            FindAxis();
            FindColliders();
            FindDamagers();
            BuildModels();
            foreach (Renderer r in baseRenderers) r.enabled = false;
            Ready = true;
            Debug.Log(MadluRelicScript.LogTag + "Rig built: reach " + baseReach.ToString("0.00") + " m, " +
                      colliders.Count + " colliders (" + colliders.FindAll(c => c.blade).Count + " blade), " +
                      damagers.Count + " damagers, " + colliderGroups.Count + " collider groups.");
        }

        // ------------------------------------------------------------ analysis

        private void FindBaseRenderers()
        {
            foreach (Renderer r in item.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r is LineRenderer || r is ParticleSystemRenderer) continue;
                if (r.gameObject.name.StartsWith("MadluRelic")) continue;
                baseRenderers.Add(r);
            }
        }

        private void FindAxis()
        {
            Handle handle = item.GetComponentInChildren<Handle>(true);
            grip = handle != null ? item.InverseTransformPoint(handle.transform.position) : Vector3.zero;

            // The blade runs along the longest side of the sword's bounds.
            Bounds b = new Bounds(grip, Vector3.zero);
            foreach (Renderer r in baseRenderers)
            {
                Bounds w = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = w.center + Vector3.Scale(w.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    b.Encapsulate(item.InverseTransformPoint(corner));
                }
            }
            Vector3 size = b.size;
            Vector3 dir = size.x >= size.y && size.x >= size.z ? Vector3.right
                        : size.y >= size.z ? Vector3.up : Vector3.forward;
            // Point toward whichever end is farther from the grip: that is the tip.
            float toMax = Vector3.Dot(b.max - grip, dir);
            float toMin = Vector3.Dot(grip - b.min, dir);
            axis = toMax >= toMin ? dir : -dir;
            baseReach = Mathf.Max(toMax, toMin);
            if (baseReach < 0.2f) baseReach = 0.8f;
        }

        private float Along(Vector3 itemPoint) => Vector3.Dot(itemPoint - grip, axis);

        private void FindColliders()
        {
            foreach (ColliderGroup g in item.GetComponentsInChildren<ColliderGroup>(true))
                if (g != null) colliderGroups.Add(g);

            float farthest = 0f;
            foreach (Collider c in item.GetComponentsInChildren<Collider>(true))
            {
                if (c == null || c.isTrigger) continue;
                ColliderInfo info = new ColliderInfo { collider = c };
                Vector3 localCenter = Vector3.zero;
                if (c is BoxCollider box) { localCenter = box.center; info.boxSize = box.size; }
                else if (c is CapsuleCollider cap) { localCenter = cap.center; info.capsuleHeight = cap.height; }
                else if (c is SphereCollider sph) localCenter = sph.center;
                else localCenter = c.transform.InverseTransformPoint(c.bounds.center);
                info.itemCenter = item.InverseTransformPoint(c.transform.TransformPoint(localCenter));
                info.along = Along(info.itemCenter);
                info.blade = info.along > 0.13f;
                if (info.blade) farthest = Mathf.Max(farthest, info.along);
                colliders.Add(info);
            }
            if (farthest > 0.2f) baseReach = Mathf.Max(farthest + 0.05f, Mathf.Min(baseReach, farthest + 0.25f));
        }

        private void FindDamagers()
        {
            foreach (Damager d in item.GetComponentsInChildren<Damager>(true))
            {
                if (d == null) continue;
                Vector3 p = item.InverseTransformPoint(d.transform.position);
                damagers.Add(new DamagerInfo { transform = d.transform, itemPosition = p, along = Along(p) });
            }
        }

        // ------------------------------------------------------------ models

        private void BuildModels()
        {
            GameObject rootObject = new GameObject("MadluRelicModel");
            modelRoot = rootObject.transform;
            modelRoot.SetParent(item, false);
            modelRoot.localPosition = grip;
            modelRoot.localRotation = Quaternion.FromToRotation(Vector3.up, axis);

            Material lit = RelicMaterials.Lit(baseRenderers);
            Material glow = RelicMaterials.Glow(baseRenderers);
            for (int i = 0; i < views.Length; i++)
            {
                RelicForm form = (RelicForm)i;
                RelicModels.FormMeshes meshes = RelicModels.Build(form);
                FormView view = new FormView { meshes = meshes };
                view.root = new GameObject("MadluRelic_" + form);
                view.root.transform.SetParent(modelRoot, false);
                view.metal = Part(view.root.transform, "MadluRelic_Metal", meshes.metal, lit, meshes.metalColor, Color.black);
                view.accent = Part(view.root.transform, "MadluRelic_Accent", meshes.accent, lit, meshes.accentColor, Color.black);
                view.glow = Part(view.root.transform, "MadluRelic_Glow", meshes.glow, glow, meshes.glowColor, meshes.glowColor * 2.5f);
                view.root.SetActive(false);
                views[i] = view;
            }
        }

        private MeshRenderer Part(Transform parent, string name, Mesh mesh, Material material, Color color, Color emission)
        {
            if (mesh == null) return null;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            block.SetColor("_EmissionColor", emission);
            r.SetPropertyBlock(block);
            return r;
        }

        /// <summary>Shows one form at a given grow amount (0 = collapsed into the hilt, 1 = full).</summary>
        public void ShowForm(RelicForm form, float grow)
        {
            for (int i = 0; i < views.Length; i++)
            {
                bool on = i == (int)form && grow > 0.001f;
                if (views[i].root.activeSelf != on) views[i].root.SetActive(on);
            }
            if (grow > 0.001f)
                views[(int)form].root.transform.localScale = new Vector3(Mathf.Lerp(0.6f, 1f, grow), grow, Mathf.Lerp(0.6f, 1f, grow));
        }

        public Renderer GlowRenderer(RelicForm form) => views[(int)form].glow;
        public Renderer MetalRenderer(RelicForm form) => views[(int)form].metal;
        public float Reach(RelicForm form) => views[(int)form].meshes.reach;
        public float Tail(RelicForm form) => views[(int)form].meshes.tail;
        public Color GlowColor(RelicForm form) => views[(int)form].meshes.glowColor;

        // ------------------------------------------------------------ physics

        /// <summary>
        /// Moves blade colliders and damagers so the striking surface matches the
        /// form. Hilt mode turns blade colliders off entirely.
        /// </summary>
        public void ApplyPhysics(RelicForm form)
        {
            float reach = Reach(form);
            bool hasBlade = reach > 0.2f;
            float ratio = hasBlade ? reach / baseReach : 1f;

            foreach (DamagerInfo d in damagers)
            {
                // Damager objects stay active (colliders may live under them); in
                // Hilt form the blade colliders are off, so they cannot be hit with.
                if (d.transform == null || d.along <= 0.13f || !hasBlade) continue;
                Vector3 target = d.itemPosition + axis * (d.along * ratio - d.along);
                d.transform.position = item.TransformPoint(target);
            }

            foreach (ColliderInfo c in colliders)
            {
                if (c.collider == null || !c.blade) continue;
                c.collider.enabled = hasBlade;
                if (!hasBlade) continue;
                Vector3 targetItem = c.itemCenter + axis * (c.along * ratio - c.along);
                Vector3 local = c.collider.transform.InverseTransformPoint(item.TransformPoint(targetItem));
                Vector3 localAxis = c.collider.transform.InverseTransformDirection(item.TransformDirection(axis)).normalized;
                if (c.collider is BoxCollider box)
                {
                    box.center = local;
                    Vector3 abs = new Vector3(Mathf.Abs(localAxis.x), Mathf.Abs(localAxis.y), Mathf.Abs(localAxis.z));
                    box.size = c.boxSize + Vector3.Scale(abs, c.boxSize) * (ratio - 1f);
                }
                else if (c.collider is CapsuleCollider cap)
                {
                    cap.center = local;
                    int dir = cap.direction;
                    float alignment = Mathf.Abs(dir == 0 ? localAxis.x : dir == 1 ? localAxis.y : localAxis.z);
                    cap.height = Mathf.Lerp(c.capsuleHeight, c.capsuleHeight * ratio, alignment);
                }
                else if (c.collider is SphereCollider sph)
                {
                    sph.center = local;
                }
            }
        }

        /// <summary>
        /// Points the game's imbue visuals (fire, lightning, gravity glow) at the
        /// active form's own model instead of the hidden sword.
        /// </summary>
        public void RetargetImbueVisuals(RelicForm form)
        {
            Renderer target = views[(int)form].glow != null && Reach(form) < 0.2f
                ? (Renderer)views[(int)form].glow
                : views[(int)form].metal;
            if (target == null) return;
            foreach (ColliderGroup g in colliderGroups)
            {
                try
                {
                    if (g.imbueEffectRenderer != null) g.imbueEffectRenderer = target;
                    if (g.imbueEmissionRenderer != null) g.imbueEmissionRenderer = target;
                }
                catch (Exception e)
                {
                    Debug.LogWarning(MadluRelicScript.LogTag + "Could not retarget imbue visuals: " + e.Message);
                }
            }
        }
    }
}
