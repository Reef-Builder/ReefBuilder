using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ReefBuilder
{
    /// <summary>
    /// Reports broken references across build scenes, prefabs and materials:
    /// missing scripts, dangling object references and materials without a valid shader.
    /// Run from the menu (Tools/Reef Builder/Scan Missing References) or via script eval.
    /// </summary>
    public static class MissingReferenceScan
    {
        [MenuItem("Tools/Reef Builder/Scan Missing References")]
        private static void RunFromMenu()
        {
            var report = Run();
            Debug.Log(string.IsNullOrEmpty(report) ? "MissingReferenceScan: clean" : "MissingReferenceScan:\n" + report);
        }

        public static string Run()
        {
            var lines = new List<string>();

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try { ScanHierarchy(path, root, lines); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;
                if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                    lines.Add($"{path}: material has no valid shader");
                else
                    ScanObject(path, mat, lines);
            }

            // Open scenes additively so the user's open (possibly unsaved) scenes are untouched.
            foreach (var entry in EditorBuildSettings.scenes.Where(s => s.enabled))
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(entry.path);
                var openedHere = !scene.isLoaded;
                if (openedHere) scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Additive);
                try
                {
                    foreach (var root in scene.GetRootGameObjects())
                        ScanHierarchy(entry.path, root, lines);
                }
                finally
                {
                    if (openedHere) EditorSceneManager.CloseScene(scene, true);
                }
            }

            lines.Sort(System.StringComparer.Ordinal);
            return string.Join("\n", lines.Distinct());
        }

        private static void ScanHierarchy(string assetPath, GameObject root, List<string> lines)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var go = t.gameObject;
                var where = $"{assetPath}: {GetPath(t)}";
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                    lines.Add($"{where}: missing script");
                foreach (var c in go.GetComponents<Component>())
                    if (c != null) ScanObject(where + $" ({c.GetType().Name})", c, lines);
            }
        }

        private static void ScanObject(string where, Object obj, List<string> lines)
        {
            var so = new SerializedObject(obj);
            var it = so.GetIterator();
            while (it.NextVisible(true))
            {
                if (it.propertyType == SerializedPropertyType.ObjectReference
                    && it.objectReferenceValue == null
                    && it.objectReferenceEntityIdValue != UnityEngine.EntityId.None)
                    lines.Add($"{where}: broken reference '{it.propertyPath}'");
            }
        }

        private static string GetPath(Transform t)
        {
            var sb = new StringBuilder(t.name);
            while (t.parent != null) { t = t.parent; sb.Insert(0, t.name + "/"); }
            return sb.ToString();
        }
    }
}
