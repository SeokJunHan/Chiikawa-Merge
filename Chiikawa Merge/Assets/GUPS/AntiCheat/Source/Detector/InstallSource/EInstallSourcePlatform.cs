namespace GUPS.AntiCheat.Detector.InstallSource
{
    /// <summary>
    /// Platform that produced an install-source report.
    /// </summary>
    public enum EInstallSourcePlatform : byte
    {
        /// <summary>
        /// The platform could not be classified.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The report came from <see cref="GUPS.AntiCheat.Monitor.Android.AndroidPackageSourceMonitor"/>.
        /// </summary>
        Android = 1,

        /// <summary>
        /// The report came from <see cref="GUPS.AntiCheat.Monitor.IOS.IOSPackageSourceMonitor"/>.
        /// </summary>
        IOS = 2,

        /// <summary>
        /// The report came from <see cref="GUPS.AntiCheat.Monitor.Desktop.DesktopPackageSourceMonitor"/>.
        /// </summary>
        Desktop = 3,
    }
}
