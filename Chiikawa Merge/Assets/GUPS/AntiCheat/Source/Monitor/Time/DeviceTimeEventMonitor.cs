// System
using System;
using System.Collections;
using System.Globalization;
#if !UNITY_WEBGL || UNITY_EDITOR
using System.Security.Cryptography;
using System.Text;
#endif

// Unity
using UnityEngine;
using UnityEngine.Networking;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Async;
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Reads trusted UTC from the internet and from the saved local base.
    /// </summary>
    /// <seealso cref="DeviceTimeContinuousMonitor"/>
    public class DeviceTimeEventMonitor : AMonitor<IWatchedSubject>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Device Time Event Monitor";

        #endregion

        // Time Deviation
        #region Time Deviation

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
        /// Classification from the latest internet read.
        /// </summary>
        private EDeviceTimeDeviation internetDeviation = EDeviceTimeDeviation.None;

        /// <summary>
        /// Internet classification last sent to observers.
        /// </summary>
        private EDeviceTimeDeviation publishedInternet = EDeviceTimeDeviation.None;

        /// <summary>
        /// Classification from the local-base comparison.
        /// </summary>
        private EDeviceTimeDeviation localDeviation = EDeviceTimeDeviation.None;

        /// <summary>
        /// Local classification last sent to observers.
        /// </summary>
        private EDeviceTimeDeviation publishedLocal = EDeviceTimeDeviation.None;

        /// <summary>
        /// Reports whether a round trip is short enough to compare with the device clock.
        /// </summary>
        /// <param name="_RoundTripSeconds">Seconds from send until the coroutine resumed.</param>
        /// <param name="_TimeoutSeconds">Longest round trip that is still comparable.</param>
        /// <returns><c>true</c> when the round trip is finite and inside the timeout.</returns>
        internal static bool IsUsableRoundTrip(double _RoundTripSeconds, double _TimeoutSeconds)
        {
            return !Double.IsNaN(_RoundTripSeconds)
                && !Double.IsInfinity(_RoundTripSeconds)
                && _RoundTripSeconds >= 0d
                && _RoundTripSeconds <= _TimeoutSeconds;
        }

        /// <summary>
        /// Reports whether a device-minus-server offset is inside the allowed window.
        /// </summary>
        /// <param name="_OffsetSeconds">Device UTC minus server UTC, in seconds.</param>
        /// <param name="_ToleranceSeconds">Allowed clock difference in seconds.</param>
        /// <param name="_RoundTripSeconds">Seconds from send until the coroutine resumed.</param>
        /// <returns><c>true</c> when the absolute offset is below the widened window.</returns>
        internal static bool IsInternetOffsetWithinTolerance(double _OffsetSeconds, double _ToleranceSeconds, double _RoundTripSeconds)
        {
            return Math.Abs(_OffsetSeconds) < _ToleranceSeconds + (_RoundTripSeconds / 2d) + ServerTimeResolutionSeconds;
        }

        /// <summary>
        /// Reports whether the saved boot sample and the current boot sample belong to the same boot.
        /// </summary>
        /// <param name="_SavedHasBoot">Whether the saved record included a boot-clock sample.</param>
        /// <param name="_NowHasBoot">Whether a boot-clock sample is available now.</param>
        /// <param name="_NowBoot">Current boot-clock seconds.</param>
        /// <param name="_SavedBoot">Saved boot-clock seconds.</param>
        /// <returns><c>true</c> when both samples exist and the clock has not gone backwards.</returns>
        internal static bool IsSameBootSession(bool _SavedHasBoot, bool _NowHasBoot, double _NowBoot, double _SavedBoot)
        {
            if (!_SavedHasBoot || !_NowHasBoot)
            {
                return false;
            }

            return _NowBoot + 1d >= _SavedBoot;
        }

        /// <summary>
        /// Chooses the local UTC anchor from the device clock and the saved record.
        /// </summary>
        /// <param name="_DeviceUtc">The device wall clock now.</param>
        /// <param name="_SavedUtc">The trusted UTC from the previous session.</param>
        /// <param name="_NowBoot">Current boot-clock seconds.</param>
        /// <param name="_SavedBoot">Saved boot-clock seconds.</param>
        /// <param name="_SameBootSession">Whether both samples belong to the same boot.</param>
        /// <returns>The local UTC anchor.</returns>
        internal static DateTime ChooseLocalAnchor(DateTime _DeviceUtc, DateTime _SavedUtc, double _NowBoot, double _SavedBoot, bool _SameBootSession)
        {
            if (_SameBootSession && TryAdvanceUtc(_SavedUtc, _NowBoot - _SavedBoot, out DateTime var_Advanced))
            {
                return var_Advanced;
            }

            return _DeviceUtc >= _SavedUtc ? _DeviceUtc : _SavedUtc;
        }

        /// <summary>
        /// Adds <paramref name="_Seconds"/> to <paramref name="_Utc"/> when the result fits in <see cref="DateTime"/>.
        /// </summary>
        /// <param name="_Utc">The instant to advance.</param>
        /// <param name="_Seconds">Seconds to add. May be negative.</param>
        /// <param name="_Result">Receives the advanced instant.</param>
        /// <returns><c>false</c> for a non-finite delta or a result outside <see cref="DateTime"/> range.</returns>
        internal static bool TryAdvanceUtc(DateTime _Utc, double _Seconds, out DateTime _Result)
        {
            _Result = default;

            if (Double.IsNaN(_Seconds) || Double.IsInfinity(_Seconds))
            {
                return false;
            }

            try
            {
                _Result = _Utc.AddSeconds(_Seconds);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        /// <summary>
        /// Classifies the device clock against an expected UTC instant.
        /// </summary>
        /// <param name="_DeviceUtc">The device wall clock now.</param>
        /// <param name="_ExpectedUtc">The expected UTC instant.</param>
        /// <param name="_ToleranceSeconds">Allowed absolute difference in seconds.</param>
        /// <param name="_SameBootSession">Whether both samples belong to the same boot.</param>
        /// <returns>The detected <see cref="EDeviceTimeDeviation"/>.</returns>
        internal static EDeviceTimeDeviation ClassifyAgainstExpected(DateTime _DeviceUtc, DateTime _ExpectedUtc, double _ToleranceSeconds, bool _SameBootSession)
        {
            double var_Offset = (_DeviceUtc - _ExpectedUtc).TotalSeconds;

            if (_SameBootSession)
            {
                if (Math.Abs(var_Offset) < _ToleranceSeconds)
                {
                    return EDeviceTimeDeviation.None;
                }

                return DeviceTimeContinuousMonitor.Classify(var_Offset, 0d);
            }

            if (var_Offset <= -_ToleranceSeconds)
            {
                return EDeviceTimeDeviation.Backward;
            }

            return EDeviceTimeDeviation.None;
        }

        /// <summary>
        /// Sends the internet classification to observers when it differs from the one last sent.
        /// </summary>
        private void PublishInternet()
        {
            if (this.internetDeviation == this.publishedInternet)
            {
                return;
            }

            this.publishedInternet = this.internetDeviation;

            this.Notify(new DeviceTimeStatus(EDeviceTimeCheck.Internet, this.internetDeviation));
        }

        /// <summary>
        /// Sends the local classification to observers when it differs from the one last sent.
        /// </summary>
        private void PublishLocal()
        {
            if (this.localDeviation == this.publishedLocal)
            {
                return;
            }

            this.publishedLocal = this.localDeviation;

            this.Notify(new DeviceTimeStatus(EDeviceTimeCheck.Local, this.localDeviation));
        }

        #endregion

        // Force Read
        #region Force Read

        /// <summary>
        /// Compares the device clock with the saved local base and returns that finding. Does not notify observers.
        /// </summary>
        /// <returns>The local <see cref="DeviceTimeStatus"/>.</returns>
        public override IWatchedSubject ForceRead()
        {
            return new DeviceTimeStatus(EDeviceTimeCheck.Local, this.ReadLocal(out _, out _, out _, out _));
        }

        /// <summary>
        /// Returns the same local finding as <see cref="ForceRead"/>. The request is already done. Does not notify observers.
        /// </summary>
        /// <returns>The read request. <see cref="SubjectRequest.subject"/> is the local <see cref="DeviceTimeStatus"/>.</returns>
        public override SubjectRequest ForceReadAsync()
        {
            return CompletedRead(this.ForceRead());
        }

        #endregion

        // Internet Time
        #region Internet Time

        /// <summary>
        /// How long a server read may take before it is abandoned, in seconds.
        /// </summary>
        private const int InternetTimeoutSeconds = 5;

        /// <summary>
        /// Minimum seconds after a successful read before focus, pause, or enable events start another one.
        /// </summary>
        private const double MinInternetIntervalSeconds = 30d;

        /// <summary>
        /// Seconds before the first retry after a read that failed or was discarded while no server time is resolved.
        /// </summary>
        private const double InitialRetryDelaySeconds = 30d;

        /// <summary>
        /// Longest wait between retries. The delay doubles after each failed attempt up to this value.
        /// </summary>
        private const double MaxRetryDelaySeconds = 300d;

        /// <summary>
        /// Allowance, in seconds, for a server that reports whole seconds.
        /// </summary>
        private const double ServerTimeResolutionSeconds = 1d;

        /// <summary>
        /// Largest response body, in bytes, that is searched for a Unix timestamp.
        /// </summary>
        private const ulong MaxTimestampBodyBytes = 4096;

        /// <summary>
        /// Earliest accepted server time as Unix seconds (2000-01-01).
        /// </summary>
        private const double MinUnixSeconds = 946684800d;

        /// <summary>
        /// Latest accepted server time as Unix seconds (2100-01-01).
        /// </summary>
        private const double MaxUnixSeconds = 4102444800d;

        /// <summary>
        /// Timestamps above this value are Unix milliseconds rather than Unix seconds.
        /// </summary>
        private const double UnixMillisecondsThreshold = 1e11d;

        /// <summary>
        /// Start of Unix time.
        /// </summary>
        private static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Whether the trusted UTC is read from an internet endpoint.
        /// </summary>
        [SerializeField]
        [Header("Internet Time - Settings")]
        [Tooltip("Determines whether the monitor reads the trusted UTC time from an internet endpoint.")]
        private bool useInternetTime = true;

        /// <summary>
        /// Gets a value indicating whether the monitor reads the trusted UTC time from an internet endpoint.
        /// </summary>
        public bool UseInternetTime { get => this.useInternetTime; }

        /// <summary>
        /// Server address used to read the current UTC time.
        /// </summary>
        [SerializeField]
        [Tooltip("The address of the server used to fetch the current utc time. The response body may hold a Unix timestamp ('ts=' line or a bare number in seconds or milliseconds), otherwise the 'Date' header is used. Keep the response small.")]
        private string serverAddress = "https://cloudflare.com/cdn-cgi/trace";

        /// <summary>
        /// Optional SHA-1 thumbprint of the server certificate, as hex. Colons and spaces are ignored.
        /// </summary>
        [SerializeField]
        [Tooltip("SHA-1 thumbprint of the server certificate, as hex (Optional). Colons and spaces are ignored. Update it when the server renews its certificate. WebGL ignores this field.")]
        private string serverCertificateHash = null;

        /// <summary>
        /// The internet read that is currently in flight, if any.
        /// </summary>
        private Coroutine internetFetch;

        /// <summary>
        /// The request of the internet read that is currently in flight, if any.
        /// </summary>
        private UnityWebRequest internetRequest;

        /// <summary>
        /// Unity real time of the last successful internet read, or a negative value before the first one.
        /// </summary>
        private double lastInternetReadAt = -1d;

        /// <summary>
        /// Seconds the next retry waits after a failed read. Doubles per failure up to <see cref="MaxRetryDelaySeconds"/>.
        /// </summary>
        private double retryDelaySeconds = InitialRetryDelaySeconds;

        /// <summary>
        /// Unity real time at which a retry is due, or a negative value when no retry is scheduled.
        /// </summary>
        private double nextRetryAt = -1d;

        /// <summary>
        /// Whether a server read has succeeded in this session.
        /// </summary>
        private bool hasServerTime;

        /// <summary>
        /// Hex digits in a SHA-1 certificate thumbprint.
        /// </summary>
        private const int Sha1ThumbprintHexLength = 40;

        /// <summary>
        /// Increments when an in-flight read is cancelled, so that read is discarded.
        /// </summary>
        private int suspendGeneration;

        /// <summary>
        /// Set when a read is cancelled on pause, so the next resume ignores the interval.
        /// </summary>
        private bool replaceSuspendedRead;

#if !UNITY_WEBGL || UNITY_EDITOR
        /// <summary>
        /// Whether a certificate hash of the wrong length has already been reported.
        /// </summary>
        private bool warnedThumbprint;
#endif

        /// <summary>
        /// Returns the delay for the retry after one that waited <paramref name="_CurrentDelaySeconds"/>.
        /// </summary>
        /// <param name="_CurrentDelaySeconds">The delay of the retry that just failed.</param>
        /// <returns>Twice the delay, capped at <see cref="MaxRetryDelaySeconds"/>.</returns>
        internal static double NextRetryDelay(double _CurrentDelaySeconds)
        {
            if (Double.IsNaN(_CurrentDelaySeconds) || _CurrentDelaySeconds < InitialRetryDelaySeconds)
            {
                return InitialRetryDelaySeconds;
            }

            return Math.Min(MaxRetryDelaySeconds, _CurrentDelaySeconds * 2d);
        }

        /// <summary>
        /// Round-trip seconds. Boot time when that clock was used, otherwise Unity real time.
        /// </summary>
        /// <param name="_SentOnBoot">Whether the read captured a boot-time sample when it was sent.</param>
        /// <param name="_BootStillAvailable">Whether that boot-time clock can still be read.</param>
        /// <param name="_BootDelta">Boot-time seconds since the read was sent.</param>
        /// <param name="_RealtimeDelta">Unity real-time seconds since the read was sent.</param>
        /// <returns>The boot-time delta when both boot samples exist; otherwise the real-time delta.</returns>
        internal static double ElapsedRoundTrip(bool _SentOnBoot, bool _BootStillAvailable, double _BootDelta, double _RealtimeDelta)
        {
            if (_SentOnBoot && _BootStillAvailable)
            {
                return _BootDelta;
            }

            return _RealtimeDelta;
        }

        /// <summary>
        /// Reports whether <paramref name="_Hash"/> is a SHA-1 thumbprint: 40 hex digits after separators are removed.
        /// </summary>
        /// <param name="_Hash">The thumbprint as typed into the Inspector. Colons and spaces are ignored.</param>
        /// <returns><c>true</c> when the hash has exactly 40 hex digits.</returns>
        internal static bool IsSha1Thumbprint(String _Hash)
        {
            if (String.IsNullOrEmpty(_Hash))
            {
                return false;
            }

            int var_Digits = 0;

            foreach (char var_Char in _Hash)
            {
                if (!Uri.IsHexDigit(var_Char))
                {
                    continue;
                }

                var_Digits++;

                if (var_Digits > Sha1ThumbprintHexLength)
                {
                    return false;
                }
            }

            return var_Digits == Sha1ThumbprintHexLength;
        }

        /// <summary>
        /// Starts one internet read when internet time is enabled, the monitor is running, and no read is in flight.
        /// </summary>
        /// <param name="_Force"><c>true</c> to ignore <see cref="MinInternetIntervalSeconds"/>.</param>
        internal void RequestRead(bool _Force)
        {
            this.BeginInternetFetch(_Force);
        }

        /// <summary>
        /// Clears the in-session server-time flag so failed reads are retried again.
        /// </summary>
        internal void MarkServerTimeUnresolved()
        {
            this.hasServerTime = false;
        }

        /// <summary>
        /// Schedules a retry when no server time is resolved yet.
        /// </summary>
        private void ScheduleRetry()
        {
            if (this.hasServerTime || !this.useInternetTime)
            {
                this.nextRetryAt = -1d;
                return;
            }

            this.nextRetryAt = UnityEngine.Time.realtimeSinceStartupAsDouble + this.retryDelaySeconds;
            this.retryDelaySeconds = NextRetryDelay(this.retryDelaySeconds);
        }

        /// <summary>
        /// Clears a scheduled retry and resets the delay after a successful read.
        /// </summary>
        private void ResetRetry()
        {
            this.nextRetryAt = -1d;
            this.retryDelaySeconds = InitialRetryDelaySeconds;
        }

        /// <summary>
        /// Starts the scheduled retry once it is due.
        /// </summary>
        private void RunDueRetry()
        {
            if (this.nextRetryAt < 0d || UnityEngine.Time.realtimeSinceStartupAsDouble < this.nextRetryAt)
            {
                return;
            }

            this.nextRetryAt = -1d;
            this.BeginInternetFetch(true);
        }

        /// <summary>
        /// Starts one internet read when internet time is enabled, the monitor is running, and no read is in flight.
        /// </summary>
        /// <param name="_Force"><c>true</c> to ignore <see cref="MinInternetIntervalSeconds"/>.</param>
        private void BeginInternetFetch(bool _Force)
        {
            if (!this.IsStarted || !this.IsActive || this.IsPaused || !this.useInternetTime)
            {
                return;
            }

            if (this.internetRequest != null || !this.isActiveAndEnabled || String.IsNullOrEmpty(this.serverAddress))
            {
                return;
            }

            if (!_Force
                && this.lastInternetReadAt >= 0d
                && UnityEngine.Time.realtimeSinceStartupAsDouble - this.lastInternetReadAt < MinInternetIntervalSeconds)
            {
                return;
            }

            this.WarnThumbprintOnce();

            UnityWebRequest var_Request;

            try
            {
                var_Request = UnityWebRequest.Get(this.serverAddress);
            }
            catch (Exception var_Exception)
            {
                UnityEngine.Debug.LogWarning("Device Time Event Monitor could not create a request for the server address: " + var_Exception.Message);
                return;
            }

            this.internetRequest = var_Request;
            this.replaceSuspendedRead = false;

            Coroutine var_Fetch = this.StartCoroutine(this.FetchInternetTime(var_Request));

            this.internetFetch = this.internetRequest == var_Request ? var_Fetch : null;
        }

        /// <summary>
        /// Stops the internet read that is still in flight and releases its request.
        /// </summary>
        private void CancelInternetFetch()
        {
            this.suspendGeneration++;

            if (this.internetFetch != null)
            {
                this.StopCoroutine(this.internetFetch);
                this.internetFetch = null;
            }

            if (this.internetRequest != null)
            {
                this.internetRequest.Abort();
                this.internetRequest.Dispose();
                this.internetRequest = null;
            }
        }

        /// <summary>
        /// Seconds since a read was sent, on the boot-time clock when that read captured one.
        /// </summary>
        /// <param name="_SentOnBoot">Whether <paramref name="_SentBoot"/> is a boot-time sample.</param>
        /// <param name="_SentBoot">Boot-time seconds captured when the read was sent.</param>
        /// <param name="_SentRealtime">Unity real time captured when the read was sent.</param>
        /// <returns>The elapsed seconds <see cref="ElapsedRoundTrip"/> selects.</returns>
        private static double MeasureRoundTrip(bool _SentOnBoot, double _SentBoot, double _SentRealtime)
        {
            double var_RealtimeDelta = UnityEngine.Time.realtimeSinceStartupAsDouble - _SentRealtime;
            bool var_BootStill = false;
            double var_BootDelta = 0d;

            if (_SentOnBoot && MonotonicClock.TryReadSame(true, out double var_Boot))
            {
                var_BootStill = true;
                var_BootDelta = var_Boot - _SentBoot;
            }

            return ElapsedRoundTrip(_SentOnBoot, var_BootStill, var_BootDelta, var_RealtimeDelta);
        }

        /// <summary>
        /// Logs once when the configured certificate hash is not a SHA-1 thumbprint.
        /// </summary>
        private void WarnThumbprintOnce()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (this.warnedThumbprint || String.IsNullOrEmpty(this.serverCertificateHash))
            {
                return;
            }

            if (IsSha1Thumbprint(this.serverCertificateHash))
            {
                return;
            }

            this.warnedThumbprint = true;
            UnityEngine.Debug.LogWarning("Device Time Event Monitor expected a SHA-1 certificate thumbprint of 40 hex digits. The configured hash will not match, so the server certificate will be rejected.");
#endif
        }

        /// <summary>
        /// Reads the server time and publishes the result. A cancelled read is discarded.
        /// </summary>
        /// <param name="_Request">The request created by <see cref="BeginInternetFetch"/>.</param>
        /// <returns>The coroutine enumerator.</returns>
        private IEnumerator FetchInternetTime(UnityWebRequest _Request)
        {
            try
            {
                MonotonicClock.TryRead(out double var_SentBoot, out bool var_SentOnBoot);
                double var_SentRealtime = UnityEngine.Time.realtimeSinceStartupAsDouble;
                int var_Generation = this.suspendGeneration;

                _Request.timeout = InternetTimeoutSeconds;

#if UNITY_WEBGL && !UNITY_EDITOR
                _ = this.serverCertificateHash;
#else
                CertificateHashHandler var_Certificate = null;

                if (!String.IsNullOrEmpty(this.serverCertificateHash))
                {
                    var_Certificate = new CertificateHashHandler(this.serverCertificateHash);
                    _Request.certificateHandler = var_Certificate;
                }
#endif

                UnityWebRequestAsyncOperation var_Operation = _Request.SendWebRequest();
                bool var_TimedOut = false;

                while (this.suspendGeneration == var_Generation && !var_Operation.isDone)
                {
                    if (MeasureRoundTrip(var_SentOnBoot, var_SentBoot, var_SentRealtime) >= InternetTimeoutSeconds)
                    {
                        _Request.Abort();
                        var_TimedOut = true;
                        break;
                    }

                    yield return null;
                }

                if (this.suspendGeneration != var_Generation)
                {
                    yield break;
                }

                double var_RoundTrip = MeasureRoundTrip(var_SentOnBoot, var_SentBoot, var_SentRealtime);
                bool var_Usable = !var_TimedOut && IsUsableRoundTrip(var_RoundTrip, InternetTimeoutSeconds);

                bool var_Rejected = false;
#if !UNITY_WEBGL || UNITY_EDITOR
                var_Rejected = var_Certificate != null && var_Certificate.Rejected;
#endif

                DateTime var_ServerUtc = default;
                bool var_Read = var_Usable && !var_Rejected && TryReadServerUtc(_Request, var_RoundTrip, out var_ServerUtc);

                if (!var_Usable)
                {
                    this.ScheduleRetry();
                    yield break;
                }

                if (var_Rejected)
                {
                    UnityEngine.Debug.LogWarning("Device Time Event Monitor rejected the server certificate. Possible tampering.");

                    this.ScheduleRetry();
                    this.ApplyInternetDeviation(EDeviceTimeDeviation.Untrusted);
                    yield break;
                }

                if (!var_Read)
                {
                    this.ScheduleRetry();
                    yield break;
                }

                this.lastInternetReadAt = UnityEngine.Time.realtimeSinceStartupAsDouble;
                this.hasServerTime = true;
                this.ResetRetry();

                double var_Offset = (DateTime.UtcNow - var_ServerUtc).TotalSeconds;
                bool var_Agrees = IsInternetOffsetWithinTolerance(var_Offset, this.Tolerance, var_RoundTrip);

                MonotonicClock.TryRead(out double var_Monotonic, out bool var_UsesBoot);

                this.Notify(new DeviceTimeReading(EDeviceTimeCheck.Internet, var_ServerUtc, var_Monotonic, var_UsesBoot, var_RoundTrip, var_Agrees));

                this.ApplyInternetDeviation(var_Agrees ? EDeviceTimeDeviation.None : DeviceTimeContinuousMonitor.Classify(var_Offset, 0d));
            }
            finally
            {
                if (this.internetRequest == _Request)
                {
                    this.internetFetch = null;
                    this.internetRequest = null;
                    _Request.Dispose();
                }
            }
        }

        /// <summary>
        /// Stores the internet classification and sends it while the monitor is running.
        /// </summary>
        /// <param name="_Deviation">The classification of the read.</param>
        private void ApplyInternetDeviation(EDeviceTimeDeviation _Deviation)
        {
            this.internetDeviation = _Deviation;

            if (!this.IsActive || this.IsPaused)
            {
                return;
            }

            this.PublishInternet();
        }

        /// <summary>
        /// Stores the local classification and sends it while the monitor is running.
        /// </summary>
        /// <param name="_Deviation">The classification of the local comparison.</param>
        private void ApplyLocalDeviation(EDeviceTimeDeviation _Deviation)
        {
            this.localDeviation = _Deviation;

            if (!this.IsActive || this.IsPaused)
            {
                return;
            }

            this.PublishLocal();
        }

        /// <summary>
        /// Reads the server time from the response and adds half the round trip.
        /// </summary>
        /// <param name="_Request">The completed request.</param>
        /// <param name="_RoundTripSeconds">Seconds from send to response, measured on the monotonic clock.</param>
        /// <param name="_Utc">Receives the corrected server time.</param>
        /// <returns><c>true</c> when the response held a server time.</returns>
        private static bool TryReadServerUtc(UnityWebRequest _Request, double _RoundTripSeconds, out DateTime _Utc)
        {
            _Utc = default;

            bool var_Found = false;

            if (_Request.result == UnityWebRequest.Result.Success
                && _Request.downloadHandler != null
                && _Request.downloadedBytes <= MaxTimestampBodyBytes)
            {
                var_Found = TryParseUnixTimestamp(_Request.downloadHandler.text, out _Utc);
            }

            // A failed response can still carry a Date header.
            if (!var_Found
                && (_Request.result == UnityWebRequest.Result.Success || _Request.result == UnityWebRequest.Result.ProtocolError))
            {
                var_Found = TryParseHttpDate(_Request.GetResponseHeader("Date"), out _Utc);
            }

            if (!var_Found)
            {
                return false;
            }

            _Utc = _Utc.AddSeconds(_RoundTripSeconds / 2d);
            return true;
        }

        /// <summary>
        /// Reads a Unix timestamp from a response body.
        /// </summary>
        /// <param name="_Body">The response body.</param>
        /// <param name="_Utc">Receives the UTC time.</param>
        /// <returns><c>true</c> when a timestamp between 2000 and 2100 was found.</returns>
        internal static bool TryParseUnixTimestamp(String _Body, out DateTime _Utc)
        {
            _Utc = default;

            if (String.IsNullOrEmpty(_Body))
            {
                return false;
            }

            String var_Value = null;

            foreach (String var_Line in _Body.Split('\n'))
            {
                String var_Trimmed = var_Line.Trim();

                if (var_Trimmed.StartsWith("ts=", StringComparison.Ordinal))
                {
                    var_Value = var_Trimmed.Substring(3);
                    break;
                }
            }

            if (var_Value == null)
            {
                var_Value = _Body.Trim();
            }

            if (!Double.TryParse(var_Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double var_Number))
            {
                return false;
            }

            double var_Seconds = var_Number > UnixMillisecondsThreshold ? var_Number / 1000d : var_Number;

            // NaN fails this check.
            if (!(var_Seconds >= MinUnixSeconds && var_Seconds <= MaxUnixSeconds))
            {
                return false;
            }

            _Utc = UnixEpoch.AddSeconds(var_Seconds);
            return true;
        }

        /// <summary>
        /// Reads an HTTP <c>Date</c> header in RFC 1123 format.
        /// </summary>
        /// <param name="_Header">The header value.</param>
        /// <param name="_Utc">Receives the UTC time.</param>
        /// <returns><c>true</c> when the header could be parsed.</returns>
        internal static bool TryParseHttpDate(String _Header, out DateTime _Utc)
        {
            _Utc = default;

            if (String.IsNullOrEmpty(_Header))
            {
                return false;
            }

            return DateTime.TryParseExact(_Header.Trim(), "r", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out _Utc);
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        /// <summary>
        /// Rejects a server certificate whose SHA-1 thumbprint does not match.
        /// </summary>
        private sealed class CertificateHashHandler : CertificateHandler
        {
            /// <summary>
            /// The expected thumbprint as upper-case hex with separators and whitespace removed.
            /// </summary>
            private readonly String expectedHash;

            /// <summary>
            /// Whether validation refused the certificate.
            /// </summary>
            public bool Rejected { get; private set; }

            /// <summary>
            /// Initializes a new instance of the <see cref="CertificateHashHandler"/> class.
            /// </summary>
            /// <param name="_ExpectedHash">The expected thumbprint. Colons, spaces, and line breaks are ignored.</param>
            public CertificateHashHandler(String _ExpectedHash)
            {
                this.expectedHash = NormalizeHash(_ExpectedHash);
            }

            /// <inheritdoc/>
            protected override bool ValidateCertificate(byte[] _CertificateData)
            {
                try
                {
                    if (_CertificateData != null && this.expectedHash.Length > 0)
                    {
                        using (SHA1 var_Sha1 = SHA1.Create())
                        {
                            String var_Actual = ToHex(var_Sha1.ComputeHash(_CertificateData));

                            if (String.Equals(this.expectedHash, var_Actual, StringComparison.Ordinal))
                            {
                                return true;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // An unreadable certificate is rejected.
                }

                this.Rejected = true;
                return false;
            }

            /// <summary>
            /// Removes separators and whitespace from a thumbprint and upper-cases it.
            /// </summary>
            /// <param name="_Hash">The thumbprint as typed into the Inspector.</param>
            /// <returns>The hex digits only.</returns>
            private static String NormalizeHash(String _Hash)
            {
                if (String.IsNullOrEmpty(_Hash))
                {
                    return String.Empty;
                }

                StringBuilder var_Builder = new StringBuilder(_Hash.Length);

                foreach (char var_Char in _Hash)
                {
                    if (Uri.IsHexDigit(var_Char))
                    {
                        var_Builder.Append(Char.ToUpperInvariant(var_Char));
                    }
                }

                return var_Builder.ToString();
            }

            /// <summary>
            /// Formats bytes as upper-case hex with no separators.
            /// </summary>
            /// <param name="_Bytes">The bytes.</param>
            /// <returns>The hex string.</returns>
            private static String ToHex(byte[] _Bytes)
            {
                StringBuilder var_Builder = new StringBuilder(_Bytes.Length * 2);

                foreach (byte var_Byte in _Bytes)
                {
                    var_Builder.Append(var_Byte.ToString("X2", CultureInfo.InvariantCulture));
                }

                return var_Builder.ToString();
            }
        }
#endif

        #endregion

        // Local Base
        #region Local Base

        /// <summary>
        /// Compares the device clock with the saved trusted UTC.
        /// </summary>
        private void CompareLocalBase()
        {
            EDeviceTimeDeviation var_Deviation = this.ReadLocal(out DateTime var_Anchor, out double var_Monotonic, out bool var_UsesBoot, out bool var_Agrees);

            this.Notify(new DeviceTimeReading(EDeviceTimeCheck.Local, var_Anchor, var_Monotonic, var_UsesBoot, 0d, var_Agrees));
            this.ApplyLocalDeviation(var_Deviation);
        }

        /// <summary>
        /// Classifies the device clock against the saved local base. Does not notify observers.
        /// </summary>
        /// <param name="_Anchor">Receives the time carried on a local reading.</param>
        /// <param name="_Monotonic">Receives the monotonic sample.</param>
        /// <param name="_UsesBoot">Receives whether <paramref name="_Monotonic"/> came from the boot-time clock.</param>
        /// <param name="_Agrees">Receives whether the device clock matches the saved base.</param>
        /// <returns>The local classification. <see cref="EDeviceTimeDeviation.None"/> when no base is saved.</returns>
        private EDeviceTimeDeviation ReadLocal(out DateTime _Anchor, out double _Monotonic, out bool _UsesBoot, out bool _Agrees)
        {
            DateTime var_DeviceUtc = DateTime.UtcNow;
            MonotonicClock.TryRead(out _Monotonic, out _UsesBoot);

            if (!DeviceTimeStore.TryLoad(out DeviceTimeStore.Record var_Record))
            {
                _Anchor = var_DeviceUtc;
                _Agrees = true;
                return EDeviceTimeDeviation.None;
            }

            bool var_SameBoot = IsSameBootSession(var_Record.HasBoot, _UsesBoot, _Monotonic, var_Record.BootSeconds);
            DateTime var_Advanced = default;
            bool var_CanAdvance = var_SameBoot && TryAdvanceUtc(var_Record.Utc, _Monotonic - var_Record.BootSeconds, out var_Advanced);

            if (!var_CanAdvance)
            {
                var_SameBoot = false;
            }

            DateTime var_Expected = var_SameBoot ? var_Advanced : var_Record.Utc;
            _Anchor = ChooseLocalAnchor(var_DeviceUtc, var_Record.Utc, _Monotonic, var_Record.BootSeconds, var_SameBoot);
            EDeviceTimeDeviation var_Deviation = ClassifyAgainstExpected(var_DeviceUtc, var_Expected, this.Tolerance, var_SameBoot);
            _Agrees = var_Deviation == EDeviceTimeDeviation.None;

            return var_Deviation;
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Compares the saved local base, then starts the internet read when it is enabled.
        /// </summary>
        protected override void OnStart()
        {
            this.hasServerTime = false;
            this.ResetRetry();

            this.internetDeviation = EDeviceTimeDeviation.None;
            this.localDeviation = EDeviceTimeDeviation.None;
            this.PublishInternet();
            this.PublishLocal();

            this.CompareLocalBase();
            this.BeginInternetFetch(true);
        }

        /// <summary>
        /// Starts a scheduled retry of the internet read when it is due.
        /// </summary>
        protected override void OnUpdate()
        {
            this.RunDueRetry();
        }

        /// <summary>
        /// Publishes a server result that arrived while paused, then reads the server time again.
        /// </summary>
        protected override void OnResume()
        {
            this.PublishInternet();
            this.PublishLocal();
            this.BeginInternetFetch(this.replaceSuspendedRead);
        }

        /// <summary>
        /// Stops an internet read that is still in flight.
        /// </summary>
        protected override void OnStop()
        {
            this.CancelInternetFetch();
        }

        /// <summary>
        /// Drops a server read that is still open when the app pauses.
        /// </summary>
        /// <param name="_Pause"><c>true</c> when the application is paused; <c>false</c> when it resumes.</param>
        private void OnApplicationPause(bool _Pause)
        {
            if (_Pause)
            {
                if (this.internetRequest != null)
                {
                    this.CancelInternetFetch();
                    this.replaceSuspendedRead = true;
                }

                return;
            }

            this.BeginInternetFetch(this.replaceSuspendedRead);
        }

        /// <summary>
        /// Reads the server time again when the app gains focus.
        /// </summary>
        /// <param name="_Focus"><c>true</c> when the application gains focus.</param>
        private void OnApplicationFocus(bool _Focus)
        {
            if (!_Focus)
            {
                return;
            }

            this.BeginInternetFetch(this.replaceSuspendedRead);
        }

        /// <summary>
        /// Reads the server time again when the component is enabled after the monitor started.
        /// </summary>
        private void OnEnable()
        {
            this.BeginInternetFetch(false);
        }

        /// <summary>
        /// Releases an internet read that is still in flight.
        /// </summary>
        private void OnDisable()
        {
            this.CancelInternetFetch();
        }

        #endregion
    }
}
