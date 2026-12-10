// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Desktop
{
    /// <summary>
    /// Common interface for desktop monitor status payloads.
    /// </summary>
    /// <seealso cref="DesktopPackageSourceMonitor"/>
    public interface IDesktopStatus : IWatchedSubject
    {
        /// <summary>
        /// Gets a value indicating whether the underlying data point could not be retrieved.
        /// </summary>
        bool FailedToRetrieveData { get; }
    }
}
