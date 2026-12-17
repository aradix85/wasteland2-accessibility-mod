namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>The game's text boxes.</summary>
    public static class InputFields
    {
        private static readonly PrivateField<UIInput, string> Text = new PrivateField<UIInput, string>("mValue");

        /// <summary>Changes the text without the box telling its screen, which would save or submit at once.</summary>
        public static void SetSilently(this UIInput input, string text)
        {
            Text.Set(input, text);
            input.UpdateLabel();
        }
    }
}
