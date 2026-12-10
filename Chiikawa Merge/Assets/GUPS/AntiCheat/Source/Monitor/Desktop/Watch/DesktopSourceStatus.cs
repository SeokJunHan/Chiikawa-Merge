// System
using System;

namespace GUPS.AntiCheat.Monitor.Desktop
{
    /// <summary>
    /// Status payload produced by <see cref="DesktopPackageSourceMonitor"/> identifying the store that installed the
    /// desktop build.
    /// </summary>
    public struct DesktopSourceStatus : IDesktopStatus
    {
        /// <inheritdoc/>
        public bool FailedToRetrieveData { get; private set; }

        /// <summary>
        /// Gets the recognized app store, or <see cref="EDesktopAppStore.Unknown"/> when no single store matched.
        /// </summary>
        public EDesktopAppStore AppStoreSource { get; private set; }

        /// <summary>
        /// Gets the raw installation-source identifier: a short marker for <see cref="AppStoreSource"/>, or an empty
        /// string when nothing matched. An ambiguous pass stores <c>ambiguous: Steam, GOG</c> while
        /// <see cref="AppStoreSource"/> stays <see cref="EDesktopAppStore.Unknown"/>. Never a full path.
        /// </summary>
        public String AppStoreSourceIdentifier { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DesktopSourceStatus"/> struct.
        /// </summary>
        /// <param name="_FailedToRetrieveData"><c>true</c> if the classification could not be run; otherwise <c>false</c>.</param>
        /// <param name="_Source">The recognized app store, or <see cref="EDesktopAppStore.Unknown"/>.</param>
        /// <param name="_AppStoreSourceIdentifier">The raw installation-source identifier. A null value is stored as an empty string. Never a full path.</param>
        public DesktopSourceStatus(bool _FailedToRetrieveData, EDesktopAppStore _Source, String _AppStoreSourceIdentifier)
        {
            this.FailedToRetrieveData = _FailedToRetrieveData;
            this.AppStoreSource = _Source;
            this.AppStoreSourceIdentifier = _AppStoreSourceIdentifier ?? String.Empty;
        }
    }
}
