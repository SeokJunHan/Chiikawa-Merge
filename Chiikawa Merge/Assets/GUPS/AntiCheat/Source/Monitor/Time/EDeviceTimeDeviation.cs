namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// How the device wall clock compares with its reference.
    /// </summary>
    public enum EDeviceTimeDeviation : byte
    {
        /// <summary>
        /// No deviation detected.
        /// </summary>
        None = 0,

        /// <summary>
        /// The wall clock has effectively stopped.
        /// </summary>
        Stopped = 1,

        /// <summary>
        /// The wall clock is behind the reference.
        /// </summary>
        Backward = 2,

        /// <summary>
        /// The wall clock is ahead of the reference.
        /// </summary>
        Forward = 3,

        /// <summary>
        /// The server certificate did not match the hash configured on the event monitor.
        /// </summary>
        Untrusted = 4
    }
}
