using System;
using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>Item module: attaches the transforming-weapon controller to every Madlu Relic.</summary>
    public class MadluRelicModule : ItemModule
    {
        public override void OnItemLoaded(Item item)
        {
            base.OnItemLoaded(item);
            MadluRelicController c = item.GetComponent<MadluRelicController>();
            if (c == null) c = item.gameObject.AddComponent<MadluRelicController>();
            c.Bind(item);
        }
    }

    public sealed class MadluRelicController : MonoBehaviour
    {
        private enum Phase { Idle, Retract, Extend }

        private Item item;
        private bool built;
        private MadluVisuals visuals;
        private GameObject grip;
        private readonly MadluForm[] forms = new MadluForm[5];
        private readonly List<Material> gripGlow = new List<Material>();
        private readonly List<Renderer> hiddenBase = new List<Renderer>();
        private Light light;
        private AudioSource audioSrc;

        private MadluMode current = MadluMode.Hilt;
        private MadluMode target = MadluMode.Hilt;
        private Phase phase = Phase.Idle;
        private float phaseT;
        private float flash;
        private bool prevA;
        private float obeliskDwell;
        private float nextObeliskCheck, nextArc, nextImbue;
        private bool warnedImbue;

        public void Bind(Item i)
        {
            item = i;
            if (!built) Build();
        }

        // ------------------------------------------------------------ build
        private void Build()
        {
            built = true;
            Material template = null;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (template == null && r.sharedMaterial != null && !(r is ParticleSystemRenderer))
                    template = r.sharedMaterial;
            }
            // Hide the base prefab's own meshes; its handles, rigidbody and damagers remain.
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                if (r.enabled && !(r is ParticleSystemRenderer)) { r.enabled = false; hiddenBase.Add(r); }

            visuals = new MadluVisuals(transform, template);
            grip = visuals.BuildGrip(out List<Material> g);
            gripGlow.AddRange(g);
            for (int i = 0; i < 5; i++)
            {
                forms[i] = visuals.Build((MadluMode)i, grip.transform);
                forms[i].Extend.SetActive(false);
            }
            SetLayerRecursively(grip, item != null ? item.gameObject.layer : gameObject.layer);

            light = new GameObject("MadluLight").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.type = LightType.Point; light.range = 2.5f; light.shadows = LightShadows.None;
            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.spatialBlend = 1f; audioSrc.playOnAwake = false; audioSrc.volume = 0.9f;

            ShowInstant(MadluMode.Hilt);
            Debug.Log("[MADLU] Relic built (mode Hilt).");
        }

        private static void SetLayerRecursively(GameObject g, int layer)
        {
            g.layer = layer;
            foreach (Transform t in g.transform) SetLayerRecursively(t.gameObject, layer);
        }

        private void ShowInstant(MadluMode m)
        {
            current = target = m;
            for (int i = 0; i < 5; i++)
            {
                bool on = i == (int)m;
                forms[i].Extend.SetActive(on);
                forms[i].Extend.transform.localScale = Vector3.one;
                foreach (Collider c in forms[i].Colliders) if (c) c.enabled = on;
            }
            ApplyImbue(m, true);
        }

        // ------------------------------------------------------------ update
        private void Update()
        {
            if (!built || item == null) return;
            float dt = Time.deltaTime;

            PollSwitchButton();
            PollObelisk();
            TickTransform(dt);
            TickGlow(dt);
            TickArcs();

            if (Time.time >= nextImbue && phase == Phase.Idle)
            {
                nextImbue = Time.time + 4f;
                ApplyImbue(current, false);
            }
        }

        private void PollSwitchButton()
        {
            RagdollHand hand = item.mainHandler;
            bool down = false;
            if (hand != null && hand.playerHand != null)
            {
                object ctl = hand.playerHand.controlHand;
                // A on the right controller, X on the left: the "alternate use" button.
                down = MadluReflect.GetBool(ctl, "alternateUsePressed");
            }
            if (down && !prevA && phase == Phase.Idle) Cycle();
            prevA = down;
        }

        private void Cycle()
        {
            MadluMode next = MadluSave.Next(current);
            if (next == current) { Buzz(0.3f); return; } // only Hilt unlocked
            StartTransform(next);
        }

        private void StartTransform(MadluMode next)
        {
            target = next; phase = Phase.Retract; phaseT = 0f;
            foreach (Collider c in forms[(int)current].Colliders) if (c) c.enabled = false;
            Play(next); Buzz(1f); flash = 1f;
        }

        private void TickTransform(float dt)
        {
            if (phase == Phase.Idle) return;
            phaseT += dt;
            if (phase == Phase.Retract)
            {
                float k = Mathf.Clamp01(phaseT / MadluConfig.RetractTime);
                SetY(forms[(int)current], Mathf.Lerp(1f, 0.001f, k * k));
                if (k >= 1f)
                {
                    forms[(int)current].Extend.SetActive(false);
                    current = target;
                    forms[(int)current].Extend.SetActive(true);
                    SetY(forms[(int)current], 0.001f);
                    foreach (Collider c in forms[(int)current].Colliders) if (c) c.enabled = true;
                    ApplyImbue(current, true);
                    phase = Phase.Extend; phaseT = 0f; flash = 1f; Buzz(0.7f);
                }
            }
            else
            {
                float k = Mathf.Clamp01(phaseT / MadluConfig.ExtendTime);
                SetY(forms[(int)current], EaseOutBack(k));
                if (k >= 1f) { SetY(forms[(int)current], 1f); phase = Phase.Idle; }
            }
        }

        private static void SetY(MadluForm f, float y)
        {
            f.Extend.transform.localScale = new Vector3(1f, Mathf.Max(0.001f, y), 1f);
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        private void TickGlow(float dt)
        {
            flash = Mathf.MoveTowards(flash, 0f, dt * 2.2f);
            Color c = MadluConfig.Primary(current);
            float mult = 2.5f + flash * 6f;
            foreach (Material m in forms[(int)current].Glow) MadluVisuals.SetEmission(m, c * mult);
            foreach (Material m in gripGlow) MadluVisuals.SetEmission(m, MadluConfig.Primary(MadluMode.Hilt) * (2f + flash * 4f));
            light.color = c;
            light.intensity = 0.7f + flash * 3.5f + (current == MadluMode.Hilt ? UnityEngine.Random.value * 0.4f : 0f);
            light.transform.position = forms[(int)current].Tip != null
                ? forms[(int)current].Tip.position : transform.position;
        }

        private void TickArcs()
        {
            if (current != MadluMode.Hilt || Time.time < nextArc) return;
            nextArc = Time.time + 0.04f;
            MadluForm f = forms[0];
            if (f.Arcs == null) return;
            foreach (LineRenderer lr in f.Arcs)
            {
                Vector3 end = new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), 0.25f + UnityEngine.Random.value * 0.2f,
                    UnityEngine.Random.Range(-0.2f, 0.2f));
                for (int i = 0; i < lr.positionCount; i++)
                {
                    float t = i / (float)(lr.positionCount - 1);
                    Vector3 p = Vector3.Lerp(new Vector3(0, 0.06f, 0), end, t);
                    if (i > 0 && i < lr.positionCount - 1) p += UnityEngine.Random.insideUnitSphere * 0.035f;
                    lr.SetPosition(i, p);
                }
            }
        }

        // ------------------------------------------------------------ damage
        private void OnCollisionEnter(Collision c)
        {
            if (!built || item == null || phase != Phase.Idle) return;
            RagdollHand hand = item.mainHandler;
            if (hand == null) return; // only deal damage while held
            bool mine = false;
            foreach (ContactPoint cp in c.contacts)
                if (forms[(int)current].Colliders.Contains(cp.thisCollider)) { mine = true; break; }
            if (!mine) return;
            if (MadluDamage.Hit(current, c, hand.creature)) Buzz(0.4f);
        }

        // ------------------------------------------------------------ obelisk
        private void PollObelisk()
        {
            if (Time.time < nextObeliskCheck) return;
            nextObeliskCheck = Time.time + 0.25f;
            bool held = item.mainHandler != null;
            if (held || !MadluObelisk.Contains(transform.position)) { obeliskDwell = 0f; return; }
            obeliskDwell += 0.25f;
            if (obeliskDwell < MadluConfig.ObeliskDwell) return;
            obeliskDwell = 0f;
            MadluMode? unlocked = MadluSave.UnlockNext();
            if (unlocked.HasValue)
            {
                Debug.Log("[MADLU] Obelisk unlocked: " + unlocked.Value);
                Play(unlocked.Value); flash = 1f;
            }
        }

        // ------------------------------------------------------------ helpers
        private void Play(MadluMode m)
        {
            if (audioSrc != null) audioSrc.PlayOneShot(MadluAudio.Transform(m));
        }

        private void Buzz(float strength)
        {
            RagdollHand hand = item.mainHandler;
            if (hand == null || hand.playerHand == null) return;
            object ctl = hand.playerHand.controlHand;
            if (!MadluReflect.TryCall(ctl, "HapticShort", strength))
                MadluReflect.TryCall(ctl, "Haptic", strength);
        }

        private void ApplyImbue(MadluMode m, bool force)
        {
            string id = MadluConfig.ImbueId(m);
            try
            {
                SpellCastCharge spell = Catalog.GetData<SpellCastCharge>(id);
                if (spell == null)
                {
                    if (!warnedImbue) Debug.LogWarning("[MADLU] No spell '" + id + "' for " + m + "; visuals only.");
                    warnedImbue = true; return;
                }
                foreach (ColliderGroup cg in item.colliderGroups)
                {
                    object imbue = MadluReflect.Get(cg, "imbue");
                    if (imbue == null) continue;
                    if (force) MadluReflect.TryCall(imbue, "SetEnergyInstant", 0f);
                    object max = MadluReflect.Get(imbue, "maxEnergy");
                    float amount = max is float ? (float)max : 100f;
                    MadluReflect.TryCall(imbue, "Transfer", spell, amount);
                }
            }
            catch (Exception e) { Debug.LogWarning("[MADLU] Imbue failed: " + e.Message); }
        }

        private void OnDestroy()
        {
            foreach (Renderer r in hiddenBase) if (r) r.enabled = true;
        }
    }
}
