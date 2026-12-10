// System
using System;
using System.Collections.Generic;

namespace GUPS.AntiCheat.Detector.Android
{
    /// <summary>
    /// Android cheating detection result.
    /// </summary>
    public struct AndroidCheatingDetectionStatus : IAndroidCheatingDetectionStatus
    {
        /// <summary>
        /// Gets the kind of cheating. Installed apps map to <see cref="ECheatType.UntrustedApplication"/> and package
        /// checks map to <see cref="ECheatType.Tampering"/>.
        /// </summary>
        public ECheatType CheatType
        {
            get
            {
                if (this.AndroidCheatingType == EAndroidCheatingType.DEVICE_INSTALLED_APPS)
                {
                    return ECheatType.UntrustedApplication;
                }

                if (this.AndroidCheatingType == EAndroidCheatingType.UNKNOWN)
                {
                    return ECheatType.Unknown;
                }

                return ECheatType.Tampering;
            }
        }

        /// <summary>
        /// False-positive likelihood, from 0 to 1.
        /// </summary>
        public float PossibilityOfFalsePositive { get; private set; }

        /// <summary>
        /// Threat rating sent with this detection.
        /// </summary>
        public uint ThreatRating { get; private set; }

        /// <summary>
        /// Kind of cheating found.
        /// </summary>
        public EAndroidCheatingType AndroidCheatingType { get; private set; }

        /// <summary>
        /// Whether the monitor could not read its data.
        /// </summary>
        public bool MonitorFailedToRetrieveData { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<String> Applications { get; private set; }

        /// <summary>
        /// Creates a new <see cref="AndroidCheatingDetectionStatus"/> with the given fields.
        /// </summary>
        /// <param name="_PossibilityOfFalsePositive">The false-positive likelihood in the range <c>[0.0, 1.0]</c>.</param>
        /// <param name="_ThreatRating">The threat rating reported with the detection.</param>
        /// <param name="_AndroidCheatingType">The type of cheating detected on the Android device.</param>
        /// <param name="_MonitorFailedToRetrieveData">Whether the source monitor failed to retrieve its data.</param>
        /// <param name="_Applications">Blacklisted package names found installed. Null or empty is stored as an empty list.</param>
        public AndroidCheatingDetectionStatus(float _PossibilityOfFalsePositive, uint _ThreatRating, EAndroidCheatingType _AndroidCheatingType, bool _MonitorFailedToRetrieveData, IReadOnlyList<String> _Applications = null)
        {
            this.PossibilityOfFalsePositive = _PossibilityOfFalsePositive;
            this.ThreatRating = _ThreatRating;
            this.AndroidCheatingType = _AndroidCheatingType;
            this.MonitorFailedToRetrieveData = _MonitorFailedToRetrieveData;
            this.Applications = CopyApplications(_Applications);
        }

        /// <summary>
        /// Copies package names so a later change to the source list does not change this status.
        /// </summary>
        /// <param name="_Applications">The package names to copy. Null is treated as empty.</param>
        /// <returns>A copy of the package names, or an empty list.</returns>
        private static IReadOnlyList<String> CopyApplications(IReadOnlyList<String> _Applications)
        {
            if (_Applications == null || _Applications.Count == 0)
            {
                return Array.Empty<String>();
            }

            String[] var_Copy = new String[_Applications.Count];

            for (int i = 0; i < _Applications.Count; i++)
            {
                var_Copy[i] = _Applications[i] ?? String.Empty;
            }

            return var_Copy;
        }
    }
}
