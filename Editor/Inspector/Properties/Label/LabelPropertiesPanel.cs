using System;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.QueryViews;
using Unity.PlasticSCM.Editor.Inspector.Properties.Attributes;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.BrowseRepository;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Label
{
    internal class LabelPropertiesPanel :
        VisualElement,
        IGetRepositorySpec,
        AttributePanel.IMarkdownTooltipHost
    {
        internal LabelPropertiesPanel(
            Action repaint,
            WorkspaceInfo wkInfo,
            IWorkspaceWindow workspaceWindow,
            EditorWindow parentWindow)
        {
            mPropertiesPanel = new PropertiesPanel(repaint, workspaceWindow, parentWindow);

            mBrowseRepositoryPanel = new BrowseRepositoryPanel(
                wkInfo,
                this,
                repaint);

            BuildComponents();
        }

        internal void OnEnable()
        {
            mPropertiesPanel.OnEnable();
            mBrowseRepositoryPanel.OnEnable();
        }

        internal void OnDisable()
        {
            mPropertiesPanel.OnDisable();
            mBrowseRepositoryPanel.OnDisable();
        }

        internal void Update()
        {
            mBrowseRepositoryPanel.Update();
            mPropertiesPanel.Update();
        }

        internal void ResetForTesting()
        {
            ClearInfo();
        }

        internal void ClearInfo()
        {
            mSelectedRepObjectInfoData = null;
            mPropertiesPanel.ClearInfo();
            mBrowseRepositoryPanel.ClearInfo();
        }

        internal void SetSelectedObject(SelectedRepObjectInfoData selectedRepObjectInfoData)
        {
            mSelectedRepObjectInfoData = selectedRepObjectInfoData;

            mPropertiesPanel.UpdateInfo(selectedRepObjectInfoData.ObjectInfo, selectedRepObjectInfoData.RepSpec);
            mBrowseRepositoryPanel.UpdateInfo((MarkerExtendedInfo)selectedRepObjectInfoData.ObjectInfo);
        }

        RepositorySpec IGetRepositorySpec.Get()
        {
            if (mSelectedRepObjectInfoData == null)
                return null;

            return mSelectedRepObjectInfoData.RepSpec;
        }

        MarkdownAttributeTooltipPopup AttributePanel.IMarkdownTooltipHost.
            CreateMarkdownTooltipPopup()
        {
            return new MarkdownAttributeTooltipPopup(this);
        }

        void BuildComponents()
        {
            style.flexGrow = 1;

            Add(mPropertiesPanel);
            Add(ControlBuilder.Separators.CreateHorizontalSeparator());
            Add(mBrowseRepositoryPanel);
        }

        PropertiesPanel mPropertiesPanel;
        BrowseRepositoryPanel mBrowseRepositoryPanel;

        SelectedRepObjectInfoData mSelectedRepObjectInfoData;
    }
}
