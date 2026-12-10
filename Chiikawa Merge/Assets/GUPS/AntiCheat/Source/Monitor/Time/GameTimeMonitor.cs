// System
using System;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Compares Unity's clock with a real-time reference and reports the speed.
    /// </summary>
    /// <seealso cref="DeviceTimeContinuousMonitor"/>
    /// <seealso cref="DeviceTimeEventMonitor"/>
    public class GameTimeMonitor : AMonitor<IWatchedSubject>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Game Time Monitor";

        #endregion

        // Time Deviation
        #region Time Deviation

        /// <summary>
        /// How far Unity's speed may drift from real time before a deviation is reported. 0.25 means 1.25x or 0.75x (recommended: 0.15-0.3).
        /// </summary>
        [SerializeField]
        [Range(0.05f, 1.0f)]
        [Header("Time Deviation - Settings")]
        [Tooltip("Allowed relative deviation of Unity's clock speed from real time before a deviation is reported. 0.25 reports speeds of 1.25x and above or 0.75x and below. Timer granularity of the operating system can make real time look up to a few percent shorter, so do not go below 0.1 (Recommended: 0.15-0.3).")]
        private float toleranceFactor = 0.25f;

        /// <summary>
        /// Number of reference ticks kept in the rolling window (10 ticks = about one second).
        /// </summary>
        private const int WindowSize = 10;

        /// <summary>
        /// Frames without a reference tick before the reference is treated as frozen.
        /// </summary>
        private const int StalledFrameCount = 1000;

        /// <summary>
        /// Frames rendered since the last reference tick.
        /// </summary>
        private int framesSinceTick = 0;

        /// <summary>
        /// Unity time that advanced per reference tick, oldest to newest in ring order.
        /// </summary>
        private readonly double[] unityDeltas = new double[WindowSize];

        /// <summary>
        /// Real time that advanced per reference tick, oldest to newest in ring order.
        /// </summary>
        private readonly double[] realDeltas = new double[WindowSize];

        /// <summary>
        /// Ring index of the next slot to write.
        /// </summary>
        private int windowIndex = 0;

        /// <summary>
        /// Number of valid samples in the window (saturates at <see cref="WindowSize"/>).
        /// </summary>
        private int windowCount = 0;

        /// <summary>
        /// Running sum of <see cref="unityDeltas"/>.
        /// </summary>
        private double unitySum = 0.0;

        /// <summary>
        /// Running sum of <see cref="realDeltas"/>.
        /// </summary>
        private double realSum = 0.0;

        /// <summary>
        /// Clears the rolling window and re-anchors both clocks at now.
        /// </summary>
        private void ResetWindow()
        {
            Array.Clear(this.unityDeltas, 0, WindowSize);
            Array.Clear(this.realDeltas, 0, WindowSize);

            this.windowIndex = 0;
            this.windowCount = 0;
            this.unitySum = 0.0;
            this.realSum = 0.0;
            this.framesSinceTick = 0;

            this.previousTicks = this.reference != null ? this.reference.Ticks : 0;
            this.previousUnityTime = UnityEngine.Time.realtimeSinceStartupAsDouble;
        }

        /// <summary>
        /// Pushes one sample pair into the ring buffer and keeps the running sums current.
        /// </summary>
        /// <param name="_UnityDelta">Unity time that advanced since the previous sample.</param>
        /// <param name="_RealDelta">Real time that advanced since the previous sample.</param>
        private void Push(double _UnityDelta, double _RealDelta)
        {
            if (this.windowCount == WindowSize)
            {
                this.unitySum -= this.unityDeltas[this.windowIndex];
                this.realSum -= this.realDeltas[this.windowIndex];
            }
            else
            {
                this.windowCount++;
            }

            this.unityDeltas[this.windowIndex] = _UnityDelta;
            this.realDeltas[this.windowIndex] = _RealDelta;

            this.unitySum += _UnityDelta;
            this.realSum += _RealDelta;

            this.windowIndex = (this.windowIndex + 1) % WindowSize;

            if (this.windowCount == WindowSize && this.windowIndex == 0)
            {
                this.unitySum = 0.0;
                this.realSum = 0.0;

                for (int i = 0; i < WindowSize; i++)
                {
                    this.unitySum += this.unityDeltas[i];
                    this.realSum += this.realDeltas[i];
                }
            }
        }

        /// <summary>
        /// Classifies the current window.
        /// </summary>
        /// <param name="_SpeedFactor">Receives the measured speed factor (Unity elapsed / real elapsed).</param>
        /// <returns>The detected <see cref="EGameTimeDeviation"/>.</returns>
        private EGameTimeDeviation Classify(out float _SpeedFactor)
        {
            if (this.realSum <= 0.0)
            {
                _SpeedFactor = float.MaxValue;
                return EGameTimeDeviation.SpedUp;
            }

            double var_Factor = this.unitySum / this.realSum;

            _SpeedFactor = (float)var_Factor;

            if (Math.Abs(var_Factor - 1.0) < this.toleranceFactor)
            {
                return EGameTimeDeviation.None;
            }

            if (this.unitySum <= 0.0001)
            {
                return EGameTimeDeviation.Stopped;
            }

            return var_Factor < 1.0 ? EGameTimeDeviation.SlowedDown : EGameTimeDeviation.SpedUp;
        }

        /// <summary>
        /// Classifies the samples already merged in the window and returns that finding. Does not notify observers and
        /// does not push a new sample.
        /// </summary>
        /// <remarks>
        /// An empty window, or a window whose real-time sum is still zero, reports <see cref="EGameTimeDeviation.None"/>.
        /// <see cref="Classify"/> treats that empty sum as sped up, which is only meaningful once the automatic path has
        /// a real span to compare. The classification is already available, so the call returns it directly.
        /// </remarks>
        /// <returns>The current merged <see cref="GameTimeStatus"/>.</returns>
        public override IWatchedSubject ForceRead()
        {
            double var_Elapsed = this.reference != null ? this.reference.ElapsedSeconds : 0d;

            if (this.windowCount == 0 || this.realSum <= 0d)
            {
                return new GameTimeStatus(EGameTimeDeviation.None, 1f, var_Elapsed);
            }

            EGameTimeDeviation var_Deviation = this.Classify(out float var_SpeedFactor);

            return new GameTimeStatus(var_Deviation, var_SpeedFactor, var_Elapsed);
        }

        #endregion

        // Reference Clock
        #region Reference Clock

        /// <summary>
        /// Kernel-wait reference clock.
        /// </summary>
        private RealTimeReference reference;

        /// <summary>
        /// Reference ticks at the previous sample.
        /// </summary>
        private long previousTicks;

        /// <summary>
        /// <see cref="UnityEngine.Time.realtimeSinceStartupAsDouble"/> at the previous sample.
        /// </summary>
        private double previousUnityTime;

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <inheritdoc/>
        protected override void OnStart()
        {
            if (this.reference == null)
            {
                this.reference = new RealTimeReference();
            }

            this.reference.Start();

            this.ResetWindow();
        }

        /// <inheritdoc/>
        protected override void OnResume()
        {
            this.ResetWindow();
        }

        /// <inheritdoc/>
        protected override void OnStop()
        {
            if (this.reference != null)
            {
                this.reference.Stop();
            }
        }

        /// <inheritdoc/>
        protected override void OnDestroy()
        {
            base.OnDestroy();

            if (this.reference != null)
            {
                this.reference.Dispose();
                this.reference = null;
            }
        }

        /// <summary>
        /// Takes one sample when the reference clock has ticked, and publishes a <see cref="GameTimeStatus"/> once the window is full.
        /// </summary>
        protected override void OnUpdate()
        {
            if (this.reference == null || !this.reference.IsRunning)
            {
                return;
            }

            long var_Ticks = this.reference.Ticks;
            long var_TickDelta = var_Ticks - this.previousTicks;

            double var_UnityNow = UnityEngine.Time.realtimeSinceStartupAsDouble;
            double var_UnityDelta = var_UnityNow - this.previousUnityTime;

            if (var_TickDelta <= 0)
            {
                this.framesSinceTick++;

                if (this.framesSinceTick >= StalledFrameCount && var_UnityDelta > 0.0)
                {
                    this.framesSinceTick = 0;
                    this.Notify(new GameTimeStatus(EGameTimeDeviation.SpedUp, float.MaxValue, this.reference.ElapsedSeconds));
                }

                return;
            }

            this.framesSinceTick = 0;
            this.previousTicks = var_Ticks;
            this.previousUnityTime = var_UnityNow;

            if (var_UnityDelta < 0.0)
            {
                var_UnityDelta = 0.0;
            }

            this.Push(var_UnityDelta, var_TickDelta * RealTimeReference.IntervalSeconds);

            if (this.windowCount < WindowSize)
            {
                return;
            }

            EGameTimeDeviation var_Deviation = this.Classify(out float var_SpeedFactor);

            this.Notify(new GameTimeStatus(var_Deviation, var_SpeedFactor, this.reference.ElapsedSeconds));
        }

        /// <summary>
        /// Clears the window when the application regains focus.
        /// </summary>
        /// <param name="_Focus"><c>true</c> when the application gains focus; <c>false</c> when it loses focus.</param>
        private void OnApplicationFocus(bool _Focus)
        {
            if (_Focus)
            {
                this.ResetWindow();
            }
        }

        /// <summary>
        /// Clears the window when the application resumes.
        /// </summary>
        /// <param name="_Pause"><c>true</c> when the application is paused; <c>false</c> when it resumes.</param>
        private void OnApplicationPause(bool _Pause)
        {
            if (!_Pause)
            {
                this.ResetWindow();
            }
        }

        #endregion
    }
}
