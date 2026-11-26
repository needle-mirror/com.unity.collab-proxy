using System.Collections.Generic;

using UnityEngine;

namespace Unity.PlasticSCM.Editor.Diff.Asset.Common.UnityObject
{
    // Scenes and prefabs are read through a preview scene, which does not load the
    // SceneRoots object: SerializedFileObjects returns their objects in hierarchy order,
    // so the Transforms with no parent are the roots in scene order.
    internal static class SceneRootsReader
    {
        internal static List<GameObject> ReadRootGameObjects(UnityEngine.Object[] objects)
        {
            List<GameObject> roots = new List<GameObject>();

            foreach (UnityEngine.Object obj in objects)
            {
                if (!(obj is Transform t))
                    continue;
                if (t.parent != null)
                    continue;
                if (t.gameObject == null)
                    continue;

                roots.Add(t.gameObject);
            }

            return roots;
        }
    }
}
