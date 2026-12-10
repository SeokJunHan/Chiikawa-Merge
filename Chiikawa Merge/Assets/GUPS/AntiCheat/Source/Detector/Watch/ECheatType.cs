namespace GUPS.AntiCheat.Detector
{
    /// <summary>
    /// Kind of cheating reported by a detector.
    /// </summary>
    /// <remarks>
    /// Grouped by the kind of cheat. Each kind starts on a ten, and variants of that kind use the following values.
    /// </remarks>
    public enum ECheatType : byte
    {
        /// <summary>
        /// The type could not be classified.
        /// </summary>
        Unknown = 0,

        // General

        /// <summary>
        /// The anti-cheat monitor was removed. Reported by <see cref="GUPS.AntiCheat.Bootstrap"/>.
        /// </summary>
        MonitorRemoved = 10,

        // Memory

        /// <summary>
        /// A protected value was modified in memory. Reported by <see cref="GUPS.AntiCheat.Detector.PrimitiveCheatingDetector"/>.
        /// </summary>
        Memory = 20,

        // Time

        /// <summary>
        /// The device clock was manipulated. Reported by <see cref="GUPS.AntiCheat.Detector.DeviceTimeCheatingDetector"/>.
        /// </summary>
        DeviceTime = 30,

        /// <summary>
        /// The game clock was sped up, slowed, or stopped. Reported by <see cref="GUPS.AntiCheat.Detector.GameTimeCheatingDetector"/>.
        /// </summary>
        GameTime = 31,

        // Input

        /// <summary>
        /// An input was pressed at an inhuman rate. Reported by <see cref="GUPS.AntiCheat.Detector.Input.InputCheatingDetector"/>.
        /// </summary>
        Input = 40,

        // Process

        /// <summary>
        /// A debugger is attached to the process. Reported by <see cref="GUPS.AntiCheat.Detector.Desktop.DesktopDebuggerDetector"/>.
        /// </summary>
        Debugger = 50,

        /// <summary>
        /// A mod loader was injected into the process. Reported by <see cref="GUPS.AntiCheat.Detector.Desktop.DesktopModLoaderDetector"/>.
        /// </summary>
        ModLoader = 51,

        /// <summary>
        /// A second process of this game is already running on this machine. Reported by <see cref="GUPS.AntiCheat.Detector.Desktop.DesktopInstanceLockDetector"/>.
        /// </summary>
        MultipleInstances = 52,

        // Host

        /// <summary>
        /// The game is running inside a virtual machine. Reported by <see cref="GUPS.AntiCheat.Detector.Desktop.DesktopVirtualEnvironmentDetector"/>.
        /// </summary>
        VirtualEnvironment = 60,

        /// <summary>
        /// A blacklisted application is installed. Reported by <see cref="GUPS.AntiCheat.Detector.Android.AndroidDeviceCheatingDetector"/>.
        /// </summary>
        UntrustedApplication = 61,

        /// <summary>
        /// A jailbreak was detected. Reported by <see cref="GUPS.AntiCheat.Detector.IOS.IOSJailbreakDetector"/>.
        /// </summary>
        Jailbreak = 62,

        // Integrity

        /// <summary>
        /// The application was installed from a source that is not allowed. Reported by <see cref="GUPS.AntiCheat.Detector.InstallSource.PackageSourceDetector"/>.
        /// </summary>
        InstallSource = 70,

        /// <summary>
        /// The built application is not genuine. Reported by <see cref="GUPS.AntiCheat.Detector.Mobile.MobileGenuineDetector"/>.
        /// </summary>
        Genuine = 71,

        /// <summary>
        /// The application package was modified. Reported by <see cref="GUPS.AntiCheat.Detector.Android.AndroidPackageTamperingDetector"/>.
        /// </summary>
        Tampering = 72,
    }
}
