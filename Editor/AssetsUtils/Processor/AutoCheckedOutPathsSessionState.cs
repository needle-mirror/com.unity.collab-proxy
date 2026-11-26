using System.Collections.Generic;
using System.Text;

using UnityEditor;

using Codice.CM.Common;
using Unity.PlasticSCM.Editor.UI;

namespace Unity.PlasticSCM.Editor.AssetUtils.Processor
{
    internal static class AutoCheckedOutPathsSessionState
    {
        internal static Dictionary<string, long> Load(WorkspaceInfo wkInfo)
        {
            string serializedPaths = SessionState.GetString(GetKey(wkInfo), string.Empty);

            Dictionary<string, long> result = new Dictionary<string, long>();

            foreach (string entry in serializedPaths.Split(ENTRY_SEPARATOR))
            {
                int separatorIndex = entry.LastIndexOf(REVISION_SEPARATOR);

                if (separatorIndex <= 0)
                    continue;

                long baseRevisionId;

                if (!long.TryParse(entry.Substring(separatorIndex + 1), out baseRevisionId))
                    continue;

                result[entry.Substring(0, separatorIndex)] = baseRevisionId;
            }

            return result;
        }

        internal static void Save(WorkspaceInfo wkInfo, Dictionary<string, long> paths)
        {
            Dictionary<string, long> pathsToSave = new Dictionary<string, long>(paths);

            EditorDispatcher.Dispatch(() => SaveToSessionState(wkInfo, pathsToSave));
        }

        static void SaveToSessionState(WorkspaceInfo wkInfo, Dictionary<string, long> paths)
        {
            if (paths.Count == 0)
            {
                SessionState.EraseString(GetKey(wkInfo));
                return;
            }

            StringBuilder serializedPaths = new StringBuilder();

            foreach (KeyValuePair<string, long> path in paths)
            {
                if (serializedPaths.Length > 0)
                    serializedPaths.Append(ENTRY_SEPARATOR);

                serializedPaths.Append(path.Key);
                serializedPaths.Append(REVISION_SEPARATOR);
                serializedPaths.Append(path.Value);
            }

            SessionState.SetString(GetKey(wkInfo), serializedPaths.ToString());
        }

        static string GetKey(WorkspaceInfo wkInfo)
        {
            return KEY_PREFIX + wkInfo.ClientPath;
        }

        const char ENTRY_SEPARATOR = '\n';
        const char REVISION_SEPARATOR = '|';
        const string KEY_PREFIX = "UVCS.AutoCheckedOutPaths.";
    }
}
