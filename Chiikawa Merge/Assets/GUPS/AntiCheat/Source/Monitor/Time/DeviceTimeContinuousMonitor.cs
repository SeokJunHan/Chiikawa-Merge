// System
using System;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Compares the device wall clock with a monotonic clock and reports when they disagree.
    /// </summary>
    /// <seealso cref="DeviceTimeEventMonitor"/>
    public class DeviceTimeContinuousMonitor : AMonitor<IWatchedSubject>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Device Time Continuous Monitor";

        #endregion

        // Time Deviation
        #region Time Deviation

        /// <summary>
        /// Device-time span, in seconds, at or below which the clock is treated as stopped rather than rewound.
        /// </summary>
        private const double StoppedEpsilon = 0.001d;

        /// <summary>
        /// Reference seconds required before a slow or stopped clock is classified.
        /// </summary>
        private const double MinClassifySpanSeconds = 1d;

        /// <summary>
        /// Largest reference movement, in seconds, that still counts as a frozen clock.
        /// </summary>
        private const double FrozenReferenceMaxSeconds = 1d;

        /// <summary>
        /// Smallest tolerance, in seconds, the monitor uses.
        /// </summary>
        private const float MinTolerance = 1f;

        /// <summary>
        /// Allowed deviation in seconds. The detector overwrites this when it is present.
        /// </summary>
        private float tolerance = 25f;

        /// <summary>
        /// Allowed deviation in seconds, never below <see cref="MinTolerance"/>.
        /// </summary>
        public float Tolerance
        {
            get => Math.Max(MinTolerance, this.tolerance);
            set => this.tolerance = value;
        }

        /// <summary>
        /// Wall-clock time captured when the monitor started.
        /// </summary>
        private DateTime anchorWall;

        /// <summary>
        /// Monotonic seconds captured when the monitor started. Boot time when available, otherwise Unity real time.
        /// </summary>
        private double anchorReference;

        /// <summary>
        /// Wall-clock time of the latest sample that was still inside <see cref="Tolerance"/>.
        /// </summary>
        private DateTime lastGoodWall;

        /// <summary>
        /// Monotonic seconds of the latest sample that was still inside <see cref="Tolerance"/>.
        /// </summary>
        private double lastGoodReference;

        /// <summary>
        /// Wall-clock time of the latest sample, including samples that were already outside <see cref="Tolerance"/>.
        /// </summary>
        private DateTime lastSampleWall;

        /// <summary>
        /// Monotonic seconds of the latest sample, including samples that were already outside <see cref="Tolerance"/>.
        /// </summary>
        private double lastSampleReference;

        /// <summary>
        /// Set when the app returns. The next update handles the gap.
        /// </summary>
        private bool resumePending;

        /// <summary>
        /// Classification from the continuous wall-clock comparison.
        /// </summary>
        private EDeviceTimeDeviation clockDeviation = EDeviceTimeDeviation.None;

        /// <summary>
        /// Clock classification last sent to observers.
        /// </summary>
        private EDeviceTimeDeviation publishedClock = EDeviceTimeDeviation.None;

        /// <summary>
        /// Whether the anchors have been captured.
        /// </summary>
        private bool anchored;

        /// <summary>
        /// Whether the continuous comparison is using the boot-time clock.
        /// </summary>
        private bool usesBootClock;

        /// <summary>
        /// Reports whether the accumulated spans still agree.
        /// </summary>
        /// <param name="_DeviceSeconds">Seconds elapsed on the device wall clock.</param>
        /// <param name="_ReferenceSeconds">Seconds elapsed on the reference clock.</param>
        /// <param name="_Tolerance">Allowed absolute difference in seconds.</param>
        /// <returns><c>true</c> when the absolute difference is below <paramref name="_Tolerance"/>.</returns>
        internal static bool IsWithinTolerance(double _DeviceSeconds, double _ReferenceSeconds, double _Tolerance)
        {
            return Math.Abs(_DeviceSeconds - _ReferenceSeconds) < _Tolerance;
        }

        /// <summary>
        /// Seconds of wall time that elapsed while the reference clock stayed still. Zero when it did not.
        /// </summary>
        /// <param name="_WallDeltaSeconds">Seconds elapsed on the device wall clock.</param>
        /// <param name="_ReferenceDeltaSeconds">Seconds elapsed on the reference clock.</param>
        /// <returns>The frozen gap, or zero.</returns>
        internal static double FrozenReferenceGap(double _WallDeltaSeconds, double _ReferenceDeltaSeconds)
        {
            if (Double.IsNaN(_ReferenceDeltaSeconds) || _ReferenceDeltaSeconds > FrozenReferenceMaxSeconds)
            {
                return 0d;
            }

            double var_Gap = _WallDeltaSeconds - _ReferenceDeltaSeconds;

            if (Double.IsNaN(var_Gap) || Double.IsInfinity(var_Gap) || var_Gap <= StoppedEpsilon)
            {
                return 0d;
            }

            return var_Gap;
        }

        /// <summary>
        /// Reports whether a span is long enough to classify.
        /// </summary>
        /// <param name="_DeviceSeconds">Seconds elapsed on the device wall clock.</param>
        /// <param name="_ReferenceSeconds">Seconds elapsed on the reference clock.</param>
        /// <param name="_MinSpanSeconds">Reference seconds required before a slow or stopped clock is classified.</param>
        /// <returns><c>true</c> when <see cref="Classify"/> may be called.</returns>
        internal static bool CanClassify(double _DeviceSeconds, double _ReferenceSeconds, double _MinSpanSeconds)
        {
            if (_DeviceSeconds < -StoppedEpsilon)
            {
                return true;
            }

            if (_DeviceSeconds - _ReferenceSeconds >= _MinSpanSeconds)
            {
                return true;
            }

            return _ReferenceSeconds >= _MinSpanSeconds;
        }

        /// <summary>
        /// Classifies a span that has already passed the tolerance check.
        /// </summary>
        /// <param name="_DeviceSeconds">Seconds elapsed on the device wall clock since the last in-tolerance sample.</param>
        /// <param name="_ReferenceSeconds">Seconds elapsed on the reference clock since the last in-tolerance sample.</param>
        /// <returns>The detected <see cref="EDeviceTimeDeviation"/>.</returns>
        internal static EDeviceTimeDeviation Classify(double _DeviceSeconds, double _ReferenceSeconds)
        {
            if (_DeviceSeconds < -StoppedEpsilon)
            {
                return EDeviceTimeDeviation.Backward;
            }

            if (_DeviceSeconds <= StoppedEpsilon)
            {
                return EDeviceTimeDeviation.Stopped;
            }

            if (_DeviceSeconds < _ReferenceSeconds)
            {
                return EDeviceTimeDeviation.Backward;
            }

            return EDeviceTimeDeviation.Forward;
        }

        /// <summary>
        /// Wall-clock and reference samples that define the continuous comparison.
        /// </summary>
        internal struct ClockBaseline
        {
            /// <summary>
            /// Wall-clock time captured when the comparison was anchored.
            /// </summary>
            public DateTime AnchorWall { get; set; }

            /// <summary>
            /// Reference seconds captured when the comparison was anchored.
            /// </summary>
            public double AnchorReference { get; set; }

            /// <summary>
            /// Wall-clock time of the latest sample that was still inside tolerance.
            /// </summary>
            public DateTime LastGoodWall { get; set; }

            /// <summary>
            /// Reference seconds of the latest sample that was still inside tolerance.
            /// </summary>
            public double LastGoodReference { get; set; }

            /// <summary>
            /// Wall-clock time of the latest sample.
            /// </summary>
            public DateTime LastSampleWall { get; set; }

            /// <summary>
            /// Reference seconds of the latest sample.
            /// </summary>
            public double LastSampleReference { get; set; }
        }

        /// <summary>
        /// Moves a baseline onto another clock without changing the measured disagreement.
        /// </summary>
        /// <param name="_Previous">The baseline on the previous clock.</param>
        /// <param name="_WallNow">The device wall clock now.</param>
        /// <param name="_ReferenceNow">Seconds on the new clock.</param>
        /// <returns>The same disagreement on the new clock.</returns>
        internal static ClockBaseline ContinueOnNewClock(ClockBaseline _Previous, DateTime _WallNow, double _ReferenceNow)
        {
            double var_DeviceFromAnchor = (_Previous.LastSampleWall - _Previous.AnchorWall).TotalSeconds;
            double var_ReferenceFromAnchor = _Previous.LastSampleReference - _Previous.AnchorReference;
            double var_DeviceSpan = (_Previous.LastSampleWall - _Previous.LastGoodWall).TotalSeconds;
            double var_ReferenceSpan = _Previous.LastSampleReference - _Previous.LastGoodReference;

            return new ClockBaseline
            {
                AnchorWall = _WallNow.AddSeconds(-var_DeviceFromAnchor),
                AnchorReference = _ReferenceNow - var_ReferenceFromAnchor,
                LastGoodWall = _WallNow.AddSeconds(-var_DeviceSpan),
                LastGoodReference = _ReferenceNow - var_ReferenceSpan,
                LastSampleWall = _WallNow,
                LastSampleReference = _ReferenceNow
            };
        }

        /// <summary>
        /// Sends the clock classification to observers when it differs from the one last sent.
        /// </summary>
        private void PublishClock()
        {
            if (this.clockDeviation == this.publishedClock)
            {
                return;
            }

            this.publishedClock = this.clockDeviation;

            this.Notify(new DeviceTimeStatus(EDeviceTimeCheck.Clock, this.clockDeviation));
        }

        /// <summary>
        /// Compares the wall clock with the monotonic clock and returns that finding. Does not notify observers and
        /// does not move the stored baseline.
        /// </summary>
        /// <remarks>
        /// Before the clocks are anchored, and while a resume gap is still waiting for the next update, the deviation
        /// is <see cref="EDeviceTimeDeviation.None"/> or the deviation already stored. A resume gap is not part of
        /// this finding. The comparison is already available, so the call returns it directly.
        /// </remarks>
        /// <returns>The current clock <see cref="DeviceTimeStatus"/>.</returns>
        public override IWatchedSubject ForceRead()
        {
            return this.ReadClock();
        }

        /// <summary>
        /// Compares the wall clock with the monotonic clock without publishing or moving the baseline.
        /// </summary>
        /// <returns>The current clock status.</returns>
        private DeviceTimeStatus ReadClock()
        {
            if (!this.anchored || this.resumePending)
            {
                return new DeviceTimeStatus(EDeviceTimeCheck.Clock, this.anchored ? this.clockDeviation : EDeviceTimeDeviation.None);
            }

            if (!MonotonicClock.TryReadSame(this.usesBootClock, out double var_Reference))
            {
                return new DeviceTimeStatus(EDeviceTimeCheck.Clock, this.clockDeviation);
            }

            DateTime var_Wall = DateTime.UtcNow;
            double var_DeviceElapsed = (var_Wall - this.anchorWall).TotalSeconds;
            double var_ReferenceElapsed = var_Reference - this.anchorReference;

            if (IsWithinTolerance(var_DeviceElapsed, var_ReferenceElapsed, this.Tolerance))
            {
                return new DeviceTimeStatus(EDeviceTimeCheck.Clock, EDeviceTimeDeviation.None);
            }

            double var_DeviceSpan = (var_Wall - this.lastGoodWall).TotalSeconds;
            double var_ReferenceSpan = var_Reference - this.lastGoodReference;

            if (!CanClassify(var_DeviceSpan, var_ReferenceSpan, MinClassifySpanSeconds))
            {
                return new DeviceTimeStatus(EDeviceTimeCheck.Clock, this.clockDeviation);
            }

            return new DeviceTimeStatus(EDeviceTimeCheck.Clock, Classify(var_DeviceSpan, var_ReferenceSpan));
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Captures the wall clock and the monotonic clock.
        /// </summary>
        protected override void OnStart()
        {
            this.AnchorClocks();

            this.clockDeviation = EDeviceTimeDeviation.None;
            this.PublishClock();
        }

        /// <summary>
        /// Compares the wall clock with the monotonic clock.
        /// </summary>
        protected override void OnUpdate()
        {
            if (!this.anchored)
            {
                return;
            }

            if (this.resumePending)
            {
                this.resumePending = false;
                this.ForgiveFrozenReference();
            }

            double var_Reference = this.ReadReference();
            DateTime var_Wall = DateTime.UtcNow;
            double var_DeviceElapsed = (var_Wall - this.anchorWall).TotalSeconds;
            double var_ReferenceElapsed = var_Reference - this.anchorReference;

            if (IsWithinTolerance(var_DeviceElapsed, var_ReferenceElapsed, this.Tolerance))
            {
                this.lastGoodWall = var_Wall;
                this.lastGoodReference = var_Reference;

                this.clockDeviation = EDeviceTimeDeviation.None;
            }
            else
            {
                double var_DeviceSpan = (var_Wall - this.lastGoodWall).TotalSeconds;
                double var_ReferenceSpan = var_Reference - this.lastGoodReference;

                if (CanClassify(var_DeviceSpan, var_ReferenceSpan, MinClassifySpanSeconds))
                {
                    this.clockDeviation = Classify(var_DeviceSpan, var_ReferenceSpan);
                }
            }

            this.lastSampleWall = var_Wall;
            this.lastSampleReference = var_Reference;

            this.PublishClock();
        }

        /// <summary>
        /// Handles the application regaining focus.
        /// </summary>
        /// <param name="_Focus"><c>true</c> when the application gains focus; <c>false</c> when it loses focus.</param>
        private void OnApplicationFocus(bool _Focus)
        {
            if (_Focus)
            {
                this.OnApplicationResumed();
            }
        }

        /// <summary>
        /// Handles the application leaving pause.
        /// </summary>
        /// <param name="_Pause"><c>true</c> when the application is paused; <c>false</c> when it resumes.</param>
        private void OnApplicationPause(bool _Pause)
        {
            if (!_Pause)
            {
                this.OnApplicationResumed();
            }
        }

        /// <summary>
        /// Defers the resume sample until the next update.
        /// </summary>
        private void OnApplicationResumed()
        {
            if (!this.IsStarted || !this.anchored)
            {
                return;
            }

            this.resumePending = true;
        }

        /// <summary>
        /// Publishes a clock classification that was stored while the monitor was paused.
        /// </summary>
        protected override void OnResume()
        {
            this.PublishClock();
        }

        /// <summary>
        /// Forgives wall time that passed while the reference clock stood still.
        /// </summary>
        private void ForgiveFrozenReference()
        {
            if (this.usesBootClock)
            {
                this.Notify(new DeviceTimeResumeGap(0d, false));
                return;
            }

            double var_WallDelta = (DateTime.UtcNow - this.lastSampleWall).TotalSeconds;
            double var_ReferenceDelta = this.ReadReference() - this.lastSampleReference;
            double var_Gap = FrozenReferenceGap(var_WallDelta, var_ReferenceDelta);

            if (var_Gap <= 0d)
            {
                this.Notify(new DeviceTimeResumeGap(0d, false));
                return;
            }

            this.anchorWall = this.anchorWall.AddSeconds(var_Gap);
            this.lastGoodWall = this.lastGoodWall.AddSeconds(var_Gap);
            this.lastSampleWall = this.lastSampleWall.AddSeconds(var_Gap);

            this.Notify(new DeviceTimeResumeGap(var_Gap, var_Gap >= this.Tolerance));
        }

        /// <summary>
        /// Stores the current wall clock and monotonic clock as the anchor and the last sample.
        /// </summary>
        internal void Reanchor()
        {
            this.AnchorClocks();
            this.clockDeviation = EDeviceTimeDeviation.None;

            if (this.IsStarted && !this.IsPaused)
            {
                this.PublishClock();
            }
        }

        /// <summary>
        /// Stores the current wall clock and monotonic clock as the anchor and the last sample.
        /// </summary>
        private void AnchorClocks()
        {
            DateTime var_Wall = DateTime.UtcNow;

            MonotonicClock.TryRead(out double var_Reference, out this.usesBootClock);

            this.anchorWall = var_Wall;
            this.anchorReference = var_Reference;
            this.lastGoodWall = var_Wall;
            this.lastGoodReference = var_Reference;
            this.lastSampleWall = var_Wall;
            this.lastSampleReference = var_Reference;
            this.anchored = true;
        }

        /// <summary>
        /// Reads the monotonic clock used by the continuous comparison.
        /// </summary>
        /// <returns>Seconds on the boot-time clock, or Unity real time when that clock cannot be read.</returns>
        private double ReadReference()
        {
            if (MonotonicClock.TryReadSame(this.usesBootClock, out double var_Seconds))
            {
                return var_Seconds;
            }

            this.SwitchToRealtime();
            return UnityEngine.Time.realtimeSinceStartupAsDouble;
        }

        /// <summary>
        /// Continues the comparison on Unity real time.
        /// </summary>
        private void SwitchToRealtime()
        {
            double var_Now = UnityEngine.Time.realtimeSinceStartupAsDouble;
            DateTime var_Wall = DateTime.UtcNow;

            ClockBaseline var_Next = ContinueOnNewClock(new ClockBaseline
            {
                AnchorWall = this.anchorWall,
                AnchorReference = this.anchorReference,
                LastGoodWall = this.lastGoodWall,
                LastGoodReference = this.lastGoodReference,
                LastSampleWall = this.lastSampleWall,
                LastSampleReference = this.lastSampleReference
            }, var_Wall, var_Now);

            this.usesBootClock = false;
            this.anchorWall = var_Next.AnchorWall;
            this.anchorReference = var_Next.AnchorReference;
            this.lastGoodWall = var_Next.LastGoodWall;
            this.lastGoodReference = var_Next.LastGoodReference;
            this.lastSampleWall = var_Next.LastSampleWall;
            this.lastSampleReference = var_Next.LastSampleReference;
        }

        #endregion
    }
}
