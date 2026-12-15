using UnityEngine;

namespace MadluRelic
{
    public enum RelicForm
    {
        Hilt = 0,
        Sword = 1,
        Staff = 2,
        Spear = 3,
        Trident = 4,
    }

    /// <summary>What each form looks and sounds like. Cycle order is the enum order.</summary>
    public struct RelicFormStyle
    {
        public string name;
        public string element;
        public Color tint;
        public Color glow;
        public float pitch;

        public static readonly RelicFormStyle[] All =
        {
            new RelicFormStyle { name = "Hilt",    element = "Lightning",     tint = new Color(0.85f, 0.88f, 1.00f), glow = new Color(0.55f, 0.75f, 1.00f), pitch = 1.30f },
            new RelicFormStyle { name = "Sword",   element = "Fire",          tint = new Color(0.85f, 0.12f, 0.10f), glow = new Color(1.00f, 0.35f, 0.08f), pitch = 1.00f },
            new RelicFormStyle { name = "Staff",   element = "Gravity",       tint = new Color(0.55f, 0.58f, 0.66f), glow = new Color(0.30f, 0.30f, 1.00f), pitch = 0.70f },
            new RelicFormStyle { name = "Spear",   element = "Shadow",        tint = new Color(0.06f, 0.06f, 0.08f), glow = new Color(0.15f, 0.45f, 1.00f), pitch = 0.85f },
            new RelicFormStyle { name = "Trident", element = "Water / Storm", tint = new Color(0.10f, 0.40f, 0.85f), glow = new Color(0.20f, 0.85f, 1.00f), pitch = 1.15f },
        };

        public static RelicFormStyle Of(RelicForm form) => All[(int)form];
    }
}
