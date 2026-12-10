// Unity
using UnityEngine;

// GUPS - AntiCheat
using GUPS.AntiCheat.Detector;

namespace GUPS.AntiCheat.Debug
{
    /// <summary>
    /// Writes every detection forwarded by an <see cref="AntiCheatMonitor"/> to the Unity console.
    /// </summary>
    /// <remarks>
    /// Add this component to the AntiCheat Monitor. On <c>Start</c> it subscribes to
    /// <see cref="AntiCheatMonitor.OnCheatingDetected"/>.
    /// </remarks>
    [DisallowMultipleComponent]
    public class DebugCheatLog : MonoBehaviour
    {
        // Monitor
        #region Monitor

        /// <summary>
        /// Monitor this logger is subscribed to.
        /// </summary>
        private AntiCheatMonitor monitor;

        /// <summary>
        /// Subscribes to the monitor on this object, or to <see cref="AntiCheatMonitor.Instance"/>.
        /// </summary>
        private void Start()
        {
            this.monitor = this.GetComponent<AntiCheatMonitor>();

            if (this.monitor == null)
            {
                this.monitor = AntiCheatMonitor.Instance;
            }

            if (this.monitor == null)
            {
                UnityEngine.Debug.LogWarning("[AntiCheat] Debug Cheat Log found no AntiCheatMonitor.");
                return;
            }

            this.monitor.OnCheatingDetected.AddListener(this.LogDetection);
        }

        /// <summary>
        /// Drops the subscription so the persistent monitor does not keep this callback.
        /// </summary>
        private void OnDestroy()
        {
            if (this.monitor != null)
            {
                this.monitor.OnCheatingDetected.RemoveListener(this.LogDetection);
            }
        }

        /// <summary>
        /// Writes one console line for <paramref name="_Status"/>.
        /// </summary>
        /// <param name="_Status">Detection forwarded by the monitor.</param>
        private void LogDetection(ICheatingDetectionStatus _Status)
        {
            if (_Status == null)
            {
                return;
            }

            UnityEngine.Debug.LogWarning(Format(this.monitor, _Status));
        }

        #endregion

        // Format
        #region Format

        /// <summary>
        /// Builds the shared detection line used by the console log and the on-screen panel.
        /// </summary>
        /// <param name="_Monitor">Monitor whose accumulated threat level is included. May be null.</param>
        /// <param name="_Status">Detection to format.</param>
        /// <returns>One line beginning with <c>[AntiCheat]</c>.</returns>
        public static string Format(AntiCheatMonitor _Monitor, ICheatingDetectionStatus _Status)
        {
            float var_Level = _Monitor != null ? _Monitor.ThreatLevel : 0f;

            return $"[AntiCheat] {_Status.CheatType} | rating {_Status.ThreatRating} | false positive {_Status.PossibilityOfFalsePositive:0.00} | level {var_Level:0.0} | {_Status}";
        }

        #endregion
    }
}
