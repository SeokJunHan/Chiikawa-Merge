// System
using System;

namespace GUPS.AntiCheat.Detector.InstallSource
{
    /// <summary>
    /// Default <see cref="IPackageSourceDetectionStatus"/> implementation.
    /// </summary>
    public struct PackageSourceDetectionStatus : IPackageSourceDetectionStatus
    {
        /// <inheritdoc/>
        public ECheatType CheatType => ECheatType.InstallSource;

        /// <summary>
        /// Gets the probability that the reported threat is a false positive, in the range <c>[0.0, 1.0]</c>.
        /// </summary>
        public float PossibilityOfFalsePositive { get; private set; }

        /// <summary>
        /// Gets the threat rating reported with this detection. Higher values denote greater perceived threats.
        /// </summary>
        public uint ThreatRating { get; private set; }

        /// <inheritdoc/>
        public EInstallSourcePlatform Platform { get; private set; }

        /// <inheritdoc/>
        public bool MonitorFailedToRetrieveData { get; private set; }

        /// <inheritdoc/>
        public String SourceName { get; private set; }

        /// <inheritdoc/>
        public String SourceIdentifier { get; private set; }

        /// <summary>
        /// Creates a new <see cref="PackageSourceDetectionStatus"/>.
        /// </summary>
        /// <param name="_PossibilityOfFalsePositive">The false-positive likelihood in the range <c>[0.0, 1.0]</c>.</param>
        /// <param name="_ThreatRating">The threat rating reported with the detection.</param>
        /// <param name="_Platform">The platform whose install source was rejected.</param>
        /// <param name="_MonitorFailedToRetrieveData">Whether the source monitor failed to retrieve its data.</param>
        /// <param name="_SourceName">The recognized source name. A null value is stored as an empty string.</param>
        /// <param name="_SourceIdentifier">The raw source identifier. A null value is stored as an empty string.</param>
        public PackageSourceDetectionStatus(float _PossibilityOfFalsePositive, uint _ThreatRating, EInstallSourcePlatform _Platform, bool _MonitorFailedToRetrieveData, String _SourceName, String _SourceIdentifier)
        {
            this.PossibilityOfFalsePositive = _PossibilityOfFalsePositive;
            this.ThreatRating = _ThreatRating;
            this.Platform = _Platform;
            this.MonitorFailedToRetrieveData = _MonitorFailedToRetrieveData;
            this.SourceName = _SourceName ?? String.Empty;
            this.SourceIdentifier = _SourceIdentifier ?? String.Empty;
        }
    }
}
