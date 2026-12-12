namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// <see cref="IClock"/> backed by the machine clock.
    /// </summary>
    public sealed class SystemClock : IClock
    {
        public DateTime Now => DateTime.Now;
    }
}
