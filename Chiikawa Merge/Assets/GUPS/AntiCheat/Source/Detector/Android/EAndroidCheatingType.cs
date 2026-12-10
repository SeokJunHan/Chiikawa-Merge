namespace GUPS.AntiCheat.Detector.Android
{
    /// <summary>
    /// Kind of Android cheating.
    /// </summary>
    public enum EAndroidCheatingType : byte
    {
        /// <summary>
        /// The type could not be classified.
        /// </summary>
        UNKNOWN = 0,

        /// <summary>
        /// Kept so later values stay stable.
        /// </summary>
        PACKAGE_SOURCE = 1,

        /// <summary>
        /// The package hash does not match.
        /// </summary>
        PACKAGE_HASH = 2,

        /// <summary>
        /// The signing fingerprint does not match.
        /// </summary>
        PACKAGE_FINGERPRINT = 3,

        /// <summary>
        /// A native library is not allowed.
        /// </summary>
        PACKAGE_LIBRARY = 4,

        /// <summary>
        /// A blacklisted app is installed.
        /// </summary>
        DEVICE_INSTALLED_APPS = 10,
    }
}
