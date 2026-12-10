// System
using System;

// Test
using NUnit.Framework;

// GUPS - AntiCheat
using GUPS.AntiCheat.Detector;
using GUPS.AntiCheat.Monitor.Time;

namespace GUPS.AntiCheat.Tests
{
    /// <summary>
    /// Edit-mode tests for internet-time parsing, retries, and the local base comparison.
    /// </summary>
    [TestFixture]
    public class DeviceTimeEventMonitor_Tests
    {
        /// <summary>
        /// The continuous comparison uses the tolerance directly. The default is 25 seconds.
        /// A wall clock that far ahead of the server is forward, and one that far behind is backward.
        /// </summary>
        [Test]
        public void InternetOffset_UsesTheSameTolerance()
        {
            const double var_Tolerance = 25d;

            Assert.IsTrue(DeviceTimeContinuousMonitor.IsWithinTolerance(24d, 0d, var_Tolerance));
            Assert.IsTrue(DeviceTimeContinuousMonitor.IsWithinTolerance(-24d, 0d, var_Tolerance));
            Assert.IsFalse(DeviceTimeContinuousMonitor.IsWithinTolerance(25d, 0d, var_Tolerance));
            Assert.IsFalse(DeviceTimeContinuousMonitor.IsWithinTolerance(-25d, 0d, var_Tolerance));

            Assert.AreEqual(EDeviceTimeDeviation.Forward, DeviceTimeContinuousMonitor.Classify(25d, 0d));
            Assert.AreEqual(EDeviceTimeDeviation.Backward, DeviceTimeContinuousMonitor.Classify(-25d, 0d));
        }

        /// <summary>
        /// The internet window adds half the round trip, so asymmetric delay inside the timeout is not a cheat, and
        /// one second for a server that reports whole seconds.
        /// </summary>
        [Test]
        public void IsInternetOffsetWithinTolerance_AddsHalfRoundTripAndResolution()
        {
            const double var_Tolerance = 1d;
            const double var_RoundTrip = 4d;

            Assert.IsTrue(DeviceTimeEventMonitor.IsInternetOffsetWithinTolerance(3.9d, var_Tolerance, var_RoundTrip));
            Assert.IsTrue(DeviceTimeEventMonitor.IsInternetOffsetWithinTolerance(-3.9d, var_Tolerance, var_RoundTrip));
            Assert.IsFalse(DeviceTimeEventMonitor.IsInternetOffsetWithinTolerance(4d, var_Tolerance, var_RoundTrip));
            Assert.IsFalse(DeviceTimeEventMonitor.IsInternetOffsetWithinTolerance(-4d, var_Tolerance, var_RoundTrip));

            Assert.IsTrue(DeviceTimeEventMonitor.IsInternetOffsetWithinTolerance(1.9d, var_Tolerance, 0d));
            Assert.IsFalse(DeviceTimeEventMonitor.IsInternetOffsetWithinTolerance(2d, var_Tolerance, 0d));
        }

        /// <summary>
        /// The retry delay doubles from 30 seconds and stops at 300 seconds. Smaller or invalid input starts over.
        /// </summary>
        [Test]
        public void NextRetryDelay_DoublesAndCaps()
        {
            Assert.AreEqual(60d, DeviceTimeEventMonitor.NextRetryDelay(30d));
            Assert.AreEqual(120d, DeviceTimeEventMonitor.NextRetryDelay(60d));
            Assert.AreEqual(240d, DeviceTimeEventMonitor.NextRetryDelay(120d));
            Assert.AreEqual(300d, DeviceTimeEventMonitor.NextRetryDelay(240d));
            Assert.AreEqual(300d, DeviceTimeEventMonitor.NextRetryDelay(300d));

            Assert.AreEqual(30d, DeviceTimeEventMonitor.NextRetryDelay(0d));
            Assert.AreEqual(30d, DeviceTimeEventMonitor.NextRetryDelay(double.NaN));
        }

        /// <summary>
        /// A round trip past the timeout, or one that is not a real duration, cannot be compared with the device clock.
        /// </summary>
        [Test]
        public void IsUsableRoundTrip_RejectsStalledAndNonFinite()
        {
            const double var_Timeout = 5d;

            Assert.IsTrue(DeviceTimeEventMonitor.IsUsableRoundTrip(0d, var_Timeout));
            Assert.IsTrue(DeviceTimeEventMonitor.IsUsableRoundTrip(5d, var_Timeout));
            Assert.IsFalse(DeviceTimeEventMonitor.IsUsableRoundTrip(5.001d, var_Timeout));
            Assert.IsFalse(DeviceTimeEventMonitor.IsUsableRoundTrip(-0.1d, var_Timeout));
            Assert.IsFalse(DeviceTimeEventMonitor.IsUsableRoundTrip(double.NaN, var_Timeout));
            Assert.IsFalse(DeviceTimeEventMonitor.IsUsableRoundTrip(double.PositiveInfinity, var_Timeout));
        }

        /// <summary>
        /// A Cloudflare <c>/cdn-cgi/trace</c> body is read from its <c>ts=</c> line, including the milliseconds.
        /// </summary>
        [Test]
        public void TryParseUnixTimestamp_CloudflareTrace()
        {
            const string var_Body = "fl=910f103\nh=cloudflare.com\nip=127.0.0.1\nts=1793701475.250\nvisit_scheme=https\nloc=DE\n";

            Assert.IsTrue(DeviceTimeEventMonitor.TryParseUnixTimestamp(var_Body, out DateTime var_Utc));
            Assert.AreEqual(new DateTime(2026, 11, 3, 10, 24, 35, 250, DateTimeKind.Utc), var_Utc);
            Assert.AreEqual(DateTimeKind.Utc, var_Utc.Kind);
        }

        /// <summary>
        /// A body that holds only a number is read as Unix seconds, or as Unix milliseconds when it is that large.
        /// </summary>
        [Test]
        public void TryParseUnixTimestamp_BareSecondsAndMilliseconds()
        {
            DateTime var_Expected = new DateTime(2026, 11, 3, 10, 24, 35, DateTimeKind.Utc);

            Assert.IsTrue(DeviceTimeEventMonitor.TryParseUnixTimestamp("1793701475", out DateTime var_Seconds));
            Assert.AreEqual(var_Expected, var_Seconds);

            Assert.IsTrue(DeviceTimeEventMonitor.TryParseUnixTimestamp(" 1793701475000\r\n", out DateTime var_Milliseconds));
            Assert.AreEqual(var_Expected, var_Milliseconds);
        }

        /// <summary>
        /// A bare number may have a fraction.
        /// </summary>
        [Test]
        public void TryParseUnixTimestamp_Fraction()
        {
            Assert.IsTrue(DeviceTimeEventMonitor.TryParseUnixTimestamp("1793701475.5", out DateTime var_Utc));
            Assert.AreEqual(new DateTime(2026, 11, 3, 10, 24, 35, 500, DateTimeKind.Utc), var_Utc);
        }

        /// <summary>
        /// A body without a <c>ts=</c> line that is not a number holds no timestamp.
        /// </summary>
        [Test]
        public void TryParseUnixTimestamp_MissingTs()
        {
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseUnixTimestamp("fl=910f103\nh=cloudflare.com\nloc=DE\n", out _));
        }

        /// <summary>
        /// Garbage, empty input, and times outside 2000 to 2100 are rejected.
        /// </summary>
        [Test]
        public void TryParseUnixTimestamp_RejectsGarbageAndOutOfRange()
        {
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseUnixTimestamp(null, out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseUnixTimestamp("", out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseUnixTimestamp("<html><body>Hello</body></html>", out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseUnixTimestamp("ts=abc", out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseUnixTimestamp("NaN", out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseUnixTimestamp("0", out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseUnixTimestamp("-1793701475", out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseUnixTimestamp("5000000000", out _));
        }

        /// <summary>
        /// An RFC 1123 <c>Date</c> header is read as UTC.
        /// </summary>
        [Test]
        public void TryParseHttpDate_Rfc1123()
        {
            Assert.IsTrue(DeviceTimeEventMonitor.TryParseHttpDate("Tue, 03 Nov 2026 10:18:00 GMT", out DateTime var_Utc));
            Assert.AreEqual(new DateTime(2026, 11, 3, 10, 18, 0, DateTimeKind.Utc), var_Utc);
            Assert.AreEqual(DateTimeKind.Utc, var_Utc.Kind);
        }

        /// <summary>
        /// A missing or malformed <c>Date</c> header is rejected.
        /// </summary>
        [Test]
        public void TryParseHttpDate_Invalid()
        {
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseHttpDate(null, out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseHttpDate("", out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseHttpDate("yesterday", out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryParseHttpDate("1793701475", out _));
        }

        /// <summary>
        /// A boot clock that has moved forward since the save is the same session. A missing boot sample is not.
        /// </summary>
        [Test]
        public void IsSameBootSession_RequiresBothSamplesAndNoRewind()
        {
            Assert.IsTrue(DeviceTimeEventMonitor.IsSameBootSession(true, true, 100d, 80d));
            Assert.IsTrue(DeviceTimeEventMonitor.IsSameBootSession(true, true, 80d, 80d));
            Assert.IsTrue(DeviceTimeEventMonitor.IsSameBootSession(true, true, 80.5d, 81d));
            Assert.IsFalse(DeviceTimeEventMonitor.IsSameBootSession(true, true, 10d, 80d));
            Assert.IsFalse(DeviceTimeEventMonitor.IsSameBootSession(false, true, 100d, 80d));
            Assert.IsFalse(DeviceTimeEventMonitor.IsSameBootSession(true, false, 100d, 80d));
        }

        /// <summary>
        /// In the same boot session the local anchor is the saved UTC plus boot elapsed. After a reboot it is the
        /// later of the device clock and the saved UTC.
        /// </summary>
        [Test]
        public void ChooseLocalAnchor_AdvancesWithBootOrKeepsTheLaterInstant()
        {
            DateTime var_Saved = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc);
            DateTime var_Device = new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc);

            Assert.AreEqual(var_Saved.AddSeconds(30d), DeviceTimeEventMonitor.ChooseLocalAnchor(var_Device, var_Saved, 130d, 100d, true));
            Assert.AreEqual(var_Saved, DeviceTimeEventMonitor.ChooseLocalAnchor(var_Device, var_Saved, 0d, 0d, false));
            Assert.AreEqual(var_Device.AddHours(2d), DeviceTimeEventMonitor.ChooseLocalAnchor(var_Device.AddHours(2d), var_Saved, 0d, 0d, false));
        }

        /// <summary>
        /// In the same boot session a difference past the tolerance is forward or backward. After a reboot only a
        /// device clock behind the saved UTC is reported.
        /// </summary>
        [Test]
        public void ClassifyAgainstExpected_SameBootAndReboot()
        {
            DateTime var_Expected = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc);

            Assert.AreEqual(EDeviceTimeDeviation.None, DeviceTimeEventMonitor.ClassifyAgainstExpected(var_Expected.AddSeconds(24d), var_Expected, 25d, true));
            Assert.AreEqual(EDeviceTimeDeviation.Forward, DeviceTimeEventMonitor.ClassifyAgainstExpected(var_Expected.AddSeconds(25d), var_Expected, 25d, true));
            Assert.AreEqual(EDeviceTimeDeviation.Backward, DeviceTimeEventMonitor.ClassifyAgainstExpected(var_Expected.AddSeconds(-25d), var_Expected, 25d, true));

            Assert.AreEqual(EDeviceTimeDeviation.None, DeviceTimeEventMonitor.ClassifyAgainstExpected(var_Expected.AddHours(5d), var_Expected, 25d, false));
            Assert.AreEqual(EDeviceTimeDeviation.Backward, DeviceTimeEventMonitor.ClassifyAgainstExpected(var_Expected.AddSeconds(-25d), var_Expected, 25d, false));
            Assert.AreEqual(EDeviceTimeDeviation.None, DeviceTimeEventMonitor.ClassifyAgainstExpected(var_Expected.AddSeconds(-24d), var_Expected, 25d, false));
        }

        /// <summary>
        /// A packed record round-trips, including flags stored as <c>0</c>, and garbage is rejected.
        /// </summary>
        [Test]
        public void DeviceTimeStore_FormatAndParse()
        {
            DeviceTimeStore.Record var_Record = new DeviceTimeStore.Record
            {
                Utc = new DateTime(2026, 11, 3, 10, 24, 35, DateTimeKind.Utc),
                ServerResolved = true,
                BootSeconds = 12345.6789d,
                HasBoot = true
            };

            Assert.IsTrue(DeviceTimeStore.TryParse(DeviceTimeStore.Format(var_Record), out DeviceTimeStore.Record var_Parsed));
            Assert.AreEqual(var_Record.Utc, var_Parsed.Utc);
            Assert.IsTrue(var_Parsed.ServerResolved);
            Assert.AreEqual(var_Record.BootSeconds, var_Parsed.BootSeconds, 1e-9d);
            Assert.IsTrue(var_Parsed.HasBoot);

            DeviceTimeStore.Record var_Local = new DeviceTimeStore.Record
            {
                Utc = var_Record.Utc,
                ServerResolved = false,
                BootSeconds = 0d,
                HasBoot = false
            };

            Assert.IsTrue(DeviceTimeStore.TryParse(DeviceTimeStore.Format(var_Local), out DeviceTimeStore.Record var_LocalParsed));
            Assert.AreEqual(var_Local.Utc, var_LocalParsed.Utc);
            Assert.IsFalse(var_LocalParsed.ServerResolved);
            Assert.AreEqual(0d, var_LocalParsed.BootSeconds, 1e-9d);
            Assert.IsFalse(var_LocalParsed.HasBoot);

            Assert.IsFalse(DeviceTimeStore.TryParse(null, out _));
            Assert.IsFalse(DeviceTimeStore.TryParse("", out _));
            Assert.IsFalse(DeviceTimeStore.TryParse("not-a-record", out _));
            Assert.IsFalse(DeviceTimeStore.TryParse("1|2|3", out _));
            Assert.IsFalse(DeviceTimeStore.TryParse("0|2|0|0", out _));
            Assert.IsFalse(DeviceTimeStore.TryParse("0|0|NaN|0", out _));
        }

        /// <summary>
        /// A read that started on the boot-time clock keeps that clock. Unity real time is used when the
        /// boot clock was not captured or can no longer be read.
        /// </summary>
        [Test]
        public void ElapsedRoundTrip_PrefersTheBootClock()
        {
            Assert.AreEqual(12d, DeviceTimeEventMonitor.ElapsedRoundTrip(true, true, 12d, 1d));
            Assert.AreEqual(1d, DeviceTimeEventMonitor.ElapsedRoundTrip(true, false, 12d, 1d));
            Assert.AreEqual(4d, DeviceTimeEventMonitor.ElapsedRoundTrip(false, true, 12d, 4d));
            Assert.AreEqual(4d, DeviceTimeEventMonitor.ElapsedRoundTrip(false, false, 12d, 4d));
        }

        /// <summary>
        /// Trusted UTC continues by the Unity real time elapsed since the last boot sample.
        /// </summary>
        [Test]
        public void ContinueUtc_KeepsElapsedRealtime()
        {
            DateTime var_Cached = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc);

            Assert.AreEqual(var_Cached.AddSeconds(60d), DeviceTimeCheatingDetector.ContinueUtc(var_Cached, 100d, 160d));
        }

        /// <summary>
        /// A normal advance is applied. A non-finite delta, or one that leaves DateTime, is rejected.
        /// </summary>
        [Test]
        public void TryAdvanceUtc_RejectsADeltaThatDoesNotFit()
        {
            DateTime var_Utc = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc);

            Assert.IsTrue(DeviceTimeEventMonitor.TryAdvanceUtc(var_Utc, 30d, out DateTime var_Advanced));
            Assert.AreEqual(var_Utc.AddSeconds(30d), var_Advanced);

            Assert.IsFalse(DeviceTimeEventMonitor.TryAdvanceUtc(DateTime.MaxValue, 1d, out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryAdvanceUtc(DateTime.MinValue, -1d, out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryAdvanceUtc(var_Utc, Double.NaN, out _));
            Assert.IsFalse(DeviceTimeEventMonitor.TryAdvanceUtc(var_Utc, Double.PositiveInfinity, out _));
        }

        /// <summary>
        /// A same-boot delta that does not fit in DateTime uses the reboot rule instead of throwing.
        /// </summary>
        [Test]
        public void ChooseLocalAnchor_HugeBootDeltaUsesTheLaterInstant()
        {
            DateTime var_Saved = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc);
            DateTime var_Ahead = var_Saved.AddHours(1d);
            DateTime var_Behind = var_Saved.AddHours(-2d);

            Assert.AreEqual(var_Ahead, DeviceTimeEventMonitor.ChooseLocalAnchor(var_Ahead, var_Saved, 1e20d, 0d, true));
            Assert.AreEqual(var_Saved, DeviceTimeEventMonitor.ChooseLocalAnchor(var_Behind, var_Saved, 1e20d, 0d, true));
        }

        /// <summary>
        /// A SHA-1 thumbprint is 40 hex digits. Separators are ignored. A longer hash is not.
        /// </summary>
        [Test]
        public void IsSha1Thumbprint_RequiresFortyHexDigits()
        {
            Assert.IsTrue(DeviceTimeEventMonitor.IsSha1Thumbprint("0123456789ABCDEF0123456789ABCDEF01234567"));
            Assert.IsTrue(DeviceTimeEventMonitor.IsSha1Thumbprint("01:23:45:67:89:AB:CD:EF:01:23:45:67:89:AB:CD:EF:01:23:45:67"));
            Assert.IsFalse(DeviceTimeEventMonitor.IsSha1Thumbprint(null));
            Assert.IsFalse(DeviceTimeEventMonitor.IsSha1Thumbprint(""));
            Assert.IsFalse(DeviceTimeEventMonitor.IsSha1Thumbprint("AA"));
            Assert.IsFalse(DeviceTimeEventMonitor.IsSha1Thumbprint("0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF"));
        }
    }
}
