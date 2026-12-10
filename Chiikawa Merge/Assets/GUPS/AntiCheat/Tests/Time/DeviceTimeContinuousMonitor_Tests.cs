// System
using System;

// Test
using NUnit.Framework;

// Unity
using UnityEngine;
using UnityEngine.TestTools;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Time;

namespace GUPS.AntiCheat.Tests
{
    /// <summary>
    /// Edit-mode tests for the continuous device-clock comparison and the boot-time clock.
    /// </summary>
    [TestFixture]
    public class DeviceTimeContinuousMonitor_Tests
    {
        /// <summary>
        /// A backward wall-clock step is behind boot time, not a frozen clock.
        /// </summary>
        [Test]
        public void Classify_Rewind_IsBackward()
        {
            Assert.AreEqual(EDeviceTimeDeviation.Backward, DeviceTimeContinuousMonitor.Classify(-10d, 1d));
            Assert.AreEqual(EDeviceTimeDeviation.Backward, DeviceTimeContinuousMonitor.Classify(-0.002d, 6d));
        }

        /// <summary>
        /// A wall clock that does not move while boot time does is stopped.
        /// </summary>
        [Test]
        public void Classify_Freeze_IsStopped()
        {
            Assert.AreEqual(EDeviceTimeDeviation.Stopped, DeviceTimeContinuousMonitor.Classify(0d, 8d));
            Assert.AreEqual(EDeviceTimeDeviation.Stopped, DeviceTimeContinuousMonitor.Classify(0.001d, 8d));
        }

        /// <summary>
        /// A wall clock that advances, but by less than boot time, is still behind it.
        /// </summary>
        [Test]
        public void Classify_Slowdown_IsBackward()
        {
            Assert.AreEqual(EDeviceTimeDeviation.Backward, DeviceTimeContinuousMonitor.Classify(4d, 10d));
        }

        /// <summary>
        /// A wall clock that advances by more than boot time is ahead of it.
        /// </summary>
        [Test]
        public void Classify_Forward_IsForward()
        {
            Assert.AreEqual(EDeviceTimeDeviation.Forward, DeviceTimeContinuousMonitor.Classify(12d, 4d));
        }

        /// <summary>
        /// Disagreement below the tolerance is not a deviation. Disagreement at the tolerance is outside it.
        /// </summary>
        [Test]
        public void IsWithinTolerance_UsesAbsoluteDifference()
        {
            Assert.IsTrue(DeviceTimeContinuousMonitor.IsWithinTolerance(100d, 103d, 5d));
            Assert.IsTrue(DeviceTimeContinuousMonitor.IsWithinTolerance(103d, 100d, 5d));
            Assert.IsFalse(DeviceTimeContinuousMonitor.IsWithinTolerance(100d, 105d, 5d));
            Assert.IsFalse(DeviceTimeContinuousMonitor.IsWithinTolerance(100d, 106d, 5d));
        }

        /// <summary>
        /// A rewind or a jump is classified at once. A slow or stopped clock waits until the reference has moved the
        /// minimum span, so one short frame is not reported as stopped and the next as backward.
        /// </summary>
        [Test]
        public void CanClassify_DefersShortSpans()
        {
            const double var_MinSpan = 1d;

            Assert.IsTrue(DeviceTimeContinuousMonitor.CanClassify(-10d, 0.005d, var_MinSpan));
            Assert.IsTrue(DeviceTimeContinuousMonitor.CanClassify(25.005d, 0.005d, var_MinSpan));
            Assert.IsFalse(DeviceTimeContinuousMonitor.CanClassify(0.0005d, 0.005d, var_MinSpan));
            Assert.IsFalse(DeviceTimeContinuousMonitor.CanClassify(0d, 0.005d, var_MinSpan));
            Assert.IsTrue(DeviceTimeContinuousMonitor.CanClassify(0.1d, 1d, var_MinSpan));
            Assert.IsTrue(DeviceTimeContinuousMonitor.CanClassify(0d, 1d, var_MinSpan));
        }

        /// <summary>
        /// Only wall time that ran while the reference was stopped is forgiven. A reference that kept up, moved
        /// further than the wall clock, or ran for more than a second was never frozen, so the wall-clock change is
        /// left for the normal comparison.
        /// </summary>
        [Test]
        public void FrozenReferenceGap_ForgivesOnlyAFrozenReference()
        {
            Assert.AreEqual(20d, DeviceTimeContinuousMonitor.FrozenReferenceGap(20d, 0d));
            Assert.AreEqual(19.5d, DeviceTimeContinuousMonitor.FrozenReferenceGap(20d, 0.5d), 1e-9d);
            Assert.AreEqual(0d, DeviceTimeContinuousMonitor.FrozenReferenceGap(20d, 20d));
            Assert.AreEqual(0d, DeviceTimeContinuousMonitor.FrozenReferenceGap(10d, 12d));
            Assert.AreEqual(0d, DeviceTimeContinuousMonitor.FrozenReferenceGap(0.001d, 0d));
            Assert.AreEqual(0.002d, DeviceTimeContinuousMonitor.FrozenReferenceGap(0.002d, 0d));
            Assert.AreEqual(0d, DeviceTimeContinuousMonitor.FrozenReferenceGap(double.NaN, 0d));
            Assert.AreEqual(0d, DeviceTimeContinuousMonitor.FrozenReferenceGap(20d, double.NaN));

            Assert.AreEqual(0d, DeviceTimeContinuousMonitor.FrozenReferenceGap(18000d, 10d));
            Assert.AreEqual(0d, DeviceTimeContinuousMonitor.FrozenReferenceGap(3600d, 5d));
        }

        /// <summary>
        /// A status carries the check that produced it, so observers can track the clock check and the internet
        /// check separately.
        /// </summary>
        [Test]
        public void DeviceTimeStatus_CarriesCheckAndDeviation()
        {
            DeviceTimeStatus var_Clock = new DeviceTimeStatus(EDeviceTimeCheck.Clock, EDeviceTimeDeviation.Backward);
            DeviceTimeStatus var_Internet = new DeviceTimeStatus(EDeviceTimeCheck.Internet, EDeviceTimeDeviation.None);
            DeviceTimeStatus var_Local = new DeviceTimeStatus(EDeviceTimeCheck.Local, EDeviceTimeDeviation.Forward);

            Assert.AreEqual(EDeviceTimeCheck.Clock, var_Clock.Check);
            Assert.AreEqual(EDeviceTimeDeviation.Backward, var_Clock.Deviation);
            Assert.AreEqual(EDeviceTimeCheck.Internet, var_Internet.Check);
            Assert.AreEqual(EDeviceTimeDeviation.None, var_Internet.Deviation);
            Assert.AreEqual(EDeviceTimeCheck.Local, var_Local.Check);
            Assert.AreEqual(EDeviceTimeDeviation.Forward, var_Local.Deviation);
        }

        /// <summary>
        /// Platforms with a boot-time clock expose it, and a later read does not move backwards. Skipped on WebGL, QNX,
        /// and consoles other than Xbox, where <see cref="UptimeReference.TryGetSeconds"/> returns <c>false</c> by design.
        /// </summary>
        [Test]
#if UNITY_2022_3_OR_NEWER
        [UnityPlatform(
            RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor,
            RuntimePlatform.WindowsPlayer, RuntimePlatform.OSXPlayer, RuntimePlatform.LinuxPlayer,
            RuntimePlatform.WSAPlayerX86, RuntimePlatform.WSAPlayerX64, RuntimePlatform.WSAPlayerARM,
            RuntimePlatform.GameCoreXboxOne, RuntimePlatform.GameCoreXboxSeries,
            RuntimePlatform.IPhonePlayer, RuntimePlatform.tvOS, RuntimePlatform.VisionOS, RuntimePlatform.Android,
#if !UNITY_6000_0_OR_NEWER
            RuntimePlatform.EmbeddedLinuxArm32,
#endif
            RuntimePlatform.EmbeddedLinuxArm64,
#if !UNITY_6000_0_OR_NEWER
            RuntimePlatform.EmbeddedLinuxX86,
#endif
            RuntimePlatform.EmbeddedLinuxX64)]
#else
        [UnityPlatform(
            RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor,
            RuntimePlatform.WindowsPlayer, RuntimePlatform.OSXPlayer, RuntimePlatform.LinuxPlayer,
            RuntimePlatform.WSAPlayerX86, RuntimePlatform.WSAPlayerX64, RuntimePlatform.WSAPlayerARM,
            RuntimePlatform.GameCoreXboxOne, RuntimePlatform.GameCoreXboxSeries,
            RuntimePlatform.IPhonePlayer, RuntimePlatform.tvOS, RuntimePlatform.Android,
            RuntimePlatform.EmbeddedLinuxArm32, RuntimePlatform.EmbeddedLinuxArm64,
            RuntimePlatform.EmbeddedLinuxX86, RuntimePlatform.EmbeddedLinuxX64)]
#endif
        public void TryGetSeconds_SucceedsAndDoesNotGoBackwards()
        {
            Assert.IsTrue(UptimeReference.TryGetSeconds(out double var_First));
            Assert.IsTrue(UptimeReference.TryGetSeconds(out double var_Second));
            Assert.IsTrue(var_Second >= var_First);
        }

        /// <summary>
        /// Moving the comparison onto another clock keeps the elapsed times and the span since the last
        /// in-tolerance sample, so a forward jump stays a forward jump.
        /// </summary>
        [Test]
        public void ContinueOnNewClock_PreservesTheDisagreement()
        {
            DateTime var_Anchor = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc);
            DeviceTimeContinuousMonitor.ClockBaseline var_Previous = new DeviceTimeContinuousMonitor.ClockBaseline
            {
                AnchorWall = var_Anchor,
                AnchorReference = 1000d,
                LastGoodWall = var_Anchor.AddSeconds(10d),
                LastGoodReference = 1010d,
                LastSampleWall = var_Anchor.AddSeconds(80d),
                LastSampleReference = 1040d
            };

            DateTime var_WallNow = var_Anchor.AddHours(2d);
            DeviceTimeContinuousMonitor.ClockBaseline var_Next = DeviceTimeContinuousMonitor.ContinueOnNewClock(var_Previous, var_WallNow, 50d);

            Assert.AreEqual(80d, (var_Next.LastSampleWall - var_Next.AnchorWall).TotalSeconds, 1e-6d);
            Assert.AreEqual(40d, var_Next.LastSampleReference - var_Next.AnchorReference, 1e-6d);
            Assert.AreEqual(70d, (var_Next.LastSampleWall - var_Next.LastGoodWall).TotalSeconds, 1e-6d);
            Assert.AreEqual(30d, var_Next.LastSampleReference - var_Next.LastGoodReference, 1e-6d);

            double var_DeviceElapsed = (var_Next.LastSampleWall - var_Next.AnchorWall).TotalSeconds;
            double var_ReferenceElapsed = var_Next.LastSampleReference - var_Next.AnchorReference;
            Assert.IsFalse(DeviceTimeContinuousMonitor.IsWithinTolerance(var_DeviceElapsed, var_ReferenceElapsed, 25d));

            double var_DeviceSpan = (var_Next.LastSampleWall - var_Next.LastGoodWall).TotalSeconds;
            double var_ReferenceSpan = var_Next.LastSampleReference - var_Next.LastGoodReference;
            Assert.AreEqual(EDeviceTimeDeviation.Forward, DeviceTimeContinuousMonitor.Classify(var_DeviceSpan, var_ReferenceSpan));
        }
    }
}
