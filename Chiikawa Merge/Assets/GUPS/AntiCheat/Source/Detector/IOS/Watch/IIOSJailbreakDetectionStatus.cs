namespace GUPS.AntiCheat.Detector.IOS
{
    /// <summary>
    /// Jailbreak type and evidence for a detection.
    /// </summary>
    public interface IIOSJailbreakDetectionStatus : ICheatingDetectionStatus
    {
        /// <summary>
        /// Gets the type of jailbreak evidence detected on the device.
        /// </summary>
        EIOSJailbreakType JailbreakType { get; }

        /// <summary>
        /// Short description of what was found. May be empty.
        /// </summary>
        string Evidence { get; }
    }
}
