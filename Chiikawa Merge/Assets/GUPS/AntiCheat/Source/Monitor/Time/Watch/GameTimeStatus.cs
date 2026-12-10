// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Speed of Unity's clock relative to real time.
    /// </summary>
    public struct GameTimeStatus : IWatchedSubject
    {
        /// <summary>
        /// Gets the classified deviation of Unity's clock from real time.
        /// </summary>
        public EGameTimeDeviation Deviation { get; private set; }

        /// <summary>
        /// Unity elapsed divided by real elapsed. 1 is real speed.
        /// </summary>
        public float SpeedFactor { get; private set; }

        /// <summary>
        /// Reference seconds at this report. Zero when there is no reference clock.
        /// </summary>
        public double ReferenceElapsed { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="GameTimeStatus"/> struct.
        /// </summary>
        /// <param name="_Deviation">The classified deviation of Unity's clock from real time.</param>
        /// <param name="_SpeedFactor">Elapsed Unity time divided by elapsed real time (1.0 = real speed).</param>
        /// <param name="_ReferenceElapsed">Reference clock elapsed seconds at this report. Zero when there is no reference clock.</param>
        public GameTimeStatus(EGameTimeDeviation _Deviation, float _SpeedFactor, double _ReferenceElapsed = 0.0)
        {
            this.Deviation = _Deviation;
            this.SpeedFactor = _SpeedFactor;
            this.ReferenceElapsed = _ReferenceElapsed;
        }
    }
}
