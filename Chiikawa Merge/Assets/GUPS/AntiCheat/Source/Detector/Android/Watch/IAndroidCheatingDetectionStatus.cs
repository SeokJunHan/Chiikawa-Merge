// System
using System;
using System.Collections.Generic;

namespace GUPS.AntiCheat.Detector.Android
{
    /// <summary>
    /// Android cheating type for a detection.
    /// </summary>
    public interface IAndroidCheatingDetectionStatus : ICheatingDetectionStatus
    {
        /// <summary>
        /// Kind of cheating found.
        /// </summary>
        EAndroidCheatingType AndroidCheatingType { get; }

        /// <summary>
        /// Blacklisted package names found installed. Empty when this report is not an installed-app check.
        /// </summary>
        IReadOnlyList<String> Applications { get; }
    }
}
