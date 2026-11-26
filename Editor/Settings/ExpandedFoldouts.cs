using System;
using System.Collections.Generic;

namespace Unity.PlasticSCM.Editor.Settings
{
    internal class ExpandedFoldouts
    {
        internal bool IsExpanded(ProjectSettingsFoldout foldout)
        {
            return mExpandedFoldouts.Contains(foldout);
        }

        internal void SetExpanded(ProjectSettingsFoldout foldout, bool isExpanded)
        {
            if (isExpanded)
            {
                mExpandedFoldouts.Add(foldout);
                return;
            }

            mExpandedFoldouts.Remove(foldout);
        }

        internal void ExpandAll()
        {
            foreach (ProjectSettingsFoldout foldout in
                Enum.GetValues(typeof(ProjectSettingsFoldout)))
            {
                mExpandedFoldouts.Add(foldout);
            }
        }

        internal void ExpandOnly(ProjectSettingsFoldout foldout)
        {
            mExpandedFoldouts.Clear();
            mExpandedFoldouts.Add(foldout);
        }

        readonly HashSet<ProjectSettingsFoldout> mExpandedFoldouts =
            new HashSet<ProjectSettingsFoldout>();
    }
}
