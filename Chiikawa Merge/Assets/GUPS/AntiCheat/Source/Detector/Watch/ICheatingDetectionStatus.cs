// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Detector;

namespace GUPS.AntiCheat.Detector
{
    /// <summary>
    /// Detection payload published by a detector: the kind of cheat, the false-positive likelihood and the threat rating.
    /// </summary>
    /// <remarks>
    /// Detector-specific structs implement this interface and add the values that matter for that detector, such as the
    /// install source or the measured input rate. Observers and <see cref="GUPS.AntiCheat.AntiCheatMonitor"/> receive
    /// the interface. A detector's Unity event receives the concrete struct.
    /// </remarks>
    public interface ICheatingDetectionStatus : IDetectorStatus
    {
        /// <summary>
        /// Gets the kind of cheating this detection reports.
        /// </summary>
        ECheatType CheatType { get; }
    }
}
