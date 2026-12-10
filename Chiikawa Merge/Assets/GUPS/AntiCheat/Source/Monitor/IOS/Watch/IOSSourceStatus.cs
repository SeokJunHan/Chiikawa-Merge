// System
using System;

namespace GUPS.AntiCheat.Monitor.IOS
{
    /// <summary>
    /// Installation source reported by the iOS monitor.
    /// </summary>
    public struct IOSSourceStatus : IIOSStatus
    {
        /// <inheritdoc/>
        public bool FailedToRetrieveData { get; private set; }

        /// <summary>
        /// Gets the recognized installation source, or <see cref="EIOSAppStore.Unknown"/>.
        /// </summary>
        public EIOSAppStore AppStoreSource { get; private set; }

        /// <summary>
        /// Raw installation-source identifier.
        /// </summary>
        public String AppStoreSourceIdentifier { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="IOSSourceStatus"/> struct.
        /// </summary>
        /// <param name="_FailedToRetrieveData"><c>true</c> if the source could not be retrieved; otherwise <c>false</c>.</param>
        /// <param name="_Source">The recognized installation source, or <see cref="EIOSAppStore.Unknown"/>.</param>
        /// <param name="_AppStoreSourceIdentifier">The raw source identifier, or <c>null</c> on failure.</param>
        public IOSSourceStatus(bool _FailedToRetrieveData, EIOSAppStore _Source, String _AppStoreSourceIdentifier)
        {
            this.FailedToRetrieveData = _FailedToRetrieveData;
            this.AppStoreSource = _Source;
            this.AppStoreSourceIdentifier = _AppStoreSourceIdentifier;
        }
    }
}
