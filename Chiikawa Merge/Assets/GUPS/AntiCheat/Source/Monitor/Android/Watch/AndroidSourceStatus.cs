// System
using System;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Android
{
    /// <summary>
    /// Installation source reported by the Android monitor.
    /// </summary>
    public struct AndroidSourceStatus : IAndroidStatus
    {
        /// <inheritdoc/>
        public bool FailedToRetrieveData { get; private set; }

        /// <summary>
        /// Recognized store, or unknown.
        /// </summary>
        public EAndroidAppStore AppStoreSource { get; private set; }

        /// <summary>
        /// Installer package name reported by the OS.
        /// </summary>
        public String AppStoreSourceIdentifier { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AndroidSourceStatus"/> struct.
        /// </summary>
        /// <param name="_FailedToRetrieveData"><c>true</c> if the installer could not be retrieved; otherwise <c>false</c>.</param>
        /// <param name="_Source">The recognized app store, or <see cref="EAndroidAppStore.Unknown"/>.</param>
        /// <param name="_AppStoreSourceIdentifier">The raw installer package name, or <c>null</c> on failure.</param>
        public AndroidSourceStatus(bool _FailedToRetrieveData, EAndroidAppStore _Source, String _AppStoreSourceIdentifier)
        {
            this.FailedToRetrieveData = _FailedToRetrieveData;
            this.AppStoreSource = _Source;
            this.AppStoreSourceIdentifier = _AppStoreSourceIdentifier;
        }
    }
}