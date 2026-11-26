using System;
using System.Collections.Generic;
using System.IO;

using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Unity.PlasticSCM.Editor.Diff.Asset.Common.UnityObject
{
    internal class SerializedFileObjects : IDisposable
    {
        internal UnityEngine.Object[] Objects { get { return mObjects; } }

        SerializedFileObjects(UnityEngine.Object[] objects, Scene previewScene)
        {
            mObjects = objects;
            mPreviewScene = previewScene;
        }

        internal static SerializedFileObjects Read(string file)
        {
            if (IsSceneOrPrefab(file))
                return ReadFromPreviewScene(file);

            UnityEngine.Object[] objects =
                InternalEditorUtility.LoadSerializedFileAndForget(file);

            if (objects == null)
                return Empty();

            return new SerializedFileObjects(objects, default(Scene));
        }

        void IDisposable.Dispose()
        {
            if (mObjects == null)
                return;

            UnityEngine.Object[] objects = mObjects;
            mObjects = null;

            // Closing the preview scene destroys its hierarchy but not the assets the file
            // embeds (a mesh serialized in the scene), so those go with the loops below
            if (mPreviewScene.IsValid())
                EditorSceneManager.ClosePreviewScene(mPreviewScene);

            DestroyGameObjects(objects);
            DestroyRemainingObjects(objects);
        }

        // LoadSerializedFileAndForget does not support scenes and prefabs: its consistency pass
        // deletes the stripped prefab-instance objects but still returns them, which crashes the
        // editor (UUM-155702). A preview scene loads them without touching the open scenes.
        static SerializedFileObjects ReadFromPreviewScene(string file)
        {
            if (!File.Exists(file))
                return Empty();

            // Taken before opening: what opening adds outside the hierarchy belongs to the file
            HashSet<UnityEngine.Object> loadedBeforeOpening =
                PreviewSceneObjects.GetLoadedObjectsOutsideHierarchy();

            Scene previewScene = EditorSceneManager.OpenPreviewScene(file);

            if (!previewScene.IsValid())
                return Empty();

            try
            {
                return new SerializedFileObjects(
                    PreviewSceneObjects.CollectSerializedInFile(
                        previewScene, loadedBeforeOpening),
                    previewScene);
            }
            catch
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
                throw;
            }
        }

        static SerializedFileObjects Empty()
        {
            return new SerializedFileObjects(
                Array.Empty<UnityEngine.Object>(), default(Scene));
        }

        static void DestroyGameObjects(UnityEngine.Object[] objects)
        {
            foreach (UnityEngine.Object obj in objects)
            {
                if (obj == null)
                    continue;

                if (!(obj is GameObject))
                    continue;

                UnityEngine.Object.DestroyImmediate(obj, allowDestroyingAssets: true);
            }
        }

        // Components of the GameObjects destroyed above are already gone (Unity's overloaded ==
        // reports them null), so what reaches here is standalone objects plus any orphan Component
        // whose GameObject was not in the file. Unity refuses to destroy a Transform on its own.
        static void DestroyRemainingObjects(UnityEngine.Object[] objects)
        {
            foreach (UnityEngine.Object obj in objects)
            {
                if (obj == null)
                    continue;

                if (obj is Transform)
                    continue;

                UnityEngine.Object.DestroyImmediate(obj, allowDestroyingAssets: true);
            }
        }

        static bool IsSceneOrPrefab(string file)
        {
            string extension = Path.GetExtension(file);

            return string.Equals(extension, ".unity", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".prefab", StringComparison.OrdinalIgnoreCase);
        }

        UnityEngine.Object[] mObjects;
        readonly Scene mPreviewScene;
    }
}
