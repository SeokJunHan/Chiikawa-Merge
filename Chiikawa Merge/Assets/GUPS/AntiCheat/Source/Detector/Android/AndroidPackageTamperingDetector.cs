// System
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

// Unity
using UnityEngine;
using UnityEngine.Networking;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Android;
using GUPS.AntiCheat.Settings;

namespace GUPS.AntiCheat.Detector.Android
{
    /// <summary>
    /// Detects tampering of the Android app package.
    /// </summary>
    /// <seealso cref="GUPS.AntiCheat.AntiCheatMonitor"/>
    public class AndroidPackageTamperingDetector : ADetector<IAndroidCheatingDetectionStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Android Package Tampering Detector";

        #endregion

        // Platform
        #region Platform

        /// <inheritdoc/>
#if UNITY_ANDROID
        public override bool IsSupported => true;
#else
        public override bool IsSupported => false;
#endif

        #endregion

        // Threat Rating
        #region Threat Rating

        /// <summary>
        /// Gets the false-positive likelihood reported with each detection.
        /// </summary>
        public float PossibilityOfFalsePositive => 0.01f;

        /// <summary>
        /// The threat rating reported on every detection (Recommended: 500).
        /// </summary>
        [SerializeField]
        [Header("Threat Rating - Settings")]
        [Tooltip("The threat rating of this detector. It is set to a very high value, because false positives are very unlikely and the impact of cheating is very high (Recommended: 500).")]
        private uint threatRating = 500;

        /// <inheritdoc/>
        public override uint ThreatRating { get => this.threatRating; protected set => this.threatRating = value; }

        /// <inheritdoc/>
        public override bool PossibleCheatingDetected { get; protected set; } = false;

        #endregion

        // Observable
        #region Observable

        /// <summary>
        /// Unity event raised on every detection. Useful to wire up reactions through the inspector without writing an
        /// <see cref="IObserver{T}"/>.
        /// </summary>
        [Header("Observable - Settings")]
        [Tooltip("A unity event that is used to subscribe to the cheating detection events. It is useful if you do not want to write custom observers to subscribe to the detectors and simply attach a callback to the detector event through the inspector.")]
        public CheatingDetectionEvent<AndroidCheatingDetectionStatus> OnCheatingDetectionEvent = new CheatingDetectionEvent<AndroidCheatingDetectionStatus>();

        #endregion

        // Observer
        #region Observer

        /// <summary>
        /// Applies a status from a package monitor.
        /// </summary>
        /// <param name="_Subject">The status published by the source monitor.</param>
        public override void OnNext(IWatchedSubject _Subject)
        {
            if (!this.IsActive)
            {
                return;
            }

            if (!(_Subject is IAndroidStatus var_AndroidStatus))
            {
                return;
            }

#if DEVELOPMENT_BUILD || UNITY_EDITOR

            GlobalSettings var_Settings = GlobalSettings.Instance;

            if (var_Settings == null || !var_Settings.Android_Enable_Development)
            {
                return;
            }

#endif

            if(_Subject is AndroidHashStatus var_HashStatus)
            {
                this.StartCoroutine(this.ValidatePackageHash(var_HashStatus));
            }
            else if(_Subject is AndroidFingerprintStatus var_FingerprintStatus)
            {
                this.StartCoroutine(this.ValidatePackageFingerprint(var_FingerprintStatus));
            }
            else if(_Subject is AndroidLibraryStatus var_LibraryStatus)
            {
                this.StartCoroutine(this.ValidatePackageLibrary(var_LibraryStatus));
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

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Subscriptions to the package monitors. Disposed when this detector is destroyed.
        /// </summary>
        private readonly List<IDisposable> subscriptions = new List<IDisposable>();

        /// <summary>
        /// Subscribes to the Android package monitors on the same <see cref="GameObject"/>.
        /// </summary>
        protected override void Awake()
        {
            base.Awake();

            this.SubscribeMonitor(this.GetComponent<AndroidPackageHashMonitor>());
            this.SubscribeMonitor(this.GetComponent<AndroidPackageFingerprintMonitor>());
            this.SubscribeMonitor(this.GetComponent<AndroidPackageLibraryMonitor>());
        }

        /// <summary>
        /// Subscribes to <paramref name="_Monitor"/> when it is present. A missing monitor turns that check off.
        /// </summary>
        /// <param name="_Monitor">The monitor on this object, or null.</param>
        private void SubscribeMonitor(IObservable<IWatchedSubject> _Monitor)
        {
            if (_Monitor == null)
            {
                return;
            }

            this.subscriptions.Add(_Monitor.Subscribe(this));
        }

        /// <summary>
        /// Unsubscribes from the package monitors, so a destroyed detector receives no more notifications.
        /// </summary>
        protected virtual void OnDestroy()
        {
            foreach (IDisposable var_Subscription in this.subscriptions)
            {
                if (var_Subscription == null)
                {
                    continue;
                }

                var_Subscription.Dispose();
            }

            this.subscriptions.Clear();
        }

        #endregion

        // Package Tampering
        #region Package Tampering

        /// <summary>
        /// Placeholder in the configured hash endpoint URL that is replaced with <see cref="Application.version"/>.
        /// </summary>
        private const String CHashVersionParameter = "{version}";

        /// <summary>
        /// Replaces <c>{version}</c> in <paramref name="_Endpoint"/> without changing the rest of the URL.
        /// </summary>
        /// <param name="_Endpoint">The configured hash endpoint.</param>
        /// <param name="_Version">The application version inserted in place of the placeholder.</param>
        /// <returns>The endpoint with the placeholder replaced, or <c>null</c> when <paramref name="_Endpoint"/> is null or empty.</returns>
        internal static String BuildHashEndpoint(String _Endpoint, String _Version)
        {
            if (String.IsNullOrEmpty(_Endpoint))
            {
                return null;
            }

            String var_Version = _Version ?? "";
            int var_SearchFrom = 0;
            int var_Index = _Endpoint.IndexOf(CHashVersionParameter, var_SearchFrom, StringComparison.OrdinalIgnoreCase);

            if (var_Index < 0)
            {
                return _Endpoint;
            }

            StringBuilder var_Builder = new StringBuilder(_Endpoint.Length + var_Version.Length);

            while (var_Index >= 0)
            {
                var_Builder.Append(_Endpoint, var_SearchFrom, var_Index - var_SearchFrom);
                var_Builder.Append(var_Version);
                var_SearchFrom = var_Index + CHashVersionParameter.Length;
                var_Index = _Endpoint.IndexOf(CHashVersionParameter, var_SearchFrom, StringComparison.OrdinalIgnoreCase);
            }

            var_Builder.Append(_Endpoint, var_SearchFrom, _Endpoint.Length - var_SearchFrom);

            return var_Builder.ToString();
        }

        /// <summary>
        /// Builds a detection status and notifies observers and event listeners.
        /// </summary>
        /// <param name="_AndroidCheatingType">The detected type of cheating.</param>
        /// <param name="_FailedToRetrieveData">Whether the source monitor failed to retrieve its data.</param>
        private void OnDetectCheating(EAndroidCheatingType _AndroidCheatingType, bool _FailedToRetrieveData)
        {
            this.PossibleCheatingDetected = true;

            AndroidCheatingDetectionStatus var_DetectionStatus = new AndroidCheatingDetectionStatus(_FailedToRetrieveData ? 0.75f : this.PossibilityOfFalsePositive, this.ThreatRating, _AndroidCheatingType, _FailedToRetrieveData);

            this.Notify(var_DetectionStatus);

            this.OnCheatingDetectionEvent?.Invoke(var_DetectionStatus);
        }

        /// <summary>
        /// Checks the package hash against the remote endpoint.
        /// </summary>
        /// <param name="_HashStatus">The hash status to validate.</param>
        /// <returns>A coroutine enumerator.</returns>
        private IEnumerator ValidatePackageHash(AndroidHashStatus _HashStatus)
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;

            if (var_Settings == null || !var_Settings.Android_VerifyAppHash)
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] The app hash verification is disabled. The hash '{0}' is not validated!", _HashStatus.Hash));

                yield break;
            }

            if (_HashStatus.FailedToRetrieveData)
            {
                Debug.LogWarning("[GUPS][AntiCheat] The app hash could not be retrieved!");

                this.OnDetectCheating(EAndroidCheatingType.PACKAGE_HASH, true);

                yield break;
            }

            String var_HashEndpoint = BuildHashEndpoint(var_Settings.Android_AppHashEndpoint, Application.version);

            if (String.IsNullOrEmpty(var_HashEndpoint))
            {
                Debug.LogWarning("[GUPS][AntiCheat] The app hash endpoint is missing. The hash is not validated!");

                yield break;
            }

            using (UnityWebRequest var_Request = UnityWebRequest.Get(var_HashEndpoint))
            {
                var var_RequestWaiter = var_Request.SendWebRequest();

                yield return var_RequestWaiter;

                if (var_Request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError(String.Format("[GUPS][AntiCheat] Failed to request hash from server '{0}' with error: {1}", var_HashEndpoint, var_Request.error));

                    this.OnDetectCheating(EAndroidCheatingType.PACKAGE_HASH, true);

                    yield break;
                }

                String var_DownloadedHash = var_Request.downloadHandler.text;

                var_DownloadedHash = var_DownloadedHash?.Trim() ?? "";

                var_DownloadedHash = var_DownloadedHash.Replace("-", "").Replace(" ", "").Replace(":", "");

                String var_CompareHash = _HashStatus.Hash?.Trim() ?? "";

                var_CompareHash = var_CompareHash.Replace("-", "").Replace(" ", "").Replace(":", "");

                if (!String.IsNullOrEmpty(var_DownloadedHash) && var_DownloadedHash.Equals(var_CompareHash, StringComparison.OrdinalIgnoreCase))
                {
                    Debug.Log(String.Format("[GUPS][AntiCheat] The app hash '{0}' is equals to the remote hash read from endpoint '{1}'!", var_CompareHash, var_HashEndpoint));

                    yield break;
                }

                Debug.LogWarning(String.Format("[GUPS][AntiCheat] The app hash '{0}' is not equals to the remote hash '{1}' read from endpoint '{2}'!", var_CompareHash, var_DownloadedHash, var_HashEndpoint));
            }

            this.OnDetectCheating(EAndroidCheatingType.PACKAGE_HASH, false);
        }

        /// <summary>
        /// Checks the signing fingerprint against the expected value.
        /// </summary>
        /// <param name="_FingerprintStatus">The fingerprint status to validate.</param>
        /// <returns>A coroutine enumerator.</returns>
        private IEnumerator ValidatePackageFingerprint(AndroidFingerprintStatus _FingerprintStatus)
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;

            if (var_Settings == null || !var_Settings.Android_VerifyAppFingerprint)
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] The app fingerprint verification is disabled. The fingerprint '{0}' is not validated!", _FingerprintStatus.Fingerprint));

                yield break;
            }

            if (_FingerprintStatus.FailedToRetrieveData)
            {
                Debug.LogWarning("[GUPS][AntiCheat] The app fingerprint could not be retrieved!");

                this.OnDetectCheating(EAndroidCheatingType.PACKAGE_FINGERPRINT, true);

                yield break;
            }

            String var_SettingsFingerprint = var_Settings.Android_AppFingerprint?.Trim() ?? "";

            var_SettingsFingerprint = var_SettingsFingerprint.Replace("-", "").Replace(" ", "").Replace(":", "");

            String var_CompareHash = _FingerprintStatus.Fingerprint?.Trim() ?? "";

            var_CompareHash = var_CompareHash.Replace("-", "").Replace(" ", "").Replace(":", "");

            if (var_SettingsFingerprint.Equals(var_CompareHash, StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] The app fingerprint '{0}' is equals to the expected fingerprint!", var_CompareHash));

                yield break;
            }

            Debug.LogWarning(String.Format("[GUPS][AntiCheat] The app fingerprint '{0}' is not equals to the expected fingerprint '{1}'!", var_CompareHash, var_SettingsFingerprint));

            this.OnDetectCheating(EAndroidCheatingType.PACKAGE_FINGERPRINT, false);
        }

        /// <summary>
        /// Checks the native libraries against the allow and block lists.
        /// </summary>
        /// <param name="_LibraryStatus">The library status to validate.</param>
        /// <returns>A coroutine enumerator.</returns>
        private IEnumerator ValidatePackageLibrary(AndroidLibraryStatus _LibraryStatus)
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;

            if (var_Settings == null || !var_Settings.Android_UseWhitelistingForLibraries)
            {
                Debug.Log("[GUPS][AntiCheat] The library validation is disabled. The libraries are not validated!");

                yield break;
            }

            if (_LibraryStatus.FailedToRetrieveData)
            {
                Debug.LogWarning("[GUPS][AntiCheat] The libraries could not be retrieved!");

                this.OnDetectCheating(EAndroidCheatingType.PACKAGE_LIBRARY, true);

                yield break;
            }

            bool var_TamperedLibraries = false;

            if (var_Settings.Android_UseWhitelistingForLibraries)
            {
                List<String> var_PackageLibraries = new List<String>(_LibraryStatus.Libraries);

                List<String> var_WhitelistedLibraries = new List<String>(var_Settings.Android_WhitelistedLibraries);

                for(int w = 0; w < var_WhitelistedLibraries.Count; w++)
                {
                    for (int p = 0; p < var_PackageLibraries.Count; p++)
                    {
                        if (var_WhitelistedLibraries[w].Equals(var_PackageLibraries[p], StringComparison.OrdinalIgnoreCase))
                        {
                            var_PackageLibraries.RemoveAt(p);

                            p -= 1;
                        }
                    }
                }

                if (var_PackageLibraries.Count > 0)
                {
                    foreach(String var_Library in var_PackageLibraries)
                    {
                        Debug.LogWarning(String.Format("[GUPS][AntiCheat] The library '{0}' is not whitelisted!", var_Library));
                    }

                    var_TamperedLibraries = true;
                }
            }

            if (var_Settings.Android_UseWhitelistingForLibraries)
            {
                List<String> var_PackageLibraries = new List<String>(_LibraryStatus.Libraries);

                List<String> var_BlacklistedLibraries = new List<String>(var_Settings.Android_BlacklistedLibraries);

                List<string> var_FoundBlacklistedLibraries = new List<string>();

                for (int b = 0; b < var_BlacklistedLibraries.Count; b++)
                {
                    for (int p = 0; p < var_PackageLibraries.Count; p++)
                    {
                        if (var_BlacklistedLibraries[b].Equals(var_PackageLibraries[p], StringComparison.OrdinalIgnoreCase))
                        {
                            var_FoundBlacklistedLibraries.Add(var_PackageLibraries[p]);
                        }
                    }
                }

                if (var_FoundBlacklistedLibraries.Count > 0)
                {
                    foreach (String var_Library in var_FoundBlacklistedLibraries)
                    {
                        Debug.LogWarning(String.Format("[GUPS][AntiCheat] The library '{0}' is blacklisted!", var_Library));
                    }

                    var_TamperedLibraries = true;
                }
            }

            if(!var_TamperedLibraries)
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] Found the expected libraries. The libraries are not tampered with!"));

                yield break;
            }

            this.OnDetectCheating(EAndroidCheatingType.PACKAGE_LIBRARY, false);
        }

        #endregion
    }
}
