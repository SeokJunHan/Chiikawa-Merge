// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Wall time forgiven when the app returns and the reference clock was frozen.
    /// </summary>
    public struct DeviceTimeResumeGap : IWatchedSubject
    {
        /// <summary>
        /// Gets the forgiven wall-clock seconds, or zero when nothing was forgiven.
        /// </summary>
        public double GapSeconds { get; private set; }

        /// <summary>
        /// Gets whether the next internet read should ignore the minimum interval.
        /// </summary>
        public bool ForceInternetRead { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DeviceTimeResumeGap"/> struct.
        /// </summary>
        /// <param name="_GapSeconds">The forgiven wall-clock seconds, or zero.</param>
        /// <param name="_ForceInternetRead">Whether the internet read should ignore the minimum interval.</param>
        public DeviceTimeResumeGap(double _GapSeconds, bool _ForceInternetRead)
        {
            this.GapSeconds = _GapSeconds;
            this.ForceInternetRead = _ForceInternetRead;
        }
    }
}
