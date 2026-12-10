// System
using System;
using System.Collections.Generic;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Android;
using GUPS.AntiCheat.Monitor.Desktop;
using GUPS.AntiCheat.Monitor.IOS;
using GUPS.AntiCheat.Settings;

namespace GUPS.AntiCheat.Detector.InstallSource
{
    /// <summary>
    /// Detects an install from a store or channel that is not on the allow list, on Android, iOS, and desktop.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Subscribes on awake to whichever of <see cref="AndroidPackageSourceMonitor"/>,
    /// <see cref="IOSPackageSourceMonitor"/>, and <see cref="DesktopPackageSourceMonitor"/> sit on the same
    /// <see cref="GameObject"/>. Each monitor reads the running platform only, so a normal player produces one report.
    /// A missing monitor turns that platform's check off.
    /// </para>
    /// <para>
    /// Android and iOS compare the operating-system installer with the allow list on that platform's settings tab.
    /// A monitor that cannot read the installer is reported, with a higher false-positive chance. Desktop compares the
    /// local store markers (Steam, Epic, GOG on Windows, macOS, and Linux; Microsoft Store on Windows only) with the
    /// desktop allow list. A desktop read that throws is not reported. <see cref="EDesktopAppStore.Unknown"/> is reported
    /// only when it is not on the allow list, and with a higher false-positive chance, because a direct download and
    /// an unrecognized store look the same.
    /// </para>
    /// <para>
    /// Allow-all is the default on every platform, so nothing is reported until that platform's list is turned on.
    /// In the editor and in development builds the check runs only when that platform's <c>Verify development builds</c>
    /// switch is on. The desktop monitor still does not classify inside the editor.
    /// </para>
    /// </remarks>
    /// <seealso cref="GUPS.AntiCheat.AntiCheatMonitor"/>
    public class PackageSourceDetector : ADetector<IPackageSourceDetectionStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Install Source Detector";

        #endregion

        // Platform
        #region Platform

        /// <summary>
        /// False-positive likelihood for an Android or iOS source that was read and is not allowed.
        /// </summary>
        private const float CMobileFalsePositive = 0.01f;

        /// <summary>
        /// False-positive likelihood when the Android or iOS monitor could not read the installer.
        /// </summary>
        private const float CRetrievalFailureFalsePositive = 0.75f;

        /// <summary>
        /// False-positive likelihood for a desktop store that was classified and is not allowed.
        /// Higher than mobile: the markers are local files, not an operating-system installer record.
        /// </summary>
        private const float CDesktopStoreFalsePositive = 0.05f;

        /// <summary>
        /// False-positive likelihood when the desktop source is <see cref="EDesktopAppStore.Unknown"/> and Unknown is
        /// not allowed. Direct downloads, itch.io, and a store this check does not recognize all look like this.
        /// </summary>
        private const float CDesktopUnclassifiedFalsePositive = 0.25f;

        /// <inheritdoc/>
#if UNITY_ANDROID || UNITY_IOS || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX
        public override bool IsSupported => true;
#else
        public override bool IsSupported => false;
#endif

        #endregion

        // Threat Rating
        #region Threat Rating

        /// <summary>
        /// The threat rating reported on every detection. An install from a store you did not allow points to a
        /// repackaged or pirated copy rather than to active cheating, so it ranks below the tampering detectors
        /// (Recommended: 350).
        /// </summary>
        [SerializeField]
        [Header("Threat Rating - Settings")]
        [Tooltip("The threat rating of this detector. An install from a store you did not allow points to a repackaged or pirated copy rather than to active cheating, so it ranks below the tampering detectors (Recommended: 350). Desktop matches are a weaker signal than Android and iOS, so their false-positive chance is higher.")]
        private uint threatRating = 350;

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
        public CheatingDetectionEvent<PackageSourceDetectionStatus> OnCheatingDetectionEvent = new CheatingDetectionEvent<PackageSourceDetectionStatus>();

        #endregion

        // Observer
        #region Observer

        /// <summary>
        /// Receives an install-source status from one of the three monitors and validates it against that platform's
        /// allow list.
        /// </summary>
        /// <param name="_Subject">The status published by the source monitor.</param>
        public override void OnNext(IWatchedSubject _Subject)
        {
            if (!this.IsActive || _Subject == null)
            {
                return;
            }

            if (_Subject is AndroidSourceStatus var_AndroidStatus)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (!this.DevelopmentChecksEnabled(EInstallSourcePlatform.Android))
                {
                    return;
                }
#endif
                this.ValidateAndroidSource(var_AndroidStatus);
            }
            else if (_Subject is IOSSourceStatus var_IOSStatus)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (!this.DevelopmentChecksEnabled(EInstallSourcePlatform.IOS))
                {
                    return;
                }
#endif
                this.ValidateIOSSource(var_IOSStatus);
            }
            else if (_Subject is DesktopSourceStatus var_DesktopStatus)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (!this.DevelopmentChecksEnabled(EInstallSourcePlatform.Desktop))
                {
                    return;
                }
#endif
                this.ValidateDesktopSource(var_DesktopStatus);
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
        /// Subscriptions to the install-source monitors. Disposed when this detector is destroyed.
        /// </summary>
        private readonly List<IDisposable> subscriptions = new List<IDisposable>();

        /// <summary>
        /// Subscribes to the install-source monitors on the same <see cref="GameObject"/>.
        /// </summary>
        protected override void Awake()
        {
            base.Awake();

            this.SubscribeMonitor(this.GetComponent<AndroidPackageSourceMonitor>());
            this.SubscribeMonitor(this.GetComponent<IOSPackageSourceMonitor>());
            this.SubscribeMonitor(this.GetComponent<DesktopPackageSourceMonitor>());
        }

        /// <summary>
        /// Subscribes to <paramref name="_Monitor"/> when it is present. A missing monitor turns that platform off.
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
        /// Unsubscribes from the install-source monitors, so a destroyed detector receives no more notifications.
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

        // Install source
        #region Install source

        /// <summary>
        /// Validates the Android installer against <see cref="GlobalSettings.Android_AllowedAppStores"/> and
        /// <see cref="GlobalSettings.Android_AllowedCustomAppStores"/>.
        /// </summary>
        /// <param name="_Status">The source status to validate.</param>
        private void ValidateAndroidSource(AndroidSourceStatus _Status)
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;
            if (var_Settings == null)
            {
                Debug.LogWarning("[GUPS][AntiCheat] Install source settings are missing. The Android installation source is not validated.");
                return;
            }

            if (var_Settings.Android_AllowAllAppStores)
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] All app stores are allowed. The installation source '{0}' is allowed!", _Status.AppStoreSource));
                return;
            }

            if (_Status.FailedToRetrieveData)
            {
                Debug.LogWarning("[GUPS][AntiCheat] The installation source could not be retrieved!");
                this.OnDetectCheating(EInstallSourcePlatform.Android, CRetrievalFailureFalsePositive, true, _Status.AppStoreSource.ToString(), _Status.AppStoreSourceIdentifier);
                return;
            }

            if (Contains(var_Settings.Android_AllowedAppStores, _Status.AppStoreSource))
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] The installation source '{0}' is allowed!", _Status.AppStoreSource));
                return;
            }

            if (Contains(var_Settings.Android_AllowedCustomAppStores, _Status.AppStoreSourceIdentifier))
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] The installation source '{0}' is allowed!", _Status.AppStoreSourceIdentifier));
                return;
            }

            Debug.LogWarning(String.Format("[GUPS][AntiCheat] The installation source '{0}' ({1}) is not allowed!", _Status.AppStoreSource, _Status.AppStoreSourceIdentifier));
            this.OnDetectCheating(EInstallSourcePlatform.Android, CMobileFalsePositive, false, _Status.AppStoreSource.ToString(), _Status.AppStoreSourceIdentifier);
        }

        /// <summary>
        /// Validates the iOS distribution channel against <see cref="GlobalSettings.IOS_AllowedAppStores"/> and
        /// <see cref="GlobalSettings.IOS_AllowedCustomAppStores"/>.
        /// </summary>
        /// <param name="_Status">The source status to validate.</param>
        private void ValidateIOSSource(IOSSourceStatus _Status)
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;
            if (var_Settings == null)
            {
                Debug.LogWarning("[GUPS][AntiCheat] Install source settings are missing. The iOS installation source is not validated.");
                return;
            }

            if (var_Settings.IOS_AllowAllAppStores)
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] All app stores are allowed. The installation source '{0}' is allowed!", _Status.AppStoreSource));
                return;
            }

            if (_Status.FailedToRetrieveData)
            {
                Debug.LogWarning("[GUPS][AntiCheat] The installation source could not be retrieved!");
                this.OnDetectCheating(EInstallSourcePlatform.IOS, CRetrievalFailureFalsePositive, true, _Status.AppStoreSource.ToString(), _Status.AppStoreSourceIdentifier);
                return;
            }

            if (Contains(var_Settings.IOS_AllowedAppStores, _Status.AppStoreSource))
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] The installation source '{0}' is allowed!", _Status.AppStoreSource));
                return;
            }

            if (Contains(var_Settings.IOS_AllowedCustomAppStores, _Status.AppStoreSourceIdentifier))
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] The installation source '{0}' is allowed!", _Status.AppStoreSourceIdentifier));
                return;
            }

            Debug.LogWarning(String.Format("[GUPS][AntiCheat] The installation source '{0}' ({1}) is not allowed!", _Status.AppStoreSource, _Status.AppStoreSourceIdentifier));
            this.OnDetectCheating(EInstallSourcePlatform.IOS, CMobileFalsePositive, false, _Status.AppStoreSource.ToString(), _Status.AppStoreSourceIdentifier);
        }

        /// <summary>
        /// Validates the desktop store against <see cref="GlobalSettings.Desktop_AllowedAppStores"/>.
        /// </summary>
        /// <param name="_Status">The source status to validate.</param>
        private void ValidateDesktopSource(DesktopSourceStatus _Status)
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;
            if (var_Settings == null)
            {
                Debug.LogWarning("[GUPS][AntiCheat] Install source settings are missing. The desktop installation source is not validated.");
                return;
            }

            if (var_Settings.Desktop_AllowAllAppStores)
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] All app stores are allowed. The installation source '{0}' is allowed!", _Status.AppStoreSource));
                return;
            }

            // A thrown file read is not evidence. Unknown from a completed pass still goes through the allow list.
            if (_Status.FailedToRetrieveData)
            {
                Debug.LogWarning("[GUPS][AntiCheat] The installation source could not be retrieved! It is not reported.");
                return;
            }

            if (Contains(var_Settings.Desktop_AllowedAppStores, _Status.AppStoreSource))
            {
                Debug.Log(String.Format("[GUPS][AntiCheat] The installation source '{0}' is allowed!", _Status.AppStoreSource));
                return;
            }

            float var_FalsePositive = _Status.AppStoreSource == EDesktopAppStore.Unknown
                ? CDesktopUnclassifiedFalsePositive
                : CDesktopStoreFalsePositive;

            Debug.LogWarning(String.Format("[GUPS][AntiCheat] The installation source '{0}' ({1}) is not allowed!", _Status.AppStoreSource, _Status.AppStoreSourceIdentifier));
            this.OnDetectCheating(EInstallSourcePlatform.Desktop, var_FalsePositive, false, _Status.AppStoreSource.ToString(), _Status.AppStoreSourceIdentifier);
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR

        /// <summary>
        /// Reads the per-platform development switch. A missing settings asset skips the check.
        /// </summary>
        /// <param name="_Platform">The platform that published the status.</param>
        /// <returns><c>true</c> when development builds and the editor should be validated.</returns>
        private bool DevelopmentChecksEnabled(EInstallSourcePlatform _Platform)
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;
            if (var_Settings == null)
            {
                return false;
            }

            switch (_Platform)
            {
                case EInstallSourcePlatform.Android:
                    return var_Settings.Android_Enable_Development;
                case EInstallSourcePlatform.IOS:
                    return var_Settings.IOS_Enable_Development;
                case EInstallSourcePlatform.Desktop:
                    return var_Settings.Desktop_Enable_Development;
                default:
                    return false;
            }
        }

#endif

        /// <summary>
        /// Returns <c>true</c> when <paramref name="_List"/> contains <paramref name="_Value"/>.
        /// </summary>
        /// <typeparam name="T">The list element type.</typeparam>
        /// <param name="_List">The allow list. Null is treated as empty.</param>
        /// <param name="_Value">The value to find.</param>
        /// <returns><c>true</c> when the value is on the list.</returns>
        private static bool Contains<T>(List<T> _List, T _Value)
        {
            return _List != null && _List.Contains(_Value);
        }

        /// <summary>
        /// Builds a detection status and notifies observers and event listeners.
        /// </summary>
        /// <param name="_Platform">The platform whose install source was rejected.</param>
        /// <param name="_FalsePositive">The false-positive likelihood in the range <c>[0.0, 1.0]</c>.</param>
        /// <param name="_FailedToRetrieveData">Whether the source monitor failed to retrieve its data.</param>
        /// <param name="_SourceName">The recognized source name.</param>
        /// <param name="_SourceIdentifier">The raw source identifier.</param>
        private void OnDetectCheating(EInstallSourcePlatform _Platform, float _FalsePositive, bool _FailedToRetrieveData, String _SourceName, String _SourceIdentifier)
        {
            this.PossibleCheatingDetected = true;

            PackageSourceDetectionStatus var_Status = new PackageSourceDetectionStatus(_FalsePositive, this.ThreatRating, _Platform, _FailedToRetrieveData, _SourceName, _SourceIdentifier);

            this.Notify(var_Status);

            this.OnCheatingDetectionEvent?.Invoke(var_Status);
        }

        #endregion
    }
}
