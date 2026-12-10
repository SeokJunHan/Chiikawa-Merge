// System
using System;
using System.Collections.Generic;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Android
{
    /// <summary>
    /// Blacklisted apps found on the device.
    /// </summary>
    public struct AndroidInstalledApplicationStatus : IAndroidStatus
    {
        /// <inheritdoc/>
        public bool FailedToRetrieveData { get; private set; }

        /// <summary>
        /// Blacklisted package names that are installed.
        /// </summary>
        public List<String> Applications { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AndroidInstalledApplicationStatus"/> struct.
        /// </summary>
        /// <param name="_FailedToRetrieveData"><c>true</c> if the list could not be retrieved; otherwise <c>false</c>.</param>
        /// <param name="_Applications">The matching installed package names, or an empty list on failure.</param>
        public AndroidInstalledApplicationStatus(bool _FailedToRetrieveData, List<String> _Applications)
        {
            this.FailedToRetrieveData = _FailedToRetrieveData;
            this.Applications = _Applications;
        }
    }
}