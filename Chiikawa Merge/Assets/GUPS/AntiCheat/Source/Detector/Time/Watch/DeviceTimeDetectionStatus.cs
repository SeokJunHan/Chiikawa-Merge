// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Detector;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Time;

namespace GUPS.AntiCheat.Detector
{
    /// <summary>
    /// Device-clock detection: which check moved, and how far the clock sits from its reference.
    /// </summary>
    public struct DeviceTimeDetectionStatus : ICheatingDetectionStatus
    {
        /// <inheritdoc/>
        public ECheatType CheatType => ECheatType.DeviceTime;

        /// <summary>
        /// Gets the probability that the reported threat is a false positive, in the range <c>[0.0, 1.0]</c>.
        /// </summary>
        public float PossibilityOfFalsePositive { get; private set; }

        /// <summary>
        /// Gets the threat rating reported with this detection. Higher values denote greater perceived threats.
        /// </summary>
        public uint ThreatRating { get; private set; }

        /// <summary>
        /// Gets the check that produced this detection.
        /// </summary>
        public EDeviceTimeCheck Check { get; private set; }

        /// <summary>
        /// Gets how the device clock compared with that check's reference.
        /// </summary>
        public EDeviceTimeDeviation Deviation { get; private set; }

        /// <summary>
        /// Creates a new <see cref="DeviceTimeDetectionStatus"/>.
        /// </summary>
        /// <param name="_PossibilityOfFalsePositive">The false-positive likelihood in the range <c>[0.0, 1.0]</c>.</param>
        /// <param name="_ThreatRating">The threat rating reported with the detection.</param>
        /// <param name="_Check">The check that produced this detection.</param>
        /// <param name="_Deviation">How the device clock compared with that check's reference.</param>
        public DeviceTimeDetectionStatus(float _PossibilityOfFalsePositive, uint _ThreatRating, EDeviceTimeCheck _Check, EDeviceTimeDeviation _Deviation)
        {
            this.PossibilityOfFalsePositive = _PossibilityOfFalsePositive;
            this.ThreatRating = _ThreatRating;
            this.Check = _Check;
            this.Deviation = _Deviation;
        }
    }
}
