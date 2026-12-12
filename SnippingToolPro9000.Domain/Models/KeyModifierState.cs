namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// Which modifier keys are held while a key goes down.
    /// </summary>
    public readonly record struct KeyModifierState(bool Control, bool Shift, bool Alt, bool Win)
    {
        public bool Any => Control || Shift || Alt || Win;
    }
}
