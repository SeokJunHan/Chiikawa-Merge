// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.IOS
{
    /// <summary>
    /// Common interface for iOS monitor status payloads.
    /// </summary>
    /// <seealso cref="GUPS.AntiCheat.Monitor.IOS.IOSPackageSourceMonitor"/>
    public interface IIOSStatus : IWatchedSubject
    {
        /// <summary>
        /// Whether the data could not be retrieved.
        /// </summary>
        bool FailedToRetrieveData { get; }
    }
}
