namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Which check produced a device-time status or reading.
    /// </summary>
    public enum EDeviceTimeCheck : byte
    {
        /// <summary>
        /// Wall clock compared with the monotonic clock.
        /// </summary>
        Clock = 0,

        /// <summary>
        /// The comparison of the device wall clock with the time read from the internet server.
        /// </summary>
        Internet = 1,

        /// <summary>
        /// The comparison of the device wall clock with the trusted UTC saved from a previous session.
        /// </summary>
        Local = 2
    }
}
