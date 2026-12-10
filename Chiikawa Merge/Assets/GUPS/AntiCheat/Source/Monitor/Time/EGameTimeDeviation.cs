namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// How far Unity's clock has drifted from real time.
    /// </summary>
    public enum EGameTimeDeviation : byte
    {
        /// <summary>
        /// No deviation detected.
        /// </summary>
        None = 0,

        /// <summary>
        /// Unity's clock has effectively stopped.
        /// </summary>
        Stopped = 1,

        /// <summary>
        /// Unity's clock is running slower than the reference.
        /// </summary>
        SlowedDown = 2,

        /// <summary>
        /// Unity's clock is running faster than the reference.
        /// </summary>
        SpedUp = 3
    }
}
