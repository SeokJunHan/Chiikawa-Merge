// System
using System.Collections.Generic;

namespace GUPS.AntiCheat.Detector.IOS.Platform
{
    /// <summary>
    /// Jailbreak probe that never reports a hit.
    /// </summary>
    internal sealed class NoOpIOSJailbreakProbe : IIOSJailbreakProbe
    {
        /// <summary>
        /// Shared empty result.
        /// </summary>
        private static readonly IOSJailbreakDetectionStatus[] Empty = new IOSJailbreakDetectionStatus[0];

        /// <inheritdoc/>
        public string Name => "NoOp";

        /// <inheritdoc/>
        public IReadOnlyList<IOSJailbreakDetectionStatus> Scan(bool _DetectUrlSchemes,
                                                               bool _DetectSuspiciousPaths,
                                                               bool _DetectSandboxViolation,
                                                               bool _DetectDyldInjection,
                                                               bool _DetectSuspiciousDylibs,
                                                               IReadOnlyList<string> _UrlSchemes,
                                                               IReadOnlyList<string> _SuspiciousPaths,
                                                               IReadOnlyList<string> _SuspiciousDylibs,
                                                               IReadOnlyList<string> _DyldAllowedPrefixes)
        {
            return Empty;
        }
    }
}
