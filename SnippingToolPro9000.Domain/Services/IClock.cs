namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Supplies the current local time so time-dependent logic (file names) is deterministic in tests.
    /// </summary>
    public interface IClock
    {
        DateTime Now { get; }
    }
}
