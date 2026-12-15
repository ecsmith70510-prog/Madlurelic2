using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// The look of each form, built from MeshKit shapes. Coordinates are in
    /// metres, with the hand's grip at the origin and +Y pointing toward the tip.
    /// Each form has three material slots: metal, accent and glow.
    /// </summary>
    public static class RelicModels
    {
        public struct FormMeshes
        {
            public Mesh metal, accent, glow;
            /// <summary>Distance from the grip to the striking tip; 0 means no blade.</summary>
            public float reach;
            /// <summary>How far the shaft extends behind the hand.</summary>
            public float tail;
            public Color metalColor, accentColor, glowColor;
        }

        public static FormMeshes Build(RelicForm form)
        {
            switch (form)
            {
                case RelicForm.Sword: return Sword();
                case RelicForm.Staff: return Staff();
                case RelicForm.Spear: return Spear();
                case RelicForm.Trident: return Trident();
                default: return Hilt();
            }
        }

        // Shared handle: wrapped grip, guard, pommel and a small glowing gem.
        private static void AddHilt(MeshKit metal, MeshKit accent, MeshKit glow, float guardWidth)
        {
            accent.Cylinder(-0.12f, 0.12f, 0.018f, 0.017f, 8);
            for (int i = 0; i < 4; i++)
            {
                float y = -0.09f + i * 0.06f;
                metal.Cylinder(y - 0.004f, y + 0.004f, 0.0195f, 0.0195f, 8);
            }
            metal.Sphere(new Vector3(0f, -0.145f, 0f), 0.026f, 4, 8);
            metal.Box(new Vector3(0f, 0.132f, 0f), new Vector3(guardWidth, 0.022f, 0.034f));
            glow.Sphere(new Vector3(0f, 0.132f, 0.019f), 0.011f, 4, 6);
            glow.Sphere(new Vector3(0f, -0.145f, 0f), 0.012f, 4, 6);
        }

        private static FormMeshes Hilt()
        {
            MeshKit metal = new MeshKit(), accent = new MeshKit(), glow = new MeshKit();
            AddHilt(metal, accent, glow, 0.10f);
            // Lightning emitter: a short crystal prong where the blade would be.
            metal.Cylinder(0.143f, 0.17f, 0.016f, 0.010f, 6);
            glow.Cylinder(0.17f, 0.215f, 0.009f, 0f, 6);
            return Finish("Hilt", metal, accent, glow, 0.0f, 0.15f,
                new Color(0.75f, 0.77f, 0.82f), new Color(0.12f, 0.12f, 0.15f), new Color(0.55f, 0.75f, 1.00f));
        }

        private static FormMeshes Sword()
        {
            MeshKit metal = new MeshKit(), accent = new MeshKit(), glow = new MeshKit();
            AddHilt(metal, accent, glow, 0.13f);
            // Straight, slim red blade with a glowing fire fuller.
            metal.Blade(0.143f, 0.95f, 0.040f, 0.009f, 0.88f);
            glow.Box(new Vector3(0f, 0.50f, 0f), new Vector3(0.006f, 0.62f, 0.0105f));
            return Finish("Sword", metal, accent, glow, 0.95f, 0.15f,
                new Color(0.72f, 0.05f, 0.04f), new Color(0.10f, 0.08f, 0.08f), new Color(1.00f, 0.38f, 0.08f));
        }

        private static FormMeshes Staff()
        {
            MeshKit metal = new MeshKit(), accent = new MeshKit(), glow = new MeshKit();
            // Long dark silver shaft with blue bands.
            metal.Cylinder(-0.60f, 0.98f, 0.016f, 0.016f, 10);
            metal.Cylinder(-0.67f, -0.60f, 0.004f, 0.021f, 8);
            for (int i = 0; i < 7; i++)
            {
                float y = -0.50f + i * 0.22f;
                accent.Cylinder(y - 0.012f, y + 0.012f, 0.0185f, 0.0185f, 10);
            }
            accent.Cylinder(-0.13f, 0.13f, 0.0185f, 0.0185f, 10);
            // Head: forked mount holding a ring-shaped gravity core.
            metal.Cylinder(0.98f, 1.02f, 0.016f, 0.026f, 10);
            metal.Torus(new Vector3(0f, 1.135f, 0f), Vector3.forward, 0.105f, 0.012f, 24, 6);
            accent.Torus(new Vector3(0f, 1.135f, 0f), Vector3.forward, 0.128f, 0.005f, 24, 5);
            glow.Torus(new Vector3(0f, 1.135f, 0f), Vector3.right, 0.070f, 0.006f, 20, 5);
            glow.Sphere(new Vector3(0f, 1.135f, 0f), 0.040f, 6, 10);
            return Finish("Staff", metal, accent, glow, 1.25f, 0.67f,
                new Color(0.36f, 0.38f, 0.43f), new Color(0.12f, 0.22f, 0.70f), new Color(0.30f, 0.42f, 1.00f));
        }

        private static FormMeshes Spear()
        {
            MeshKit metal = new MeshKit(), accent = new MeshKit(), glow = new MeshKit();
            // Long, thin black shaft with glowing blue rings and lines.
            metal.Cylinder(-0.38f, 1.36f, 0.012f, 0.011f, 8);
            metal.Cylinder(-0.46f, -0.38f, 0.0f, 0.015f, 6);
            accent.Cylinder(-0.12f, 0.12f, 0.0135f, 0.0135f, 8);
            for (int i = 0; i < 6; i++)
            {
                float y = 0.22f + i * 0.2f;
                glow.Cylinder(y - 0.005f, y + 0.005f, 0.0135f, 0.0135f, 8);
            }
            glow.Box(new Vector3(0f, 0.75f, 0.0115f), new Vector3(0.003f, 1.0f, 0.002f));
            glow.Box(new Vector3(0f, 0.75f, -0.0115f), new Vector3(0.003f, 1.0f, 0.002f));
            // Long leaf-shaped head.
            metal.Cylinder(1.34f, 1.39f, 0.015f, 0.011f, 8);
            metal.Blade(1.38f, 1.68f, 0.048f, 0.011f, 0.75f);
            glow.Box(new Vector3(0f, 1.49f, 0f), new Vector3(0.004f, 0.16f, 0.0125f));
            return Finish("Spear", metal, accent, glow, 1.68f, 0.46f,
                new Color(0.035f, 0.035f, 0.045f), new Color(0.09f, 0.09f, 0.11f), new Color(0.15f, 0.50f, 1.00f));
        }

        private static FormMeshes Trident()
        {
            MeshKit metal = new MeshKit(), accent = new MeshKit(), glow = new MeshKit();
            // Blue shaft with silver Greek-style bands.
            metal.Cylinder(-0.42f, 1.20f, 0.014f, 0.014f, 10);
            metal.Cylinder(-0.50f, -0.42f, 0.006f, 0.019f, 8);
            accent.Cylinder(-0.12f, 0.12f, 0.0158f, 0.0158f, 10);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.30f + i * 0.24f;
                accent.Cylinder(y - 0.016f, y - 0.010f, 0.0165f, 0.0165f, 10);
                accent.Cylinder(y + 0.010f, y + 0.016f, 0.0165f, 0.0165f, 10);
            }
            // Crossbar and three prongs with barbed tips.
            metal.Cylinder(1.18f, 1.23f, 0.014f, 0.022f, 10);
            metal.Box(new Vector3(0f, 1.245f, 0f), new Vector3(0.20f, 0.028f, 0.026f));
            accent.Box(new Vector3(0f, 1.245f, 0f), new Vector3(0.205f, 0.008f, 0.028f));
            metal.Cylinder(1.25f, 1.47f, 0.010f, 0.009f, 8);
            metal.Cylinder(1.47f, 1.57f, 0.018f, 0.0f, 4);
            foreach (float x in new[] { -0.088f, 0.088f })
            {
                Vector3 side = new Vector3(x, 0f, 0f);
                metal.Cylinder(1.25f, 1.42f, 0.009f, 0.008f, 8, side);
                metal.Cylinder(1.42f, 1.50f, 0.015f, 0.0f, 4, side);
            }
            glow.Sphere(new Vector3(0f, 1.245f, 0.016f), 0.017f, 5, 8);
            glow.Sphere(new Vector3(0f, 1.245f, -0.016f), 0.017f, 5, 8);
            return Finish("Trident", metal, accent, glow, 1.57f, 0.50f,
                new Color(0.10f, 0.33f, 0.78f), new Color(0.82f, 0.86f, 0.92f), new Color(0.25f, 0.85f, 1.00f));
        }

        private static FormMeshes Finish(string name, MeshKit metal, MeshKit accent, MeshKit glow,
                                         float reach, float tail, Color metalColor, Color accentColor, Color glowColor)
        {
            return new FormMeshes
            {
                metal = metal.IsEmpty ? null : metal.Build("MadluRelic_" + name + "_Metal"),
                accent = accent.IsEmpty ? null : accent.Build("MadluRelic_" + name + "_Accent"),
                glow = glow.IsEmpty ? null : glow.Build("MadluRelic_" + name + "_Glow"),
                reach = reach,
                tail = tail,
                metalColor = metalColor,
                accentColor = accentColor,
                glowColor = glowColor,
            };
        }
    }
}
