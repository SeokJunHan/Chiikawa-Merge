namespace GUPS.AntiCheat.Detector.IOS
{
    /// <summary>
    /// Jailbreak detection result.
    /// </summary>
    public struct IOSJailbreakDetectionStatus : IIOSJailbreakDetectionStatus
    {
        /// <inheritdoc/>
        public ECheatType CheatType => ECheatType.Jailbreak;

        /// <summary>
        /// False-positive likelihood, from 0 to 1.
        /// </summary>
        public float PossibilityOfFalsePositive { get; private set; }

        /// <summary>
        /// Threat rating sent with this detection.
        /// </summary>
        public uint ThreatRating { get; private set; }

        /// <summary>
        /// Kind of evidence found.
        /// </summary>
        public EIOSJailbreakType JailbreakType { get; private set; }

        /// <summary>
        /// Short description of what was found. May be empty.
        /// </summary>
        public string Evidence { get; private set; }

        /// <summary>
        /// Creates a new <see cref="IOSJailbreakDetectionStatus"/> with the given fields.
        /// </summary>
        /// <param name="_PossibilityOfFalsePositive">The false-positive likelihood in the range <c>[0.0, 1.0]</c>.</param>
        /// <param name="_ThreatRating">The threat rating reported with the detection.</param>
        /// <param name="_JailbreakType">The type of jailbreak evidence detected on iOS.</param>
        /// <param name="_Evidence">A short human readable evidence string. May be <c>null</c> or empty.</param>
        public IOSJailbreakDetectionStatus(float _PossibilityOfFalsePositive, uint _ThreatRating, EIOSJailbreakType _JailbreakType, string _Evidence)
        {
            this.PossibilityOfFalsePositive = _PossibilityOfFalsePositive;
            this.ThreatRating = _ThreatRating;
            this.JailbreakType = _JailbreakType;
            this.Evidence = _Evidence ?? string.Empty;
        }
    }
}
