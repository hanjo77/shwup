using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Switches the online race on when the Photon Fusion 2 SDK is in the project, and off when it is not:
    /// sets the scripting define HOVER_FUSION for every platform we build (Quest/Android, iOS, desktop, WebGL),
    /// so the Fusion code only compiles when Fusion is there. Then it makes the network prefab
    /// Resources/Online/FusionBikeState (a NetworkObject with <see cref="FusionBikeState"/>), if it is missing.
    /// Runs by itself after every compile; "HoverRacer/Online/Rebuild Network Prefab" makes the prefab again.
    /// </summary>
    [InitializeOnLoad]
    static class FusionSetup
    {
        const string Define = "HOVER_FUSION";
        const string PrefabFolder = "Assets/HoverRacer/Resources/Online";
        const string PrefabPath = PrefabFolder + "/FusionBikeState.prefab";

        static readonly NamedBuildTarget[] Targets =
        {
            NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone, NamedBuildTarget.WebGL,
        };

        static FusionSetup()
        {
            EditorApplication.delayCall += Check;
        }

        static bool FusionInstalled =>
            AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetType("Fusion.NetworkRunner", false) != null);

        static void Check()
        {
            bool installed = FusionInstalled;
            bool changed = false;
            foreach (NamedBuildTarget target in Targets)
            {
                string defines = PlayerSettings.GetScriptingDefineSymbols(target);
                List<string> list = defines.Split(';').Select(d => d.Trim()).Where(d => d.Length > 0).ToList();
                bool has = list.Contains(Define);
                if (installed == has) continue;
                if (installed) list.Add(Define); else list.Remove(Define);
                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list));
                changed = true;
            }
            if (changed)
            {
                Debug.Log(installed
                    ? "[HoverRacer] Photon Fusion found: online race switched on (define HOVER_FUSION). Scripts recompile now."
                    : "[HoverRacer] Photon Fusion not found: online race switched off (define HOVER_FUSION removed).");
                return; // the prefab is made after the recompile, when the Fusion code is compiled in
            }
#if HOVER_FUSION
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) BuildPrefab();
#endif
        }

#if HOVER_FUSION
        [MenuItem("HoverRacer/Online/Rebuild Network Prefab")]
        static void BuildPrefab()
        {
            if (!AssetDatabase.IsValidFolder("Assets/HoverRacer/Resources")) AssetDatabase.CreateFolder("Assets/HoverRacer", "Resources");
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/HoverRacer/Resources", "Online");
            var go = new GameObject("FusionBikeState");
            try
            {
                go.AddComponent<Fusion.NetworkObject>();
                go.AddComponent<FusionBikeState>();
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
                Debug.Log($"[HoverRacer] Network prefab saved: {PrefabPath}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
#endif
    }
}
