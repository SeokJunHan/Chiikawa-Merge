// System
using System;

// Unity
using UnityEngine;

// GUPS - AntiCheat
using GUPS.AntiCheat.Settings;

namespace GUPS.AntiCheat
{
    /// <summary>
    /// Ensures an <see cref="AntiCheatMonitor"/> exists before and after the first scene loads.
    /// </summary>
    public static class RuntimeInitialize
    {
        // Constants
        #region Constants

        /// <summary>
        /// Resources path (no extension) of the monitor prefab used when
        /// <see cref="GlobalSettings.AntiCheatMonitor_Prefab"/> is unassigned or has no
        /// <see cref="AntiCheatMonitor"/>.
        /// </summary>
        public const String FallbackPrefabResourcePath = "Prefabs/Anti-Cheat-Monitor";

        #endregion

        // Instance Id
        #region Instance Id

        /// <summary>
        /// Identifier of the <see cref="AntiCheatMonitor"/> observed by <see cref="OnBeforeFirstSceneLoaded"/>.
        /// Unset when no monitor existed and none could be created.
        /// </summary>
#if UNITY_6000_3_OR_NEWER
        public static EntityId BeforeFirstSceneLoadedInstanceId { get; private set; }
#else
        public static int BeforeFirstSceneLoadedInstanceId { get; private set; }
#endif

        /// <summary>
        /// Identifier of the <see cref="AntiCheatMonitor"/> observed by <see cref="OnAfterFirstSceneLoaded"/>.
        /// Unset when no monitor existed and none could be created.
        /// </summary>
#if UNITY_6000_3_OR_NEWER
        public static EntityId AfterFirstSceneLoadedInstanceId { get; private set; }
#else
        public static int AfterFirstSceneLoadedInstanceId { get; private set; }
#endif

        /// <summary>
        /// Prevents repeating the missing-prefab warning for every callback.
        /// </summary>
        private static bool hasWarnedMissingPrefab;

        #endregion

        // Callbacks
        #region Callbacks

        /// <summary>
        /// Ensures a monitor exists before the first scene is loaded and stores its instance id.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void OnBeforeFirstSceneLoaded()
        {
            BeforeFirstSceneLoadedInstanceId = EnsureMonitor();
        }

        /// <summary>
        /// Ensures a monitor exists after the first scene is loaded and stores its instance id.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void OnAfterFirstSceneLoaded()
        {
            AfterFirstSceneLoadedInstanceId = EnsureMonitor();
        }

        #endregion

        // Monitor
        #region Monitor

        /// <summary>
        /// Returns the identifier of an existing monitor, or of one created from the assigned prefab or the
        /// Resources fallback. Returns an unset identifier when no monitor could be created.
        /// </summary>
        /// <returns>The monitor identifier, or an unset identifier.</returns>
#if UNITY_6000_3_OR_NEWER
        private static EntityId EnsureMonitor()
#else
        private static int EnsureMonitor()
#endif
        {
            AntiCheatMonitor var_Monitor = FindMonitor();

            if (var_Monitor == null)
            {
                var_Monitor = CreateMonitor();
            }

            if (var_Monitor == null)
            {
#if UNITY_6000_3_OR_NEWER
                return EntityId.None;
#else
                return 0;
#endif
            }

#if UNITY_6000_3_OR_NEWER
            return var_Monitor.GetEntityId();
#else
            return var_Monitor.GetInstanceID();
#endif
        }

        /// <summary>
        /// Finds a monitor already present, including inactive objects. Does not access
        /// <see cref="AntiCheatMonitor"/>'s singleton getter, which would create a blank monitor.
        /// </summary>
        /// <remarks>
        /// Unity 2023.1 and newer, including Unity 6 and Unity 7, use <c>FindAnyObjectByType</c>.
        /// Unity 7 obsoletes the <c>FindObjectsByType</c> overloads that take <c>FindObjectsSortMode</c>, and
        /// <c>FindAnyObjectByType</c> is the supported way to retrieve any one component. Unity 2021 and 2022 use
        /// <c>FindObjectOfType</c>, which is not obsolete there.
        /// </remarks>
        /// <returns>The found monitor, or <c>null</c>.</returns>
        private static AntiCheatMonitor FindMonitor()
        {
#if UNITY_2023_1_OR_NEWER
            return UnityEngine.Object.FindAnyObjectByType<AntiCheatMonitor>(FindObjectsInactive.Include);
#else
            return UnityEngine.Object.FindObjectOfType<AntiCheatMonitor>(true);
#endif
        }

        /// <summary>
        /// Instantiates the assigned settings prefab, then the Resources fallback, until one yields a monitor.
        /// </summary>
        /// <returns>The created monitor, or <c>null</c> when neither prefab can supply one.</returns>
        private static AntiCheatMonitor CreateMonitor()
        {
            GlobalSettings var_Settings = GlobalSettings.Instance;
            GameObject var_AssignedPrefab = var_Settings != null ? var_Settings.AntiCheatMonitor_Prefab : null;

            if (var_AssignedPrefab != null)
            {
                AntiCheatMonitor var_FromAssigned = InstantiateMonitor(var_AssignedPrefab);
                if (var_FromAssigned != null)
                {
                    return var_FromAssigned;
                }
            }

            GameObject var_FallbackPrefab = Resources.Load<GameObject>(FallbackPrefabResourcePath);
            if (var_FallbackPrefab != null)
            {
                AntiCheatMonitor var_FromFallback = InstantiateMonitor(var_FallbackPrefab);
                if (var_FromFallback != null)
                {
                    return var_FromFallback;
                }
            }

            WarnMissingPrefab();
            return null;
        }

        /// <summary>
        /// Instantiates <paramref name="_Prefab"/> and returns the <see cref="AntiCheatMonitor"/> on it or a child.
        /// The instance is removed when it does not contain a monitor.
        /// </summary>
        /// <param name="_Prefab">Prefab to instantiate.</param>
        /// <returns>The monitor on the instance, or <c>null</c>.</returns>
        private static AntiCheatMonitor InstantiateMonitor(GameObject _Prefab)
        {
            GameObject var_Instance = UnityEngine.Object.Instantiate(_Prefab);
            AntiCheatMonitor var_Monitor = GetMonitorComponent(var_Instance);

            if (var_Monitor == null)
            {
                UnityEngine.Object.DestroyImmediate(var_Instance);
                return null;
            }

            return var_Monitor;
        }

        /// <summary>
        /// Returns the <see cref="AntiCheatMonitor"/> on <paramref name="_Object"/> or a child, including inactive
        /// children. Generic <c>GetComponent</c> and <c>GetComponentInChildren(bool)</c> are current from Unity 2021
        /// through Unity 7.
        /// </summary>
        /// <param name="_Object">Instantiated prefab root.</param>
        /// <returns>The monitor component, or <c>null</c>.</returns>
        private static AntiCheatMonitor GetMonitorComponent(GameObject _Object)
        {
            if (_Object == null)
            {
                return null;
            }

            AntiCheatMonitor var_OnRoot = _Object.GetComponent<AntiCheatMonitor>();
            if (var_OnRoot != null)
            {
                return var_OnRoot;
            }

            return _Object.GetComponentInChildren<AntiCheatMonitor>(true);
        }

        /// <summary>
        /// Logs once that neither the settings prefab nor the Resources fallback could create a monitor.
        /// </summary>
        private static void WarnMissingPrefab()
        {
            if (hasWarnedMissingPrefab)
            {
                return;
            }

            hasWarnedMissingPrefab = true;

            UnityEngine.Debug.LogWarning("[GUPS][AntiCheat] RuntimeInitialize: No AntiCheatMonitor could be created. Assign AntiCheatMonitor_Prefab in the AntiCheat settings, or add a Resources prefab at " + FallbackPrefabResourcePath + ".");
        }

        #endregion
    }
}
