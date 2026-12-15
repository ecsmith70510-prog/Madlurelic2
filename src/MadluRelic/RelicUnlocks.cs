namespace MadluRelic
{
    /// <summary>
    /// Which forms can be selected. Hilt is always available.
    /// Test builds unlock every form; Obelisk progression will replace this.
    /// </summary>
    public static class RelicUnlocks
    {
        public static bool IsUnlocked(RelicForm form)
        {
            if (form == RelicForm.Hilt) return true;
            return true;
        }
    }
}
