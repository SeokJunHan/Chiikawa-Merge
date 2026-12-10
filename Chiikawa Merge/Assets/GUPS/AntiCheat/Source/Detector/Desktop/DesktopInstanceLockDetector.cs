// System
using System;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Settings;

namespace GUPS.AntiCheat.Detector.Desktop
{
    /// <summary>
    /// Reports a second process of this game on the same machine.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The check is opt-in through <see cref="GlobalSettings.Desktop_LockSingleInstance"/>, which is off by default.
    /// A second copy matters for multiplayer and is harmless for local co-op. While the setting is off, no lock is
    /// taken and nothing is reported.
    /// </para>
    /// <para>
    /// The first process holds <see cref="InstanceLock"/> until it quits. A later process that cannot take the same
    /// lock reports once. The process that holds the lock does not report. This detector does not close the game.
    /// Attach a punisher when a second copy should end the session.
    /// </para>
    /// <para>
    /// The lock is the handle the running game holds. On Windows that handle is a named mutex. On macOS and Linux it
    /// is a lock on an open file. Quitting releases the handle. A crash or a kill releases it too, because the
    /// operating system closes the handle when the process is gone, so the next start can take the lock. A start is
    /// reported only while a previous process of this game is still running.
    /// </para>
    /// <para>
    /// Development builds and the Unity editor skip the lock unless
    /// <see cref="GlobalSettings.Desktop_Enable_Development"/> is on, so play mode does not pin a built player.
    /// A failure to create the lock is logged and is not reported as cheating.
    /// </para>
    /// </remarks>
    /// <seealso cref="GUPS.AntiCheat.AntiCheatMonitor"/>
    public class DesktopInstanceLockDetector : ADetector<IDesktopCheatingDetectionStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Instance Lock Detector";

        #endregion

        // Platform
        #region Platform

        /// <inheritdoc/>
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX || UNITY_EDITOR
        public override bool IsSupported => true;
#else
        public override bool IsSupported => false;
#endif

        #endregion

        // Threat Rating
        #region Threat Rating

        /// <summary>
        /// The false-positive likelihood reported with a second-copy detection. Low because the project turned the
        /// lock on (Recommended: 0.05).
        /// </summary>
        [SerializeField]
        [Header("Threat Rating - Settings")]
        [Tooltip("The possibility of a false positive when a second copy of this game is already running. Low because the project opted in (Recommended: 0.05).")]
        [Range(0f, 1f)]
        private float possibilityOfFalsePositive = 0.05f;

        /// <summary>
        /// Gets the false-positive likelihood reported with a second-copy detection.
        /// </summary>
        public float PossibilityOfFalsePositive => this.possibilityOfFalsePositive;

        /// <summary>
        /// The threat rating reported when another copy already holds the lock. Below the exit punisher at the
        /// default monitor sensitivity, so the game is not closed unless a punisher says so (Recommended: 400).
        /// </summary>
        [SerializeField]
        [Tooltip("The threat rating when another copy of this game is already running. This does not close the game by itself (Recommended: 400).")]
        private uint threatRating = 400;

        /// <inheritdoc/>
        public override uint ThreatRating { get => this.threatRating; protected set => this.threatRating = value; }

        /// <inheritdoc/>
        public override bool PossibleCheatingDetected { get; protected set; } = false;

        #endregion

        // Observable
        #region Observable

        /// <summary>
        /// Unity event raised when a second copy is reported. Useful to wire up reactions through the inspector
        /// without writing an <see cref="IObserver{T}"/>.
        /// </summary>
        [Header("Observable - Settings")]
        [Tooltip("A unity event that is used to subscribe to the cheating detection events.")]
        public CheatingDetectionEvent<DesktopCheatingDetectionStatus> OnCheatingDetectionEvent = new CheatingDetectionEvent<DesktopCheatingDetectionStatus>();

        #endregion

        // Observer
        #region Observer

        /// <inheritdoc/>
        public override void OnNext(IWatchedSubject _Subject)
        {
            // Does not observe any subjects.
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

        // Detection
        #region Detection

        /// <summary>
        /// Evidence sent with the notification. No path and no player directory.
        /// </summary>
        private const String Evidence = "Another copy of this game is already running on this machine.";

        /// <summary>
        /// Whether this component has already reported a second copy.
        /// </summary>
        private bool reported;

        /// <summary>
        /// Whether this component holds a share of the process lock and must release it.
        /// </summary>
        private bool holdsLock;

        /// <summary>
        /// Guards the quit hook so a domain reload does not subscribe twice.
        /// </summary>
        private static bool quittingHooked;

        /// <summary>
        /// Tries the lock once. Returns <c>false</c> when the setting is off, this process holds the lock, or the
        /// lock could not be created. Returns <c>true</c> when another process already holds it.
        /// </summary>
        /// <returns><c>true</c> when a second copy was found; otherwise <c>false</c>.</returns>
        public bool ManualScan()
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;

            // Missing settings stay off. A second copy is harmless until the project opts in.
            if (var_Settings == null || !var_Settings.Desktop_LockSingleInstance)
            {
                return false;
            }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (!var_Settings.Desktop_Enable_Development)
            {
                return false;
            }
#endif

            if (this.reported)
            {
                return true;
            }

            String var_Token = InstanceLock.BuildToken(Application.companyName, Application.productName);
            InstanceLock.AcquireResult var_Result = InstanceLock.TryAcquire(var_Token, this.OwnerId());

            if (var_Result == InstanceLock.AcquireResult.Acquired || var_Result == InstanceLock.AcquireResult.AlreadyHeld)
            {
                this.holdsLock = true;
                return false;
            }

            if (var_Result == InstanceLock.AcquireResult.Unavailable)
            {
                String var_Detail = String.IsNullOrEmpty(InstanceLock.LastFailure) ? String.Empty : " " + InstanceLock.LastFailure;
                Debug.LogWarning("[GUPS][AntiCheat] DesktopInstanceLockDetector could not create the instance lock. A second copy is not reported." + var_Detail);
                return false;
            }

            this.reported = true;
            this.OnDetectCheating(EDesktopCheatingType.MULTIPLE_INSTANCES, Evidence);
            return true;
        }

        /// <summary>
        /// Builds the detection status and notifies observers and event listeners.
        /// </summary>
        /// <param name="_Type">The detected type of cheating.</param>
        /// <param name="_Evidence">A short evidence string. No path.</param>
        private void OnDetectCheating(EDesktopCheatingType _Type, String _Evidence)
        {
            this.PossibleCheatingDetected = true;

            DesktopCheatingDetectionStatus var_Status = new DesktopCheatingDetectionStatus(this.PossibilityOfFalsePositive, this.ThreatRating, _Type, _Evidence);

            this.Notify(var_Status);
            this.OnCheatingDetectionEvent?.Invoke(var_Status);
        }

        /// <summary>
        /// Owner id for this component. Stable for the lifetime of the object, so a repeated scan does not add a
        /// second hold.
        /// </summary>
        /// <returns>The Unity instance id.</returns>
        private String OwnerId()
        {
            return this.GetInstanceID().ToString();
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Drops any lock left from a previous domain and releases it again when the player quits.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAfterDomainReload()
        {
            InstanceLock.ReleaseAll();
            quittingHooked = false;
            HookQuit();
        }

        /// <summary>
        /// Subscribes once to <see cref="Application.quitting"/> so the lock is released even if this component is
        /// destroyed without <c>OnDestroy</c>.
        /// </summary>
        private static void HookQuit()
        {
            if (quittingHooked)
            {
                return;
            }

            quittingHooked = true;
            Application.quitting += OnQuitting;
        }

        /// <summary>
        /// Releases the process lock as the player quits.
        /// </summary>
        private static void OnQuitting()
        {
            InstanceLock.ReleaseAll();
        }

        /// <summary>
        /// Runs the one check at start. There is no recheck: the holder cannot see a later attempt.
        /// </summary>
        protected virtual void Start()
        {
            HookQuit();

            if (this.IsActive)
            {
                this.ManualScan();
            }
        }

        /// <summary>
        /// Drops this component's hold. The native lock stays while another component in this process still holds it.
        /// </summary>
        protected virtual void OnDestroy()
        {
            if (!this.holdsLock)
            {
                return;
            }

            this.holdsLock = false;
            InstanceLock.Release(this.OwnerId());
        }

        #endregion
    }
}
