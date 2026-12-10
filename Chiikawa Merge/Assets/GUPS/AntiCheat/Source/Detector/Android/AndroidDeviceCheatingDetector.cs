// System
using System;
using System.Collections;
using System.Collections.Generic;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Android;
using GUPS.AntiCheat.Settings;

namespace GUPS.AntiCheat.Detector.Android
{
    /// <summary>
    /// Detects blacklisted apps installed on the Android device.
    /// </summary>
    /// <seealso cref="GUPS.AntiCheat.AntiCheatMonitor"/>
    public class AndroidDeviceCheatingDetector : ADetector<IAndroidCheatingDetectionStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Android Device Cheating Detector";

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
        /// The threat rating reported on every detection. High because an installed cheat app shows intent, but below
        /// the memory and package tampering detectors because the app has not necessarily been used against this game
        /// (Recommended: 400).
        /// </summary>
        [SerializeField]
        [Header("Threat Rating - Settings")]
        [Tooltip("The threat rating of this detector. High because an installed cheat app shows intent, but below memory and package tampering because the app has not necessarily been used against this game (Recommended: 400).")]
        private uint threatRating = 400;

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
        /// Applies a status from the installed-app monitor.
        /// </summary>
        /// <param name="_Subject">The status published by the source monitor.</param>
        public override void OnNext(IWatchedSubject _Subject)
        {
            if (!this.IsActive)
            {
                return;
            }

            if (!(_Subject is IAndroidStatus))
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

            if (_Subject is AndroidInstalledApplicationStatus applicationStatus)
            {
                this.StartCoroutine(this.ValidateDeviceApplications(applicationStatus));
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
        /// Subscribes to the Android device monitors on the same <see cref="GameObject"/>.
        /// </summary>
        protected override void Awake()
        {
            base.Awake();

            this.installedApplicationMonitor = this.GetComponent<AndroidInstalledApplicationMonitor>();

            if (this.installedApplicationMonitor != null)
            {
                this.installedApplicationSubscription = this.installedApplicationMonitor.Subscribe(this);
            }
        }

        /// <summary>
        /// Unsubscribes from the installed-application monitor, so a destroyed detector receives no more notifications.
        /// </summary>
        protected virtual void OnDestroy()
        {
            if (this.installedApplicationSubscription != null)
            {
                this.installedApplicationSubscription.Dispose();
                this.installedApplicationSubscription = null;
            }
        }

        #endregion

        // Device Apps
        #region Device Apps

        /// <summary>
        /// The installed-application monitor this detector observes, if any.
        /// </summary>
        private AndroidInstalledApplicationMonitor installedApplicationMonitor;

        /// <summary>
        /// The subscription to <see cref="installedApplicationMonitor"/>, disposed when this detector is destroyed.
        /// </summary>
        private IDisposable installedApplicationSubscription;

        /// <summary>
        /// Builds a detection status and notifies observers and event listeners.
        /// </summary>
        /// <param name="_AndroidCheatingType">The detected type of cheating.</param>
        /// <param name="_FailedToRetrieveData">Whether the source monitor failed to retrieve its data.</param>
        /// <param name="_Applications">Blacklisted package names found installed. Null when the list could not be read.</param>
        private void OnDetectCheating(EAndroidCheatingType _AndroidCheatingType, bool _FailedToRetrieveData, System.Collections.Generic.IReadOnlyList<String> _Applications)
        {
            this.PossibleCheatingDetected = true;

            AndroidCheatingDetectionStatus var_DetectionStatus = new AndroidCheatingDetectionStatus(_FailedToRetrieveData ? 0.75f : this.PossibilityOfFalsePositive, this.ThreatRating, _AndroidCheatingType, _FailedToRetrieveData, _Applications);

            this.Notify(var_DetectionStatus);

            this.OnCheatingDetectionEvent?.Invoke(var_DetectionStatus);
        }

        /// <summary>
        /// Checks the installed apps against the blacklist.
        /// </summary>
        /// <param name="_ApplicationStatus">The installed-application status to validate.</param>
        /// <returns>A coroutine enumerator.</returns>
        private IEnumerator ValidateDeviceApplications(AndroidInstalledApplicationStatus _ApplicationStatus)
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;

            if (var_Settings == null || !var_Settings.Android_UseBlacklistingforApplication)
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] Blacklisting of applications is disabled!"));

                yield break;
            }

            if (_ApplicationStatus.FailedToRetrieveData)
            {
                Debug.LogWarning("[GUPS][AntiCheat] The installed applications on the device could not be retrieved!");

                this.OnDetectCheating(EAndroidCheatingType.DEVICE_INSTALLED_APPS, true, null);

                yield break;
            }

            bool var_UnallowedApps = false;

            List<String> var_FoundBlacklistedApplications = new List<String>(_ApplicationStatus.Applications);

            if (var_FoundBlacklistedApplications.Count > 0)
            {
                foreach (String var_App in var_FoundBlacklistedApplications)
                {
                    Debug.LogWarning(String.Format("[GUPS][AntiCheat] The installed app '{0}' is blacklisted!", var_App));
                }

                var_UnallowedApps = true;
            }

            if (!var_UnallowedApps)
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] No unallowed applications found on the device!"));

                yield break;
            }

            this.OnDetectCheating(EAndroidCheatingType.DEVICE_INSTALLED_APPS, false, var_FoundBlacklistedApplications);
        }

        #endregion
    }
}
