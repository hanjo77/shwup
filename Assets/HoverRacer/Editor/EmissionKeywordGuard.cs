using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Keeps the neon materials glowing: URP Lit only draws emission when the _EMISSION keyword is on, and a
    /// reimport (e.g. after a package or editor upgrade) can drop it - then track edges and pylons turn black.
    /// After every script reload this turns the keyword back on for every generated material with an emission colour.
    /// </summary>
    [InitializeOnLoad]
    static class EmissionKeywordGuard
    {
        // Generated neon materials and the start gate materials (Content/Gates)
        static readonly string[] Folders = { "Assets/HoverRacer/Generated", "Assets/HoverRacer/Content/Gates" };

        static EmissionKeywordGuard() => EditorApplication.delayCall += Fix;

        [MenuItem("HoverRacer/Fix Neon Glow (Emission)")]
        static void Fix()
        {
            int fixedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", Folders))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat == null || !mat.HasProperty("_EmissionColor")) continue;
                if (mat.GetColor("_EmissionColor").maxColorComponent <= 0f || mat.IsKeywordEnabled("_EMISSION")) continue;
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(mat);
                fixedCount++;
            }
            if (fixedCount == 0) return;
            AssetDatabase.SaveAssets();
            Debug.Log($"[HoverRacer] Emission switched back on for {fixedCount} neon material(s).");
        }
    }
}
