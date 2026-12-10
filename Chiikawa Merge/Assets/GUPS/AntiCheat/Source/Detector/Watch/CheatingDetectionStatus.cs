namespace GUPS.AntiCheat.Detector
{
    /// <summary>
    /// Detection status for a report whose only values are the cheat type, the false-positive likelihood and the threat rating.
    /// </summary>
    public struct CheatingDetectionStatus : ICheatingDetectionStatus
    {
        /// <inheritdoc/>
        public ECheatType CheatType { get; private set; }

        /// <summary>
        /// Gets the probability that the reported threat is a false positive, in the range <c>[0.0, 1.0]</c>.
        /// </summary>
        public float PossibilityOfFalsePositive { get; private set; }

        /// <summary>
        /// Gets the threat rating reported with this detection. Higher values denote greater perceived threats.
        /// </summary>
        public uint ThreatRating { get; private set; }

        /// <summary>
        /// Creates a new <see cref="CheatingDetectionStatus"/> with the given cheat type, false-positive likelihood and threat rating.
        /// </summary>
        /// <param name="_CheatType">The kind of cheating this detection reports.</param>
        /// <param name="_PossibilityOfFalsePositive">The false-positive likelihood in the range <c>[0.0, 1.0]</c>.</param>
        /// <param name="_ThreatRating">The threat rating reported with the detection.</param>
        public CheatingDetectionStatus(ECheatType _CheatType, float _PossibilityOfFalsePositive, uint _ThreatRating)
        {
            this.CheatType = _CheatType;
            this.PossibilityOfFalsePositive = _PossibilityOfFalsePositive;
            this.ThreatRating = _ThreatRating;
        }
    }
}
