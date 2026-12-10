// System
using System.Collections.Generic;

namespace GUPS.AntiCheat.Detector.IOS.Platform
{
    /// <summary>
    /// Native jailbreak scan used by the detector.
    /// </summary>
    public interface IIOSJailbreakProbe
    {
        /// <summary>
        /// Probe name, used for logging.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Runs one jailbreak scan.
        /// </summary>
        /// <param name="_DetectUrlSchemes">Whether to check URL schemes.</param>
        /// <param name="_DetectSuspiciousPaths">Whether to check paths.</param>
        /// <param name="_DetectSandboxViolation">Whether to try a write outside the sandbox.</param>
        /// <param name="_DetectDyldInjection">Whether to check injection environment variables.</param>
        /// <param name="_DetectSuspiciousDylibs">Whether to check loaded libraries.</param>
        /// <param name="_UrlSchemes">URL schemes to check. May be <c>null</c>.</param>
        /// <param name="_SuspiciousPaths">Paths to check. May be <c>null</c>.</param>
        /// <param name="_SuspiciousDylibs">Library names to check. May be <c>null</c>.</param>
        /// <param name="_DyldAllowedPrefixes">Path prefixes that are allowed. May be <c>null</c>.</param>
        /// <returns>The hits, or an empty list.</returns>
        IReadOnlyList<IOSJailbreakDetectionStatus> Scan(bool _DetectUrlSchemes,
                                                       bool _DetectSuspiciousPaths,
                                                       bool _DetectSandboxViolation,
                                                       bool _DetectDyldInjection,
                                                       bool _DetectSuspiciousDylibs,
                                                       IReadOnlyList<string> _UrlSchemes,
                                                       IReadOnlyList<string> _SuspiciousPaths,
                                                       IReadOnlyList<string> _SuspiciousDylibs,
                                                       IReadOnlyList<string> _DyldAllowedPrefixes);
    }
}
