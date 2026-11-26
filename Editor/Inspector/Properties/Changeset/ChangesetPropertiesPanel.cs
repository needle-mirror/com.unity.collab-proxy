using System;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.Inspector.Properties.Attributes;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI.UIElements;
using UnityEditor;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Changeset
{
    internal class ChangesetPropertiesPanel :
        VisualElement,
        AttributePanel.IMarkdownTooltipHost
    {
        internal DiffPanel DiffPanel => mDiffPanel;

        internal ChangesetPropertiesPanel(
            Action repaint,
            WorkspaceInfo wkInfo,
            IWorkspaceWindow workspaceWindow,
            IViewSwitcher viewSwitcher,
            IHistoryViewLauncher historyViewLauncher,
            IRefreshView refreshView,
            IAssetStatusCache assetStatusCache,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IPendingChangesUpdater pendingChangesUpdater,
            IIncomingChangesUpdater developerIncomingChangesUpdater,
            IIncomingChangesUpdater gluonIncomingChangesUpdater,
            EditorWindow parentWindow,
            bool isGluonMode)
        {
            mRepaint = repaint;

            mRepaint = repaint;

            mPropertiesPanel = new PropertiesPanel(repaint, workspaceWindow, parentWindow);

            mDiffPanel = new DiffPanel(
                wkInfo,
                workspaceWindow,
                viewSwitcher,
                historyViewLauncher,
                refreshView,
                assetStatusCache,
                showDownloadPlasticExeWindow,
                processExecutor,
                pendingChangesUpdater,
                developerIncomingChangesUpdater,
                gluonIncomingChangesUpdater,
                parentWindow,
                isGluonMode);

            BuildComponents();
        }

        internal void Update()
        {
            mDiffPanel.Update();
            mPropertiesPanel.Update();
        }

        internal void OnEnable()
        {
            mPropertiesPanel.OnEnable();
            mDiffPanel.OnEnable();
        }

        internal void OnDisable()
        {
            mPropertiesPanel.OnDisable();
            mDiffPanel.OnDisable();
        }

        internal void ResetForTesting()
        {
            ClearInfo();
        }

        internal void ClearInfo()
        {
            mPropertiesPanel.ClearInfo();
            mDiffPanel.ClearInfo();
        }

        internal void SetSelectedObject(SelectedRepObjectInfoData selectedRepObjectInfoData)
        {
            mPropertiesPanel.UpdateInfo(selectedRepObjectInfoData.ObjectInfo, selectedRepObjectInfoData.RepSpec);
            mDiffPanel.UpdateInfo(selectedRepObjectInfoData.MountPoint, selectedRepObjectInfoData.ObjectInfo);
        }

        MarkdownAttributeTooltipPopup AttributePanel.IMarkdownTooltipHost.
            CreateMarkdownTooltipPopup()
        {
            return new MarkdownAttributeTooltipPopup(this);
        }

        void BuildComponents()
        {
            style.flexGrow = 1;

            mDiffPanel.style.flexGrow = 1;
            mDiffPanel.style.flexBasis = 0;

            Add(mPropertiesPanel);
            Add(ControlBuilder.Separators.CreateHorizontalSeparator());
            Add(mDiffPanel);
        }

        DiffPanel mDiffPanel;
        PropertiesPanel mPropertiesPanel;

        readonly Action mRepaint;
    }
}
