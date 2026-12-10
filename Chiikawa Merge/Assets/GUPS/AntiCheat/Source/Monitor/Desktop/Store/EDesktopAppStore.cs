namespace GUPS.AntiCheat.Monitor.Desktop
{
    /// <summary>
    /// Desktop store that installed the running build, as classified by <see cref="DesktopPackageSourceMonitor"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Steam, Epic, and GOG are recognized on Windows, macOS, and Linux. <see cref="MicrosoftStore"/> is Windows
    /// only (the Microsoft Store and Xbox Game Pass for PC). macOS and Linux never report it.
    /// </para>
    /// <para>
    /// <see cref="Unknown"/> means no single store matched. That includes a direct download, a store this check does
    /// not recognize, an ambiguous install, and a check that could not be completed.
    /// </para>
    /// </remarks>
    public enum EDesktopAppStore : byte
    {
        /// <summary>
        /// The install source could not be classified.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The build is installed in a Steam library (<c>steamapps/common</c> plus a matching <c>appmanifest_*.acf</c>).
        /// </summary>
        Steam = 1,

        /// <summary>
        /// The build is installed by the Epic Games Launcher (install manifest plus an <c>.egstore</c> folder), or by
        /// Legendary or the Heroic Games Launcher (<c>installed.json</c>).
        /// </summary>
        Epic = 2,

        /// <summary>
        /// The build is installed by GOG (a <c>goggame-&lt;id&gt;.info</c> file written by Galaxy or a GOG installer).
        /// </summary>
        GOG = 3,

        /// <summary>
        /// The process is a Microsoft Store package, including Xbox Game Pass PC installs.
        /// </summary>
        MicrosoftStore = 4,
    }
}
