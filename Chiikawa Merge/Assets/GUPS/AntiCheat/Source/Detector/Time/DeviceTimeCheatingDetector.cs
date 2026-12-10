// System
using System;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Time;

namespace GUPS.AntiCheat.Detector
{
    /// <summary>
    /// Detects device-clock manipulation and exposes a trusted UTC time.
    /// </summary>
    /// <seealso cref="GUPS.AntiCheat.AntiCheatMonitor"/>
    public class DeviceTimeCheatingDetector : ADetector<ICheatingDetectionStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Device Time Cheating Detector";

        #endregion

        // Platform
        #region Platform

        /// <inheritdoc/>
        public override bool IsSupported => true;

        #endregion

        // Threat Rating
        #region Threat Rating

        /// <summary>
        /// The false-positive likelihood reported with each detection. Moderate by default: a clock that drifts, a
        /// device that resumes from a long sleep, or a time zone change can look like a moved clock (Recommended: 0.25).
        /// </summary>
        [SerializeField]
        [Header("Threat Rating - Settings")]
        [Tooltip("The possibility of a false positive when assessing a device time deviation. Clock drift, a long sleep or a time zone change can look like a moved clock (Recommended: 0.25).")]
        [Range(0f, 1f)]
        private float possibilityOfFalsePositive = 0.25f;

        /// <summary>
        /// Gets the false-positive likelihood reported with each detection.
        /// </summary>
        public float PossibilityOfFalsePositive => this.possibilityOfFalsePositive;

        /// <summary>
        /// The threat rating reported on every detection. A moved clock is a strong signal, but the clock, internet and
        /// local checks each report separately, so one hit stays below the exit threshold (Recommended: 400).
        /// </summary>
        [SerializeField]
        [Tooltip("How much one detection adds to the threat score. A moved clock is a strong signal, but each of the clock, internet and local checks reports separately (Recommended: 400).")]
        private uint threatRating = 400;

        /// <inheritdoc/>
        public override uint ThreatRating { get => this.threatRating; protected set => this.threatRating = value; }

        /// <inheritdoc/>
        public override bool PossibleCheatingDetected { get; protected set; } = false;

        #endregion

        // Time Deviation
        #region Time Deviation

        /// <summary>
        /// Smallest tolerance, in seconds, the detector uses.
        /// </summary>
        private const float MinTolerance = 1f;

        /// <summary>
        /// Allowed deviation in seconds before a difference is reported (recommended: 10-60).
        /// </summary>
        [SerializeField]
        [Header("Time Deviation - Settings")]
        [Tooltip("Tolerance level in seconds for allowed time deviation until an actual deviation got detected (Recommend: 10-60, Minimum: 1).")]
        [Min(MinTolerance)]
        private float tolerance = 25f;

        /// <summary>
        /// Allowed deviation in seconds, never below <see cref="MinTolerance"/>.
        /// </summary>
        public float Tolerance => Math.Max(MinTolerance, this.tolerance);

        /// <summary>
        /// Seconds between periodic writes of the trusted UTC to protected storage.
        /// </summary>
        private const double SaveIntervalSeconds = 60d;

        #endregion

        // Observable
        #region Observable

        /// <summary>
        /// Unity event raised on every detection. Useful to wire up reactions through the inspector without writing an
        /// <see cref="IObserver{T}"/>.
        /// </summary>
        [Header("Observable - Settings")]
        [Tooltip("A unity event that is used to subscribe to the cheating detection events. It is useful if you do not want to write custom observers to subscribe to the detectors and simply attach a callback to the detector event through the inspector.")]
        public CheatingDetectionEvent<DeviceTimeDetectionStatus> OnCheatingDetectionEvent = new CheatingDetectionEvent<DeviceTimeDetectionStatus>();

        #endregion

        // Observer
        #region Observer

        /// <summary>
        /// Last deviation reported by the continuous clock check.
        /// </summary>
        private EDeviceTimeDeviation clockDeviation = EDeviceTimeDeviation.None;

        /// <summary>
        /// Last deviation reported by the internet check.
        /// </summary>
        private EDeviceTimeDeviation internetDeviation = EDeviceTimeDeviation.None;

        /// <summary>
        /// Last deviation reported by the local-base check.
        /// </summary>
        private EDeviceTimeDeviation localDeviation = EDeviceTimeDeviation.None;

        /// <summary>
        /// Applies monitor notifications. A deviation is reported only while the detector is active.
        /// </summary>
        /// <param name="_Subject">The status published by a device time monitor.</param>
        public override void OnNext(IWatchedSubject _Subject)
        {
            if (_Subject is DeviceTimeReading var_Reading)
            {
                this.ApplyReading(var_Reading);
                return;
            }

            if (_Subject is DeviceTimeResumeGap var_Gap)
            {
                this.ApplyResumeGap(var_Gap);
                return;
            }

            if (!(_Subject is DeviceTimeStatus var_DeviceTimeStatus))
            {
                return;
            }

            switch (var_DeviceTimeStatus.Check)
            {
                case EDeviceTimeCheck.Internet:
                    this.internetDeviation = var_DeviceTimeStatus.Deviation;
                    break;
                case EDeviceTimeCheck.Local:
                    this.localDeviation = var_DeviceTimeStatus.Deviation;
                    break;
                default:
                    this.clockDeviation = var_DeviceTimeStatus.Deviation;
                    break;
            }

            bool var_Deviates = var_DeviceTimeStatus.Deviation != EDeviceTimeDeviation.None;

            if (!var_Deviates)
            {
                this.PossibleCheatingDetected = this.HasDeviatingCheck();

                if (!this.PossibleCheatingDetected)
                {
                    this.deviationPending = false;
                }

                return;
            }

            if (!this.IsActive)
            {
                this.deviationPending = true;
                return;
            }

            this.deviationPending = false;
            this.ReportDeviation(var_DeviceTimeStatus.Check, var_DeviceTimeStatus.Deviation);
        }

        /// <summary>
        /// Gets a value indicating whether any stored check still reports a deviation.
        /// </summary>
        /// <returns><c>true</c> when the clock, internet or local check last reported a deviation.</returns>
        private bool HasDeviatingCheck()
        {
            return this.clockDeviation != EDeviceTimeDeviation.None
                || this.internetDeviation != EDeviceTimeDeviation.None
                || this.localDeviation != EDeviceTimeDeviation.None;
        }

        /// <summary>
        /// Raises one cheating detection for a single device-time check.
        /// </summary>
        /// <param name="_Check">The check that deviated.</param>
        /// <param name="_Deviation">How that check compared with its reference.</param>
        private void ReportDeviation(EDeviceTimeCheck _Check, EDeviceTimeDeviation _Deviation)
        {
            this.PossibleCheatingDetected = true;

            DeviceTimeDetectionStatus var_Status = new DeviceTimeDetectionStatus(this.PossibilityOfFalsePositive, this.ThreatRating, _Check, _Deviation);

            this.Notify(var_Status);

            this.OnCheatingDetectionEvent?.Invoke(var_Status);
        }

        /// <summary>
        /// Raises one detection for every check that is still deviating.
        /// </summary>
        private void ReportPendingDeviations()
        {
            if (this.clockDeviation != EDeviceTimeDeviation.None)
            {
                this.ReportDeviation(EDeviceTimeCheck.Clock, this.clockDeviation);
            }

            if (this.internetDeviation != EDeviceTimeDeviation.None)
            {
                this.ReportDeviation(EDeviceTimeCheck.Internet, this.internetDeviation);
            }

            if (this.localDeviation != EDeviceTimeDeviation.None)
            {
                this.ReportDeviation(EDeviceTimeCheck.Local, this.localDeviation);
            }
        }

        /// <inheritdoc/>
        public override void OnError(Exception _Error)
        {
            // Does nothing.
        }

        /// <inheritdoc/>
        public override void OnCompleted()
        {
            // Does nothing.
        }

        #endregion

        // Trusted Time
        #region Trusted Time

        /// <summary>
        /// Trusted UTC instant captured when the anchor was stored.
        /// </summary>
        private DateTime utcAnchor;

        /// <summary>
        /// Monotonic seconds captured with <see cref="utcAnchor"/>.
        /// </summary>
        private double utcMonotonicAnchor;

        /// <summary>
        /// Whether <see cref="utcMonotonicAnchor"/> is boot time. Otherwise it is Unity real time.
        /// </summary>
        private bool utcUsesBoot;

        /// <summary>
        /// Whether <see cref="utcAnchor"/> has been stored.
        /// </summary>
        private bool utcAnchored;

        /// <summary>
        /// Last trusted UTC computed from a successful boot-clock read.
        /// </summary>
        private DateTime cachedUtc;

        /// <summary>
        /// Unity real time captured with <see cref="cachedUtc"/>.
        /// </summary>
        private double cachedRealtime;

        /// <summary>
        /// Whether <see cref="cachedUtc"/> holds a sample.
        /// </summary>
        private bool hasCachedUtc;

        /// <summary>
        /// A deviation arrived while the detector was inactive and has not been reported yet.
        /// </summary>
        private bool deviationPending;

        /// <summary>
        /// Unity real time of the last save, or a negative value before the first one.
        /// </summary>
        private double lastSavedAt = -1d;

        /// <summary>
        /// Whether the trusted UTC comes from a successful internet read.
        /// </summary>
        public bool IsServerTimeResolved { get; private set; }

        /// <summary>
        /// The trusted UTC time.
        /// </summary>
        public DateTime CurrentUtcTime
        {
            get
            {
                return this.ReadCurrentUtc();
            }
        }

        /// <summary>
        /// Computes the trusted UTC time.
        /// </summary>
        /// <returns>The trusted UTC instant, or <see cref="DateTime.UtcNow"/> before the first anchor.</returns>
        private DateTime ReadCurrentUtc()
        {
            if (!this.utcAnchored)
            {
                return DateTime.UtcNow;
            }

            if (this.utcUsesBoot)
            {
                if (MonotonicClock.TryReadSame(true, out double var_Boot))
                {
                    DateTime var_Utc = this.utcAnchor.AddSeconds(var_Boot - this.utcMonotonicAnchor);
                    this.RememberTrustedUtc(var_Utc, UnityEngine.Time.realtimeSinceStartupAsDouble);
                    return var_Utc;
                }

                this.SwitchUtcToRealtime();
            }

            return this.utcAnchor.AddSeconds(UnityEngine.Time.realtimeSinceStartupAsDouble - this.utcMonotonicAnchor);
        }

        /// <summary>
        /// Refreshes the remembered boot sample, or switches to Unity real time when that clock has stopped.
        /// </summary>
        private void MaintainTrustedClock()
        {
            if (this.utcAnchored && this.utcUsesBoot)
            {
                this.ReadCurrentUtc();
            }
        }

        /// <summary>
        /// Stores a trusted instant and the monotonic clock beside it.
        /// </summary>
        /// <param name="_Utc">The trusted UTC instant.</param>
        /// <param name="_MonotonicSeconds">Monotonic seconds captured with <paramref name="_Utc"/>.</param>
        /// <param name="_UsesBoot">Whether <paramref name="_MonotonicSeconds"/> is boot time.</param>
        private void CaptureUtcAnchor(DateTime _Utc, double _MonotonicSeconds, bool _UsesBoot)
        {
            this.utcAnchor = _Utc;
            this.utcMonotonicAnchor = _MonotonicSeconds;
            this.utcUsesBoot = _UsesBoot;
            this.utcAnchored = true;
            this.RememberTrustedUtc(_Utc, UnityEngine.Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>
        /// Stores the last trusted instant and the Unity real time beside it.
        /// </summary>
        /// <param name="_Utc">The trusted UTC instant.</param>
        /// <param name="_Realtime">Unity real time captured with <paramref name="_Utc"/>.</param>
        private void RememberTrustedUtc(DateTime _Utc, double _Realtime)
        {
            this.cachedUtc = _Utc;
            this.cachedRealtime = _Realtime;
            this.hasCachedUtc = true;
        }

        /// <summary>
        /// Advances a remembered trusted instant by Unity real time elapsed since it was stored.
        /// </summary>
        /// <param name="_CachedUtc">The trusted instant.</param>
        /// <param name="_CachedRealtime">Unity real time captured with <paramref name="_CachedUtc"/>.</param>
        /// <param name="_RealtimeNow">Unity real time now.</param>
        /// <returns>The instant continued on Unity real time.</returns>
        internal static DateTime ContinueUtc(DateTime _CachedUtc, double _CachedRealtime, double _RealtimeNow)
        {
            return _CachedUtc.AddSeconds(_RealtimeNow - _CachedRealtime);
        }

        /// <summary>
        /// Continues the trusted time on Unity real time.
        /// </summary>
        private void SwitchUtcToRealtime()
        {
            if (!this.utcUsesBoot)
            {
                return;
            }

            double var_Now = UnityEngine.Time.realtimeSinceStartupAsDouble;

            if (this.hasCachedUtc)
            {
                this.utcAnchor = ContinueUtc(this.cachedUtc, this.cachedRealtime, var_Now);
            }

            this.utcMonotonicAnchor = var_Now;
            this.utcUsesBoot = false;
            this.hasCachedUtc = false;
        }

        /// <summary>
        /// Applies a trusted-time sample.
        /// </summary>
        /// <param name="_Reading">The sample from the event monitor.</param>
        private void ApplyReading(DeviceTimeReading _Reading)
        {
            if (_Reading.Source == EDeviceTimeCheck.Internet)
            {
                this.CaptureUtcAnchor(_Reading.Utc, _Reading.MonotonicSeconds, _Reading.UsesBootClock);
                this.IsServerTimeResolved = true;

                if (_Reading.AgreesWithDevice)
                {
                    this.continuousMonitor?.Reanchor();
                }

                this.SaveTrustedUtc();
                return;
            }

            if (_Reading.Source == EDeviceTimeCheck.Local && !this.IsServerTimeResolved)
            {
                this.CaptureUtcAnchor(_Reading.Utc, _Reading.MonotonicSeconds, _Reading.UsesBootClock);
                this.IsServerTimeResolved = false;
                this.SaveTrustedUtc();
            }
        }

        /// <summary>
        /// Applies a resume gap from the continuous monitor.
        /// </summary>
        /// <param name="_Gap">The resume gap.</param>
        private void ApplyResumeGap(DeviceTimeResumeGap _Gap)
        {
            if (_Gap.GapSeconds > 0d && !this.utcUsesBoot && this.utcAnchored)
            {
                if (DeviceTimeEventMonitor.TryAdvanceUtc(this.utcAnchor, _Gap.GapSeconds, out DateTime var_Advanced))
                {
                    this.utcAnchor = var_Advanced;
                }

                if (_Gap.ForceInternetRead && this.IsServerTimeResolved)
                {
                    this.IsServerTimeResolved = false;
                    this.eventMonitor?.MarkServerTimeUnresolved();
                }
            }

            this.eventMonitor?.RequestRead(_Gap.ForceInternetRead);
            this.SaveTrustedUtc();
        }

        /// <summary>
        /// Writes the current trusted UTC to protected storage.
        /// </summary>
        private void SaveTrustedUtc()
        {
            if (!this.utcAnchored)
            {
                return;
            }

            DateTime var_Utc = this.CurrentUtcTime;
            MonotonicClock.TryRead(out double var_Boot, out bool var_HasBoot);

            DeviceTimeStore.Save(new DeviceTimeStore.Record
            {
                Utc = var_Utc,
                ServerResolved = this.IsServerTimeResolved,
                BootSeconds = var_HasBoot ? var_Boot : 0d,
                HasBoot = var_HasBoot
            });

            this.lastSavedAt = UnityEngine.Time.realtimeSinceStartupAsDouble;
        }

        #endregion

        // Monitors
        #region Monitors

        /// <summary>
        /// The continuous monitor this detector observes, if any.
        /// </summary>
        private DeviceTimeContinuousMonitor continuousMonitor;

        /// <summary>
        /// The event monitor this detector observes, if any.
        /// </summary>
        private DeviceTimeEventMonitor eventMonitor;

        /// <summary>
        /// The subscription to <see cref="continuousMonitor"/>, disposed when this detector is destroyed.
        /// </summary>
        private IDisposable continuousSubscription;

        /// <summary>
        /// The subscription to <see cref="eventMonitor"/>, disposed when this detector is destroyed.
        /// </summary>
        private IDisposable eventSubscription;

        /// <summary>
        /// Copies <see cref="Tolerance"/> onto the monitors on this object.
        /// </summary>
        private void ApplyTolerance()
        {
            float var_Tolerance = this.Tolerance;

            if (this.continuousMonitor != null)
            {
                this.continuousMonitor.Tolerance = var_Tolerance;
            }

            if (this.eventMonitor != null)
            {
                this.eventMonitor.Tolerance = var_Tolerance;
            }
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Subscribes to the device-time monitors on the same <see cref="GameObject"/>.
        /// </summary>
        protected override void Awake()
        {
            base.Awake();

            this.continuousMonitor = this.GetComponent<DeviceTimeContinuousMonitor>();
            this.eventMonitor = this.GetComponent<DeviceTimeEventMonitor>();

            if (this.continuousMonitor == null && this.eventMonitor == null)
            {
                UnityEngine.Debug.LogWarning("DeviceTimeCheatingDetector requires a DeviceTimeContinuousMonitor or a DeviceTimeEventMonitor on the same game object.");
                return;
            }

            this.ApplyTolerance();

            if (this.continuousMonitor != null)
            {
                this.continuousSubscription = this.continuousMonitor.Subscribe(this);
            }

            if (this.eventMonitor != null)
            {
                this.eventSubscription = this.eventMonitor.Subscribe(this);
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Pushes Inspector changes of the tolerance to the monitors on this object.
        /// </summary>
        private void OnValidate()
        {
            this.continuousMonitor = this.GetComponent<DeviceTimeContinuousMonitor>();
            this.eventMonitor = this.GetComponent<DeviceTimeEventMonitor>();
            this.ApplyTolerance();
        }
#endif

        /// <summary>
        /// Writes the trusted UTC on an interval.
        /// </summary>
        private void Update()
        {
            this.MaintainTrustedClock();

            if (this.IsActive && this.deviationPending && this.HasDeviatingCheck())
            {
                this.deviationPending = false;
                this.ReportPendingDeviations();
            }

            if (!this.utcAnchored)
            {
                return;
            }

            if (this.lastSavedAt >= 0d
                && UnityEngine.Time.realtimeSinceStartupAsDouble - this.lastSavedAt < SaveIntervalSeconds)
            {
                return;
            }

            this.SaveTrustedUtc();
        }

        /// <summary>
        /// Saves the trusted UTC when the application is paused.
        /// </summary>
        /// <param name="_Pause"><c>true</c> when the application is paused; <c>false</c> when it resumes.</param>
        private void OnApplicationPause(bool _Pause)
        {
            if (_Pause)
            {
                this.SaveTrustedUtc();
            }
        }

        /// <summary>
        /// Saves the trusted UTC when the application is quitting.
        /// </summary>
        private void OnApplicationQuit()
        {
            this.SaveTrustedUtc();
        }

        /// <summary>
        /// Unsubscribes from the monitors, so a destroyed detector receives no more notifications.
        /// </summary>
        protected virtual void OnDestroy()
        {
            this.SaveTrustedUtc();

            if (this.continuousSubscription != null)
            {
                this.continuousSubscription.Dispose();
                this.continuousSubscription = null;
            }

            if (this.eventSubscription != null)
            {
                this.eventSubscription.Dispose();
                this.eventSubscription = null;
            }
        }

        #endregion
    }
}
