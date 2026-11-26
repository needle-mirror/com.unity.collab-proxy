using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Unity.PlasticSCM.Editor.Diff.Asset.Common.UnityObject
{
    // Reduces a preview scene to the objects its scene or prefab file serializes, so the diff
    // keeps pairing them by file ID: the GameObjects and components that have one (the live
    // objects behind stripped placeholders carry the stripped one), the PrefabInstance of every
    // instance and the objects no GameObject reaches (scene settings, embedded assets).
    // What the instantiated prefab assets bring is left out. Objects come in hierarchy
    // order, which SceneRootsReader relies on.
    internal static class PreviewSceneObjects
    {
        internal static HashSet<UnityEngine.Object> GetLoadedObjectsOutsideHierarchy()
        {
            HashSet<UnityEngine.Object> result = new HashSet<UnityEngine.Object>();

            foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll<UnityEngine.Object>())
            {
                if (IsOutsideHierarchy(obj))
                    result.Add(obj);
            }

            return result;
        }

        internal static UnityEngine.Object[] CollectSerializedInFile(
            Scene previewScene,
            HashSet<UnityEngine.Object> loadedBeforeOpening)
        {
            List<UnityEngine.Object> result = new List<UnityEngine.Object>();
            HashSet<UnityEngine.Object> added = new HashSet<UnityEngine.Object>();

            foreach (GameObject root in previewScene.GetRootGameObjects())
                CollectHierarchy(root.transform, result, added);

            CollectOutsideHierarchy(loadedBeforeOpening, result, added);

            return result.ToArray();
        }

        static void CollectHierarchy(
            Transform transform,
            List<UnityEngine.Object> result,
            HashSet<UnityEngine.Object> added)
        {
            GameObject go = transform.gameObject;

            AddIfSerializedInFile(go, result, added);

            foreach (Component component in go.GetComponents<Component>())
                AddIfSerializedInFile(component, result, added);

            if (PrefabUtility.IsAnyPrefabInstanceRoot(go))
                AddIfSerializedInFile(PrefabUtility.GetPrefabInstanceHandle(go), result, added);

            for (int i = 0; i < transform.childCount; i++)
                CollectHierarchy(transform.GetChild(i), result, added);
        }

        // No GameObject reaches the scene settings (occlusion, render, lightmap, navmesh) or the
        // assets a file embeds, so they are found among the objects that opening it created
        static void CollectOutsideHierarchy(
            HashSet<UnityEngine.Object> loadedBeforeOpening,
            List<UnityEngine.Object> result,
            HashSet<UnityEngine.Object> added)
        {
            foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll<UnityEngine.Object>())
            {
                if (!IsOutsideHierarchy(obj))
                    continue;

                if (loadedBeforeOpening.Contains(obj))
                    continue;

                AddIfSerializedInFile(obj, result, added);
            }
        }

        // Opening a scene also loads the prefab assets it instantiates and their importers:
        // those are persistent or importers, never objects of the opened file
        static bool IsOutsideHierarchy(UnityEngine.Object obj)
        {
            if (obj is GameObject || obj is Component || obj is AssetImporter)
                return false;

            return !EditorUtility.IsPersistent(obj);
        }

        static void AddIfSerializedInFile(
            UnityEngine.Object obj,
            List<UnityEngine.Object> result,
            HashSet<UnityEngine.Object> added)
        {
            if (obj == null)
                return;

            if (obj.GetLocalFileId() == 0)
                return;

            if (!added.Add(obj))
                return;

            result.Add(obj);
        }
    }
}
