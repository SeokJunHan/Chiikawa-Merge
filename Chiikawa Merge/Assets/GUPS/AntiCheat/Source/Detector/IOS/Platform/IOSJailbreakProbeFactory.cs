namespace GUPS.AntiCheat.Detector.IOS.Platform
{
    /// <summary>
    /// Returns the jailbreak probe for the current platform.
    /// </summary>
    public static class IOSJailbreakProbeFactory
    {
        /// <summary>
        /// The cached probe.
        /// </summary>
        private static IIOSJailbreakProbe cached;

        /// <summary>
        /// Returns the cached probe.
        /// </summary>
        /// <returns>The cached probe instance.</returns>
        public static IIOSJailbreakProbe Get()
        {
            if (cached != null)
            {
                return cached;
            }

#if UNITY_IOS && !UNITY_EDITOR
            cached = new IOSJailbreakProbeNative();
#else
            cached = new NoOpIOSJailbreakProbe();
#endif

            return cached;
        }
    }
}
