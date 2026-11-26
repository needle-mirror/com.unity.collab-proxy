using System.Collections.Generic;

namespace Unity.PlasticSCM.Editor.AssetMenu.Dialogs
{
    internal class MetaCache
    {
        internal bool HasMeta(string path)
        {
            return mCache.Contains(MetaPath.GetMetaPath(path));
        }

        internal List<string> GetExistingMeta(List<string> paths)
        {
            List<string> result = new List<string>();

            foreach (string path in paths)
            {
                string metaPath = MetaPath.GetMetaPath(path);

                if (!mCache.Contains(metaPath))
                    continue;

                result.Add(metaPath);
            }

            return result;
        }

        internal void Build(List<string> paths)
        {
            HashSet<string> indexedKeys = BuildIndexedKeys(paths);

            for (int i = paths.Count - 1; i >= 0; i--)
            {
                string currentPath = paths[i];

                if (!MetaPath.IsMetaPath(currentPath))
                    continue;

                string realPath = MetaPath.GetPathFromMetaPath(currentPath);

                if (!indexedKeys.Contains(realPath))
                    continue;

                mCache.Add(currentPath);
                paths.RemoveAt(i);
            }
        }

        static HashSet<string> BuildIndexedKeys(List<string> paths)
        {
            HashSet<string> result = new HashSet<string>();

            foreach (string path in paths)
            {
                if (MetaPath.IsMetaPath(path))
                    continue;

                result.Add(path);
            }

            return result;
        }

        readonly HashSet<string> mCache = new HashSet<string>();
    }
}
