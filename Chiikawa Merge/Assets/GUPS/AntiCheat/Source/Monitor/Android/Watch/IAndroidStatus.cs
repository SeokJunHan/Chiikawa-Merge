// System
using System;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Android
{
    /// <summary>
    /// Common fields for Android monitor status.
    /// </summary>
    /// <seealso cref="GUPS.AntiCheat.Monitor.Android.AndroidPackageHashMonitor"/>
    public interface IAndroidStatus : IWatchedSubject
    {
        /// <summary>
        /// Whether the data could not be retrieved.
        /// </summary>
        bool FailedToRetrieveData { get; }
    }
}