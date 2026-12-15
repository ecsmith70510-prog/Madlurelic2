using System;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Lives on each spawned Madlu Relic. Listens for the alternate-use button
    /// (A / X on Quest) while the relic is held and transforms it into the next
    /// unlocked form: the current form collapses into the hilt and the next one
    /// grows out of it, with a flash, an expanding ring and a sound. Colliders
    /// and elemental magic switch at the midpoint of the animation.
    /// </summary>
    public sealed class MadluRelicController : MonoBehaviour
    {
        private const float TransformSeconds = 0.6f;
        private const float PressCooldown = 0.35f;

        private Item item;
        private RelicRig rig;
        private RelicMagic magic;

        private RelicForm form = RelicForm.Hilt;
        private RelicForm previousForm = RelicForm.Hilt;
        private bool physicsSwitched = true;
        private bool settled = true;
        private float transformStart = -10f;
        private float lastPressTime = -10f;

        private Light glowLight;
        private AudioSource audioSource;
        private LineRenderer ring;

        private Delegate heldActionHandler;
        private EventInfo heldActionEvent;

        public RelicForm Form => form;

        public void Init(Item item)
        {
            this.item = item;
            try
            {
                rig = new RelicRig(item.transform);
                rig.Build();
            }
            catch (Exception e)
            {
                rig = null;
                Debug.LogError(MadluRelicScript.LogTag + "Building the relic's forms failed; it will act as a plain sword. " + e);
            }
            magic = new RelicMagic(item);
            CreateEffects();
            SubscribeToButton();
            ApplyFormNow(RelicForm.Hilt);
            Debug.Log(MadluRelicScript.LogTag + "Relic spawned in Hilt form.");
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
                heldActionEvent = item.GetType().GetEvent("OnHeldActionEvent", BindingFlags.Public | BindingFlags.Instance);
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
                if (RelicUnlocks.IsUnlocked((RelicForm)next)) break;
            }
            if (next == (int)form)
            {
                // Nothing else unlocked yet: a short low fizzle instead of a transformation.
                if (audioSource != null && audioSource.clip != null)
                {
                    audioSource.pitch = 0.45f;
                    audioSource.Play();
                }
                Debug.Log(MadluRelicScript.LogTag + "No other forms unlocked yet; unlock them at the Obelisk.");
                return;
            }
            BeginTransform((RelicForm)next);
        }

        private void BeginTransform(RelicForm newForm)
        {
            // Pressed again mid-transform: continue from whichever form is showing.
            previousForm = Transforming && (Time.time - transformStart) / TransformSeconds < 0.5f ? previousForm : form;
            form = newForm;
            transformStart = Time.time;
            physicsSwitched = false;
            settled = false;
            RelicFormStyle style = RelicFormStyle.Of(newForm);
            if (audioSource != null && audioSource.clip != null)
            {
                audioSource.pitch = style.pitch;
                audioSource.Play();
            }
            Debug.Log(MadluRelicScript.LogTag + "Transforming to " + style.name + " (" + style.element + ").");
        }

        private bool Transforming => Time.time - transformStart < TransformSeconds;

        private void ApplyFormNow(RelicForm newForm)
        {
            form = previousForm = newForm;
            physicsSwitched = true;
            settled = true;
            if (rig != null && rig.Ready)
            {
                rig.ShowForm(newForm, 1f);
                rig.ApplyPhysics(newForm);
                rig.RetargetImbueVisuals(newForm);
            }
            magic.SetForm(newForm);
            if (glowLight != null) glowLight.color = RelicFormStyle.Of(newForm).glow;
        }

        private void Update()
        {
            float t = (Time.time - transformStart) / TransformSeconds;
            if (t >= 0f && t < 1f)
            {
                // First half: old form pulls back into the hilt. Second half: new form extends.
                if (rig != null && rig.Ready)
                {
                    if (t < 0.5f) rig.ShowForm(previousForm, Smooth(1f - t * 2f));
                    else rig.ShowForm(form, Smooth(t * 2f - 1f));
                }
                if (!physicsSwitched && t >= 0.5f)
                {
                    physicsSwitched = true;
                    if (rig != null && rig.Ready)
                    {
                        rig.ApplyPhysics(form);
                        rig.RetargetImbueVisuals(form);
                    }
                    magic.SetForm(form);
                }
                UpdateFlash(t);
            }
            else if (!settled)
            {
                // Animation finished: show the full form, and make sure physics and
                // magic switched even if a frame was skipped past the midpoint.
                settled = true;
                if (!physicsSwitched) ApplyFormNow(form);
                else if (rig != null && rig.Ready) rig.ShowForm(form, 1f);
                previousForm = form;
                UpdateFlash(1f);
            }
            magic.Update();
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // ---------------------------------------------------------------- effects

        private void CreateEffects()
        {
            Transform anchor = rig != null && rig.ModelRoot != null ? rig.ModelRoot : transform;

            GameObject lightObject = new GameObject("MadluRelicGlowLight");
            lightObject.transform.SetParent(anchor, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            glowLight = lightObject.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.range = 1.2f;
            glowLight.intensity = 0.5f;
            glowLight.shadows = LightShadows.None;

            audioSource = lightObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.volume = 0.8f;
            audioSource.clip = TransformSound.Create();

            GameObject ringObject = new GameObject("MadluRelicRing");
            ringObject.transform.SetParent(anchor, false);
            ringObject.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            ring = ringObject.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = 48;
            ring.widthMultiplier = 0.012f;
            ring.sharedMaterial = RelicMaterials.Glow(new System.Collections.Generic.List<Renderer>(GetComponentsInChildren<Renderer>(true)));
            ring.enabled = false;
        }

        private void UpdateFlash(float t)
        {
            Color glow = RelicFormStyle.Of(form).glow;
            if (glowLight != null)
            {
                glowLight.color = glow;
                glowLight.intensity = 0.5f + 3.5f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            }
            if (ring == null) return;
            bool active = t > 0f && t < 1f;
            ring.enabled = active;
            if (!active) return;
            float radius = Mathf.Lerp(0.03f, 0.4f, t);
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            Color c = glow;
            c.a = 1f - t;
            ring.startColor = ring.endColor = c;
        }
    }
}
