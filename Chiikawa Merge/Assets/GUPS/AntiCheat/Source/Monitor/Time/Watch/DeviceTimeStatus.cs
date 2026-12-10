// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Device-clock classification from one check.
    /// </summary>
    public struct DeviceTimeStatus : IWatchedSubject
    {
        /// <summary>
        /// Gets the check that produced this status.
        /// </summary>
        public EDeviceTimeCheck Check { get; private set; }

        /// <summary>
        /// Gets the detected device-clock deviation of that check.
        /// </summary>
        public EDeviceTimeDeviation Deviation { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DeviceTimeStatus"/> struct.
        /// </summary>
        /// <param name="_Check">The check that produced this status.</param>
        /// <param name="_Deviation">The detected device-clock deviation.</param>
        public DeviceTimeStatus(EDeviceTimeCheck _Check, EDeviceTimeDeviation _Deviation)
        {
            this.Check = _Check;
            this.Deviation = _Deviation;
        }
    }
}
