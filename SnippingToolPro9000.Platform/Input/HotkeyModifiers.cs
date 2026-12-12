namespace SnippingToolPro9000.Platform.Input
{
    /// <summary>
    /// Modifier flags for <see cref="GlobalHotkeyManager"/> (values match RegisterHotKey).
    /// </summary>
    [Flags]
    public enum HotkeyModifiers : uint
    {
        None = 0,
        Alt = 0x1,
        Control = 0x2,
        Shift = 0x4,
        Win = 0x8,
    }
}
