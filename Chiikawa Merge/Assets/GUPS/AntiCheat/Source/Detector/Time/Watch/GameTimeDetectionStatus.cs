// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Detector;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Time;

namespace GUPS.AntiCheat.Detector
{
    /// <summary>
    /// Game-clock detection: whether Unity's clock drifted and whether fixed delta time was rewritten.
    /// </summary>
    public struct GameTimeDetectionStatus : ICheatingDetectionStatus
    {
        /// <inheritdoc/>
        public ECheatType CheatType => ECheatType.GameTime;

        /// <summary>
        /// Gets the probability that the reported threat is a false positive, in the range <c>[0.0, 1.0]</c>.
        /// </summary>
        public float PossibilityOfFalsePositive { get; private set; }

        /// <summary>
        /// Gets the threat rating reported with this detection. Higher values denote greater perceived threats.
        /// </summary>
        public uint ThreatRating { get; private set; }

        /// <summary>
        /// Gets the classified drift of Unity's clock. <see cref="EGameTimeDeviation.None"/> when only fixed delta time was tampered.
        /// </summary>
        public EGameTimeDeviation Deviation { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the window confirmed a speed hack on <c>deltaTime</c>.
        /// </summary>
        public bool DeltaTimeCheating { get; private set; }

        /// <summary>
        /// Gets a value indicating whether <c>fixedDeltaTime</c> was rewritten.
        /// </summary>
        public bool FixedDeltaTimeCheating { get; private set; }

        /// <summary>
        /// Creates a new <see cref="GameTimeDetectionStatus"/>.
        /// </summary>
        /// <param name="_PossibilityOfFalsePositive">The false-positive likelihood in the range <c>[0.0, 1.0]</c>.</param>
        /// <param name="_ThreatRating">The threat rating reported with the detection.</param>
        /// <param name="_Deviation">The classified drift of Unity's clock.</param>
        /// <param name="_DeltaTimeCheating">Whether the window confirmed a speed hack on <c>deltaTime</c>.</param>
        /// <param name="_FixedDeltaTimeCheating">Whether <c>fixedDeltaTime</c> was rewritten.</param>
        public GameTimeDetectionStatus(float _PossibilityOfFalsePositive, uint _ThreatRating, EGameTimeDeviation _Deviation, bool _DeltaTimeCheating, bool _FixedDeltaTimeCheating)
        {
            this.PossibilityOfFalsePositive = _PossibilityOfFalsePositive;
            this.ThreatRating = _ThreatRating;
            this.Deviation = _Deviation;
            this.DeltaTimeCheating = _DeltaTimeCheating;
            this.FixedDeltaTimeCheating = _FixedDeltaTimeCheating;
        }
    }
}
