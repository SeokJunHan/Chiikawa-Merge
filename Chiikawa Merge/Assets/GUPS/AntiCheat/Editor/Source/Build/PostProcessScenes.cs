// Microsoft
using System;

// Unity
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_6000_7_OR_NEWER || UNITY_7000_0_OR_NEWER
using UnityEditor.Build.Content;
#else
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
#endif

// GUPS - AntiCheat
using GUPS.AntiCheat;

namespace GUPS.AntiCheat.Editor.Build
{
    /// <summary>
    /// Adds a <see cref="Bootstrap"/> to every scene while a Player build is processing that scene.
    /// </summary>
    /// <remarks>
    /// The injected object's <c>Start</c> finds or creates the <see cref="AntiCheatMonitor"/>. Entering Play mode
    /// does not modify the scene.
    /// </remarks>
#if UNITY_6000_7_OR_NEWER || UNITY_7000_0_OR_NEWER
    internal class PostProcessScenes : AssetPostprocessor
#else
#if UNITY_2023_2_OR_NEWER
    [BuildCallbackVersion(1)]
#endif
    internal class PostProcessScenes : IProcessSceneWithReport
#endif
    {
#if UNITY_6000_7_OR_NEWER || UNITY_7000_0_OR_NEWER
        /// <summary>
        /// Gets the postprocessor version. Increment when the injected scene content changes.
        /// </summary>
        /// <returns>The current injection version.</returns>
        public override uint GetVersion()
        {
            return 1;
        }

        /// <summary>
        /// Gets the import order. <see cref="Int32.MaxValue"/> runs this processor after other postprocessors.
        /// </summary>
        /// <returns>The execution order.</returns>
        public override int GetPostprocessOrder()
        {
            return Int32.MaxValue;
        }

        /// <summary>
        /// During a Player build, adds a root <see cref="Bootstrap"/> when the scene does not already have one.
        /// </summary>
        /// <param name="_Scene">Scene currently being processed for the build.</param>
        /// <param name="_Context">States whether this invocation is a Player build or Play mode.</param>
        public void OnProcessScene(Scene _Scene, SceneImportContext _Context)
        {
            if (_Context.loadingReason != ProcessSceneMode.PlayerBuild)
            {
                return;
            }

            AddBootstrap(_Scene);
        }
#else
        /// <summary>
        /// Gets the callback order. <see cref="Int32.MaxValue"/> runs this processor after other scene processors.
        /// </summary>
        public int callbackOrder => Int32.MaxValue;

        /// <summary>
        /// During a Player build, adds a root <see cref="Bootstrap"/> when the scene does not already have one.
        /// </summary>
        /// <param name="_Scene">Scene currently being processed for the build.</param>
        /// <param name="_Report">Report for the current Player build. Null while entering Play mode.</param>
        public void OnProcessScene(Scene _Scene, BuildReport _Report)
        {
            // Play mode and AssetBundle invocations must leave the scene untouched.
            if (!BuildPipeline.isBuildingPlayer)
            {
                return;
            }

            AddBootstrap(_Scene);
        }
#endif

        /// <summary>
        /// Adds a root <see cref="Bootstrap"/> when <paramref name="_Scene"/> does not already contain one.
        /// </summary>
        /// <param name="_Scene">Scene being prepared for the Player build.</param>
        private static void AddBootstrap(Scene _Scene)
        {
            GameObject[] var_Roots = _Scene.GetRootGameObjects();
            for (int i = 0; i < var_Roots.Length; i++)
            {
                if (var_Roots[i].GetComponent<Bootstrap>() != null)
                {
                    return;
                }
            }

            GameObject var_Bootstrap = new GameObject("Bootstrap");
            var_Bootstrap.AddComponent<Bootstrap>();
            SceneManager.MoveGameObjectToScene(var_Bootstrap, _Scene);
        }
    }
}
