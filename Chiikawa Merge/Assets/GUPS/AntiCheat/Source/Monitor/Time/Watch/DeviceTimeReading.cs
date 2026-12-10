// System
using System;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// A trusted-time sample from the event monitor.
    /// </summary>
    public struct DeviceTimeReading : IWatchedSubject
    {
        /// <summary>
        /// Gets whether this sample came from the internet or from the saved local base.
        /// </summary>
        public EDeviceTimeCheck Source { get; private set; }

        /// <summary>
        /// Gets the UTC instant of the sample.
        /// </summary>
        public DateTime Utc { get; private set; }

        /// <summary>
        /// Gets the monotonic seconds captured with <see cref="Utc"/>.
        /// </summary>
        public double MonotonicSeconds { get; private set; }

        /// <summary>
        /// Gets whether <see cref="MonotonicSeconds"/> is boot time. Otherwise it is Unity real time.
        /// </summary>
        public bool UsesBootClock { get; private set; }

        /// <summary>
        /// Gets the round-trip seconds of an internet read, or zero for a local sample.
        /// </summary>
        public double RoundTripSeconds { get; private set; }

        /// <summary>
        /// Gets whether the device wall clock agreed with this sample inside the tolerance.
        /// </summary>
        public bool AgreesWithDevice { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DeviceTimeReading"/> struct.
        /// </summary>
        /// <param name="_Source">Whether the sample came from the internet or the local base.</param>
        /// <param name="_Utc">The UTC instant of the sample.</param>
        /// <param name="_MonotonicSeconds">Monotonic seconds captured with <paramref name="_Utc"/>.</param>
        /// <param name="_UsesBootClock">Whether <paramref name="_MonotonicSeconds"/> is boot time.</param>
        /// <param name="_RoundTripSeconds">Round-trip seconds of an internet read, or zero.</param>
        /// <param name="_AgreesWithDevice">Whether the device wall clock agreed with the sample.</param>
        public DeviceTimeReading(EDeviceTimeCheck _Source, DateTime _Utc, double _MonotonicSeconds, bool _UsesBootClock, double _RoundTripSeconds, bool _AgreesWithDevice)
        {
            this.Source = _Source;
            this.Utc = _Utc;
            this.MonotonicSeconds = _MonotonicSeconds;
            this.UsesBootClock = _UsesBootClock;
            this.RoundTripSeconds = _RoundTripSeconds;
            this.AgreesWithDevice = _AgreesWithDevice;
        }
    }
}
