namespace GUPS.AntiCheat.Detector.IOS
{
    /// <summary>
    /// Kind of jailbreak evidence.
    /// </summary>
    public enum EIOSJailbreakType : byte
    {
        /// <summary>
        /// The evidence could not be classified.
        /// </summary>
        UNKNOWN = 0,

        /// <summary>
        /// A jailbreak URL scheme can be opened.
        /// </summary>
        URL_SCHEME = 1,

        /// <summary>
        /// A jailbreak path was found on the device.
        /// </summary>
        SUSPICIOUS_PATH = 2,

        /// <summary>
        /// The app could write outside its sandbox.
        /// </summary>
        SANDBOX_VIOLATION = 3,

        /// <summary>
        /// A library-injection environment variable is set.
        /// </summary>
        DYLD_INJECTION = 5,

        /// <summary>
        /// A loaded library matches a known tweak.
        /// </summary>
        SUSPICIOUS_DYLIB = 6,
    }
}
