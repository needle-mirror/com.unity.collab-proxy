using System;

using UnityEditor;

using Unity.PlasticSCM.Editor.Views.BranchExplorer.Options;

namespace Unity.PlasticSCM.Editor.UI
{
    internal static class CloseWindowIfNotMaximized
    {
        internal static void BranchExplorerOptions()
        {
            if (!EditorWindow.HasOpenInstances<BranchExplorerOptionsWindow>())
                return;

            BranchExplorerOptionsWindow window = EditorWindow.
                GetWindow<BranchExplorerOptionsWindow>(null, false);

            if (IsMaximized(window))
                return;

            window.Close();
        }

        internal static void SetIsMaximizedForTesting(
            Func<EditorWindow, bool> isMaximizedForTesting)
        {
            mIsMaximizedForTesting = isMaximizedForTesting;
        }

        static bool IsMaximized(EditorWindow window)
        {
            if (mIsMaximizedForTesting != null)
                return mIsMaximizedForTesting(window);

            return window.maximized;
        }

        static Func<EditorWindow, bool> mIsMaximizedForTesting;
    }
}
