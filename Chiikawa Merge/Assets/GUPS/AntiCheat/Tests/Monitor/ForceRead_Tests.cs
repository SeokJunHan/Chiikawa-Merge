// System
using System;
using System.Reflection;

// Test
using NUnit.Framework;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Async;
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor;
using GUPS.AntiCheat.Monitor.Android;
using GUPS.AntiCheat.Monitor.Desktop;
using GUPS.AntiCheat.Monitor.IOS;
using GUPS.AntiCheat.Monitor.Time;

namespace GUPS.AntiCheat.Tests
{
    /// <summary>
    /// Edit-mode tests for <see cref="GUPS.AntiCheat.Monitor.AMonitor{TWatchedSubject}.ForceRead"/>.
    /// </summary>
    [TestFixture]
    public class ForceRead_Tests
    {
        /// <summary>
        /// Counts subjects a monitor publishes. A manual read must leave this at zero.
        /// </summary>
        private sealed class RecordingObserver : IObserver<IWatchedSubject>
        {
            /// <summary>
            /// Gets how many subjects were published.
            /// </summary>
            public int Count { get; private set; }

            /// <inheritdoc/>
            public void OnNext(IWatchedSubject _Value)
            {
                this.Count++;
            }

            /// <inheritdoc/>
            public void OnError(Exception _Error)
            {
            }

            /// <inheritdoc/>
            public void OnCompleted()
            {
            }
        }

        /// <summary>
        /// The object the monitors are added to.
        /// </summary>
        private GameObject host;

        /// <summary>
        /// Creates the host object.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            this.host = new GameObject("ForceRead");
        }

        /// <summary>
        /// Destroys the host object.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(this.host);
        }

        /// <summary>
        /// An empty game-time window is not a speed-up.
        /// </summary>
        [Test]
        public void GameTime_EmptyWindow_ReturnsNone()
        {
            GameTimeMonitor var_Monitor = this.host.AddComponent<GameTimeMonitor>();
            RecordingObserver var_Observer = this.Subscribe(var_Monitor);

            GameTimeStatus var_Status = (GameTimeStatus)ReadNow(var_Monitor);
            SubjectRequest var_Read = var_Monitor.ForceReadAsync();
            GameTimeStatus var_Async = (GameTimeStatus)var_Read.subject;

            Assert.IsTrue(var_Read.isDone);
            Assert.AreEqual(EGameTimeDeviation.None, var_Status.Deviation);
            Assert.AreEqual(1f, var_Status.SpeedFactor);
            Assert.AreEqual(var_Status.Deviation, var_Async.Deviation);
            Assert.AreEqual(var_Status.SpeedFactor, var_Async.SpeedFactor);
            Assert.AreEqual(0, var_Observer.Count);
        }

        /// <summary>
        /// A window whose real-time sum is still zero stays clean. The automatic classifier treats that sum as sped up.
        /// </summary>
        [Test]
        public void GameTime_ZeroRealSum_ReturnsNone()
        {
            GameTimeMonitor var_Monitor = this.host.AddComponent<GameTimeMonitor>();
            RecordingObserver var_Observer = this.Subscribe(var_Monitor);

            SetField(var_Monitor, "windowCount", 4);
            SetField(var_Monitor, "unitySum", 8d);
            SetField(var_Monitor, "realSum", 0d);

            GameTimeStatus var_Status = (GameTimeStatus)ReadNow(var_Monitor);

            Assert.AreEqual(EGameTimeDeviation.None, var_Status.Deviation);
            Assert.AreEqual(1f, var_Status.SpeedFactor);
            Assert.AreEqual(0, var_Observer.Count);
        }

        /// <summary>
        /// A merged window inside the tolerance returns no deviation.
        /// </summary>
        [Test]
        public void GameTime_MatchingWindow_ReturnsNone()
        {
            GameTimeMonitor var_Monitor = this.host.AddComponent<GameTimeMonitor>();

            SetField(var_Monitor, "windowCount", 10);
            SetField(var_Monitor, "unitySum", 10d);
            SetField(var_Monitor, "realSum", 10d);

            GameTimeStatus var_Status = (GameTimeStatus)ReadNow(var_Monitor);

            Assert.AreEqual(EGameTimeDeviation.None, var_Status.Deviation);
            Assert.AreEqual(1f, var_Status.SpeedFactor, 0.0001f);
        }

        /// <summary>
        /// A merged window that is slow returns that deviation and does not publish it.
        /// </summary>
        [Test]
        public void GameTime_SlowWindow_ReturnsSlowedDown()
        {
            GameTimeMonitor var_Monitor = this.host.AddComponent<GameTimeMonitor>();
            RecordingObserver var_Observer = this.Subscribe(var_Monitor);

            SetField(var_Monitor, "windowCount", 10);
            SetField(var_Monitor, "unitySum", 5d);
            SetField(var_Monitor, "realSum", 10d);

            GameTimeStatus var_Status = (GameTimeStatus)ReadNow(var_Monitor);

            Assert.AreEqual(EGameTimeDeviation.SlowedDown, var_Status.Deviation);
            Assert.AreEqual(0.5f, var_Status.SpeedFactor, 0.0001f);
            Assert.AreEqual(0, var_Observer.Count);
        }

        /// <summary>
        /// A factor of 1.2 is inside the 0.25 tolerance. A factor of 1.3 is outside it and is sped up.
        /// </summary>
        [Test]
        public void GameTime_FastWindow_ReturnsSpedUp()
        {
            GameTimeMonitor var_Inside = this.host.AddComponent<GameTimeMonitor>();
            SetField(var_Inside, "windowCount", 10);
            SetField(var_Inside, "unitySum", 12d);
            SetField(var_Inside, "realSum", 10d);

            GameTimeStatus var_InsideStatus = (GameTimeStatus)ReadNow(var_Inside);

            Assert.AreEqual(EGameTimeDeviation.None, var_InsideStatus.Deviation);
            Assert.AreEqual(1.2f, var_InsideStatus.SpeedFactor, 0.0001f);

            GameTimeMonitor var_Outside = this.host.AddComponent<GameTimeMonitor>();
            SetField(var_Outside, "windowCount", 10);
            SetField(var_Outside, "unitySum", 13d);
            SetField(var_Outside, "realSum", 10d);

            GameTimeStatus var_OutsideStatus = (GameTimeStatus)ReadNow(var_Outside);

            Assert.AreEqual(EGameTimeDeviation.SpedUp, var_OutsideStatus.Deviation);
            Assert.AreEqual(1.3f, var_OutsideStatus.SpeedFactor, 0.0001f);
        }

        /// <summary>
        /// A window whose Unity time did not advance is stopped, not slowed down.
        /// </summary>
        [Test]
        public void GameTime_FrozenWindow_ReturnsStopped()
        {
            GameTimeMonitor var_Monitor = this.host.AddComponent<GameTimeMonitor>();

            SetField(var_Monitor, "windowCount", 10);
            SetField(var_Monitor, "unitySum", 0d);
            SetField(var_Monitor, "realSum", 10d);

            GameTimeStatus var_Status = (GameTimeStatus)ReadNow(var_Monitor);

            Assert.AreEqual(EGameTimeDeviation.Stopped, var_Status.Deviation);
            Assert.AreEqual(0f, var_Status.SpeedFactor, 0.0001f);
        }

        /// <summary>
        /// A continuous clock that has not been anchored is clean, and the read does not publish.
        /// </summary>
        [Test]
        public void DeviceTimeContinuous_BeforeAnchor_ReturnsNone()
        {
            DeviceTimeContinuousMonitor var_Monitor = this.host.AddComponent<DeviceTimeContinuousMonitor>();
            RecordingObserver var_Observer = this.Subscribe(var_Monitor);

            DeviceTimeStatus var_Status = (DeviceTimeStatus)ReadNow(var_Monitor);

            Assert.AreEqual(EDeviceTimeCheck.Clock, var_Status.Check);
            Assert.AreEqual(EDeviceTimeDeviation.None, var_Status.Deviation);
            Assert.AreEqual(0, var_Observer.Count);
        }

        /// <summary>
        /// The Android install-source read in the editor returns a failed source and does not publish it.
        /// </summary>
        [Test]
        public void AndroidSource_InEditor_ReturnsFailedWithoutNotifying()
        {
            AndroidPackageSourceMonitor var_Monitor = this.host.AddComponent<AndroidPackageSourceMonitor>();
            RecordingObserver var_Observer = this.Subscribe(var_Monitor);

            AndroidSourceStatus var_Status = (AndroidSourceStatus)ReadNow(var_Monitor);

            Assert.IsTrue(var_Status.FailedToRetrieveData);
            Assert.AreEqual(EAndroidAppStore.Unknown, var_Status.AppStoreSource);
            Assert.AreEqual(0, var_Observer.Count);
        }

        /// <summary>
        /// The desktop install-source read in the editor returns a failed source and does not publish it.
        /// </summary>
        [Test]
        public void DesktopSource_InEditor_ReturnsFailedWithoutNotifying()
        {
            DesktopPackageSourceMonitor var_Monitor = this.host.AddComponent<DesktopPackageSourceMonitor>();
            RecordingObserver var_Observer = this.Subscribe(var_Monitor);

            DesktopSourceStatus var_Status = (DesktopSourceStatus)ReadNow(var_Monitor);

            Assert.IsTrue(var_Status.FailedToRetrieveData);
            Assert.AreEqual(EDesktopAppStore.Unknown, var_Status.AppStoreSource);
            Assert.AreEqual(0, var_Observer.Count);
        }

        /// <summary>
        /// The editor has no native iOS reader, so the read returns a failed source and does not publish it.
        /// </summary>
        [Test]
        public void IosSource_InEditor_ReturnsFailedWithoutNotifying()
        {
            IOSPackageSourceMonitor var_Monitor = this.host.AddComponent<IOSPackageSourceMonitor>();
            RecordingObserver var_Observer = this.Subscribe(var_Monitor);

            IOSSourceStatus var_Status = (IOSSourceStatus)ReadNow(var_Monitor);
            SubjectRequest var_Read = var_Monitor.ForceReadAsync();
            IOSSourceStatus var_Async = (IOSSourceStatus)var_Read.subject;

            Assert.IsTrue(var_Status.FailedToRetrieveData);
            Assert.AreEqual(EIOSAppStore.Unknown, var_Status.AppStoreSource);
            Assert.IsTrue(var_Read.isDone);
            Assert.AreEqual(var_Status.FailedToRetrieveData, var_Async.FailedToRetrieveData);
            Assert.AreEqual(var_Status.AppStoreSource, var_Async.AppStoreSource);
            Assert.AreEqual(0, var_Observer.Count);
        }

        /// <summary>
        /// The device-time read returns the local comparison and does not publish it.
        /// </summary>
        [Test]
        public void DeviceTimeEvent_ReturnsLocalWithoutNotifying()
        {
            DeviceTimeEventMonitor var_Monitor = this.host.AddComponent<DeviceTimeEventMonitor>();
            RecordingObserver var_Observer = this.Subscribe(var_Monitor);

            DeviceTimeStatus var_Blocking = (DeviceTimeStatus)var_Monitor.ForceRead();
            SubjectRequest var_Read = var_Monitor.ForceReadAsync();
            DeviceTimeStatus var_Async = (DeviceTimeStatus)var_Read.subject;

            Assert.IsTrue(var_Read.isDone);
            Assert.AreEqual(EDeviceTimeCheck.Local, var_Blocking.Check);
            Assert.AreEqual(var_Blocking.Check, var_Async.Check);
            Assert.AreEqual(var_Blocking.Deviation, var_Async.Deviation);
            Assert.AreEqual(0, var_Observer.Count);
        }

        /// <summary>
        /// Runs a manual read.
        /// </summary>
        /// <param name="_Monitor">The monitor to read.</param>
        /// <returns>The finding.</returns>
        private static IWatchedSubject ReadNow<TWatchedSubject>(AMonitor<TWatchedSubject> _Monitor)
            where TWatchedSubject : class, IWatchedSubject
        {
            return _Monitor.ForceRead();
        }

        /// <summary>
        /// Subscribes an observer that counts published subjects.
        /// </summary>
        /// <param name="_Monitor">The monitor to watch.</param>
        /// <returns>The observer.</returns>
        private RecordingObserver Subscribe<TWatchedSubject>(AMonitor<TWatchedSubject> _Monitor)
            where TWatchedSubject : class, IWatchedSubject
        {
            RecordingObserver var_Observer = new RecordingObserver();
            _Monitor.Subscribe(var_Observer);

            return var_Observer;
        }

        /// <summary>
        /// Writes a non-public instance field.
        /// </summary>
        /// <param name="_Target">The instance to write.</param>
        /// <param name="_Name">The field name.</param>
        /// <param name="_Value">The value to store.</param>
        private static void SetField(object _Target, String _Name, object _Value)
        {
            FieldInfo var_Field = _Target.GetType().GetField(_Name, BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.IsNotNull(var_Field);

            var_Field.SetValue(_Target, _Value);
        }
    }
}
