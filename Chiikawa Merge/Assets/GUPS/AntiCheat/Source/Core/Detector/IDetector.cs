// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;
using GUPS.AntiCheat.Core.Threat;

// GUPS - AntiCheat
using GUPS.AntiCheat.Detector;

namespace GUPS.AntiCheat.Core.Detector
{
    /// <summary>
    /// Watches one or more <see cref="IWatchedSubject"/>s for possible cheating.
    /// </summary>
    /// <remarks>
    /// Combines two roles: observer of watched subjects (<see cref="IWatcher{T}"/>) and threat-rated source
    /// (<see cref="IThreatRated"/>). The status a detector publishes is declared by <see cref="IDetector{TDetectionStatus}"/>.
    /// </remarks>
    /// <seealso cref="GUPS.AntiCheat.AntiCheatMonitor"/>
    public interface IDetector : IWatcher<IWatchedSubject>, IThreatRated
    {
        /// <summary>
        /// Gets the human-readable name of the detector.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets a value indicating whether the detector is supported on the current platform.
        /// </summary>
        bool IsSupported { get; }

        /// <summary>
        /// Gets or sets a value indicating whether the detector is active and currently watching for cheating.
        /// </summary>
        bool IsActive { get; set; }

        /// <summary>
        /// Gets a value indicating whether the detector has observed possible cheating activity.
        /// </summary>
        bool PossibleCheatingDetected { get; }
    }

    /// <summary>
    /// A detector that publishes one kind of <see cref="ICheatingDetectionStatus"/> to its observers.
    /// </summary>
    /// <typeparam name="TDetectionStatus">The status type pushed to subscribers. Must be a reference type.</typeparam>
    public interface IDetector<out TDetectionStatus> : IDetector, IWatchAble<TDetectionStatus>
        where TDetectionStatus : class, ICheatingDetectionStatus
    {
        // Members from IWatchAble<TDetectionStatus>:
        // - IDisposable Subscribe(IObserver<T> observer)
        // - void Dispose()
    }
}
