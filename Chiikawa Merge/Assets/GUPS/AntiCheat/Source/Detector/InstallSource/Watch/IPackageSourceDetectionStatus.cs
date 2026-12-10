// System
using System;

namespace GUPS.AntiCheat.Detector.InstallSource
{
    /// <summary>
    /// Extends <see cref="ICheatingDetectionStatus"/> with the platform and install source that failed the allow list.
    /// </summary>
    public interface IPackageSourceDetectionStatus : ICheatingDetectionStatus
    {
        /// <summary>
        /// Gets the platform whose install source was rejected.
        /// </summary>
        EInstallSourcePlatform Platform { get; }

        /// <summary>
        /// Gets a value indicating whether the source monitor failed to retrieve its data.
        /// </summary>
        /// <remarks>
        /// On Android and iOS a retrieval failure is itself reported, with a higher false-positive chance, because the
        /// operating system installer API could not be read. On desktop a retrieval failure is not reported: a local
        /// file read that throws is not treated as evidence.
        /// </remarks>
        bool MonitorFailedToRetrieveData { get; }

        /// <summary>
        /// Gets the recognized source name (<c>GooglePlay</c>, <c>AppStore</c>, <c>Steam</c>, ...).
        /// </summary>
        String SourceName { get; }

        /// <summary>
        /// Gets the raw source identifier: the Android installer package name, the iOS marketplace bundle identifier
        /// or channel token, or the short desktop marker. Never a full path.
        /// </summary>
        String SourceIdentifier { get; }
    }
}
