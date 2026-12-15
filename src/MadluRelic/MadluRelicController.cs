using System;
using System.Collections.Generic;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Lives on each spawned Madlu Relic. Listens for the alternate-use button
    /// (A / X on Quest) while the relic is held and cycles to the next unlocked
    /// form, playing a transformation flash, colour change and sound.
    ///
    /// Test build: every form is unlocked and forms differ only in colour, glow
    /// and sound. Custom shapes, elemental magic and Obelisk unlocks come next.
    /// </summary>
    public sealed class MadluRelicController : MonoBehaviour
    {
        private const float TransformSeconds = 0.45f;
        private const float PressCooldown = 0.3f;

        private Item item;
        private RelicForm form = RelicForm.Hilt;
        private float lastPressTime = -10f;

        private readonly List<Renderer> renderers = new List<Renderer>();
        private MaterialPropertyBlock block;
        private Light glowLight;
        private AudioSource audioSource;
        private LineRenderer ring;
        private float transformStart = -10f;
        private Color fromTint, toTint, fromGlow, toGlow;

        private Delegate heldActionHandler;
        private EventInfo heldActionEvent;

        public void Init(Item item)
        {
            this.item = item;
            CollectRenderers();
            CreateEffects();
            SubscribeToButton();
            RelicFormStyle style = RelicFormStyle.Of(form);
            fromTint = toTint = style.tint;
            fromGlow = toGlow = style.glow;
            ApplyColours(1f);
            Debug.Log(MadluRelicScript.LogTag + "Relic spawned in " + style.name + " form.");
        }

        // ---------------------------------------------------------------- input

        /// <summary>
        /// Item.OnHeldActionEvent is not in the SDK source, so it is found by
        /// name at runtime. Its delegate is (RagdollHand, Handle, Interactable.Action).
        /// </summary>
        private void SubscribeToButton()
        {
            try
            {
                heldActionEvent = item.GetType().GetEvent("OnHeldActionEvent",
                    BindingFlags.Public | BindingFlags.Instance);
                if (heldActionEvent == null)
                {
                    Debug.LogError(MadluRelicScript.LogTag + "Item.OnHeldActionEvent not found; the A button will not work.");
                    return;
                }
                MethodInfo handler = typeof(MadluRelicController).GetMethod(nameof(OnHeldAction),
                    BindingFlags.NonPublic | BindingFlags.Instance);
                heldActionHandler = Delegate.CreateDelegate(heldActionEvent.EventHandlerType, this, handler, false);
                if (heldActionHandler == null)
                {
                    Debug.LogError(MadluRelicScript.LogTag + "OnHeldActionEvent has an unexpected signature: " +
                                   heldActionEvent.EventHandlerType);
                    return;
                }
                heldActionEvent.AddEventHandler(item, heldActionHandler);
            }
            catch (Exception e)
            {
                Debug.LogError(MadluRelicScript.LogTag + "Hooking the A button failed: " + e);
            }
        }

        private void OnHeldAction(RagdollHand hand, Handle handle, Interactable.Action action)
        {
            if (action != Interactable.Action.AlternateUseStart) return;
            if (Time.time - lastPressTime < PressCooldown) return;
            lastPressTime = Time.time;
            CycleForm();
        }

        private void OnDestroy()
        {
            try
            {
                if (heldActionEvent != null && heldActionHandler != null && item != null)
                    heldActionEvent.RemoveEventHandler(item, heldActionHandler);
            }
            catch { }
        }

        // ---------------------------------------------------------------- forms

        public void CycleForm()
        {
            int count = RelicFormStyle.All.Length;
            int next = (int)form;
            for (int step = 0; step < count; step++)
            {
                next = (next + 1) % count;
                if (IsUnlocked((RelicForm)next)) break;
            }
            SetForm((RelicForm)next);
        }

        private static bool IsUnlocked(RelicForm form)
        {
            // Test build: everything unlocked. Obelisk progression comes later.
            return true;
        }

        private void SetForm(RelicForm newForm)
        {
            RelicFormStyle style = RelicFormStyle.Of(newForm);
            fromTint = CurrentTint();
            fromGlow = glowLight != null ? glowLight.color : style.glow;
            toTint = style.tint;
            toGlow = style.glow;
            form = newForm;
            transformStart = Time.time;
            PlayTransformSound(style.pitch);
            Debug.Log(MadluRelicScript.LogTag + "Transformed to " + style.name + " (" + style.element + ").");
        }

        private Color CurrentTint()
        {
            float t = Mathf.Clamp01((Time.time - transformStart) / TransformSeconds);
            return Color.Lerp(fromTint, toTint, t);
        }

        private void Update()
        {
            float t = (Time.time - transformStart) / TransformSeconds;
            if (t <= 1.2f) ApplyColours(Mathf.Clamp01(t));
            UpdateRing(t);
        }

        // ---------------------------------------------------------------- visuals

        private void CollectRenderers()
        {
            renderers.Clear();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                if (r != null && !(r is LineRenderer) && !(r is ParticleSystemRenderer))
                    renderers.Add(r);
            block = new MaterialPropertyBlock();
        }

        private void CreateEffects()
        {
            Bounds bounds = LocalBounds();

            GameObject lightObject = new GameObject("MadluRelicGlow");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = bounds.center;
            glowLight = lightObject.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.range = 1.2f;
            glowLight.intensity = 0.6f;
            glowLight.shadows = LightShadows.None;

            audioSource = lightObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.volume = 0.8f;
            audioSource.clip = TransformSound.Create();

            GameObject ringObject = new GameObject("MadluRelicRing");
            ringObject.transform.SetParent(transform, false);
            ringObject.transform.localPosition = bounds.center;
            ring = ringObject.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = 48;
            ring.widthMultiplier = 0.012f;
            ring.material = MakeGlowMaterial();
            ring.enabled = false;
        }

        private Bounds LocalBounds()
        {
            Bounds local = new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            foreach (Renderer r in renderers)
            {
                Bounds w = r.bounds;
                Vector3 c = transform.InverseTransformPoint(w.center);
                if (!any) { local = new Bounds(c, Vector3.zero); any = true; }
                else local.Encapsulate(c);
            }
            return local;
        }

        private Material MakeGlowMaterial()
        {
            foreach (string name in new[] { "Universal Render Pipeline/Unlit", "Sprites/Default", "Unlit/Color" })
            {
                Shader shader = Shader.Find(name);
                if (shader != null) return new Material(shader);
            }
            foreach (Renderer r in renderers)
                if (r.sharedMaterial != null) return new Material(r.sharedMaterial);
            return null;
        }

        private void ApplyColours(float t)
        {
            Color tint = Color.Lerp(fromTint, toTint, t);
            Color glow = Color.Lerp(fromGlow, toGlow, t);
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                Material m = r.sharedMaterial;
                r.GetPropertyBlock(block);
                if (m == null || m.HasProperty("_BaseColor")) block.SetColor("_BaseColor", tint);
                if (m == null || m.HasProperty("_Color")) block.SetColor("_Color", tint);
                if (m == null || m.HasProperty("_EmissionColor")) block.SetColor("_EmissionColor", glow * 0.6f);
                r.SetPropertyBlock(block);
            }
            if (glowLight != null)
            {
                glowLight.color = glow;
                // Flash at the midpoint of the transformation.
                glowLight.intensity = 0.6f + 3f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            }
        }

        private void UpdateRing(float t)
        {
            if (ring == null) return;
            bool active = t >= 0f && t <= 1f;
            ring.enabled = active;
            if (!active) return;
            float radius = Mathf.Lerp(0.03f, 0.35f, t);
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            Color c = toGlow;
            c.a = 1f - t;
            ring.startColor = ring.endColor = c;
            if (ring.material != null) ring.material.color = c;
        }

        private void PlayTransformSound(float pitch)
        {
            if (audioSource == null || audioSource.clip == null) return;
            audioSource.pitch = pitch;
            audioSource.Play();
        }
    }
}
