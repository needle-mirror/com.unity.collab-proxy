using System;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.MergeRequest;
using PlasticGui.WorkspaceWindow.QueryViews.Branches;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.Inspector.Properties.Attributes;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.Diff;
using UnityEditor;
using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Branch
{
    internal class BranchPropertiesPanel :
        VisualElement,
        DiffModeSelector.IDiffModeListener,
        AttributePanel.IMarkdownTooltipHost
    {
        internal bool IsChangesetByChangesetModeForTesting
        {
            get { return IsChangesetByChangesetMode(); }
            set
            {
                mDiffModeSelector.SetSelectedSegmentWithoutNotify(value ?
                    DiffModeSelector.DIFF_CHANGESET_BY_CHANGESET :
                    DiffModeSelector.DIFF_ENTIRE_BRANCH);
                UpdateDiffModeVisibility();
            }
        }

        internal DiffPanel DiffPanel => mDiffPanel;
        internal DiffModeSelector DiffModeSelector => mDiffModeSelector;
        internal PropertiesPanel PropertiesPanel => mPropertiesPanel;
        internal BranchMergeRequestPanel MergeRequestPanel => mMergeRequestPanel;
        internal ChangesetByChangesetDiffPanel ChangesetByChangesetDiffPanel =>
            mChangesetByChangesetDiffPanel;

        internal BranchPropertiesPanel(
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
            AsyncMergeRequestLoader mergeRequestLoader,
            EditorWindow parentWindow,
            bool isGluonMode)
        {
            mRepaint = repaint;

            mPropertiesPanel = new PropertiesPanel(repaint, workspaceWindow, parentWindow);

            if (mergeRequestLoader != null)
            {
                mMergeRequestPanel = new BranchMergeRequestPanel(
                    wkInfo,
                    workspaceWindow,
                    parentWindow,
                    showDownloadPlasticExeWindow,
                    processExecutor,
                    mergeRequestLoader);
            }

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

            mChangesetByChangesetDiffPanel = new ChangesetByChangesetDiffPanel(
                repaint,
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

            BuildComponents(
                GetSavedDiffMode(),
                out mDiffModeSelector,
                out mPropertiesSeparator);

            UpdateDiffModeVisibility();
        }

        internal void OnEnable()
        {
            mDiffModeSelector.OnEnable();
            mPropertiesPanel.OnEnable();
            mDiffPanel.OnEnable();
            mChangesetByChangesetDiffPanel.OnEnable();

            if (mMergeRequestPanel != null)
                mMergeRequestPanel.OnEnable();
        }

        internal void OnDisable()
        {
            mDiffModeSelector.OnDisable();
            mPropertiesPanel.OnDisable();
            mDiffPanel.OnDisable();
            mChangesetByChangesetDiffPanel.OnDisable();

            if (mMergeRequestPanel != null)
                mMergeRequestPanel.OnDisable();
        }

        internal void Update()
        {
            mDiffPanel.Update();
            mPropertiesPanel.Update();
            mChangesetByChangesetDiffPanel.Update();
        }

        internal void ResetForTesting()
        {
            ClearInfo();

            SessionState.EraseInt(TOOLBAR_INDEX_KEY);
            IsChangesetByChangesetModeForTesting = false;
        }

        internal void ClearInfo()
        {
            mSelectedRepObjectInfoData = null;
            mPropertiesPanel.ClearInfo();
            mDiffPanel.ClearInfo();
            mChangesetByChangesetDiffPanel.ClearInfo();

            if (mMergeRequestPanel != null)
                mMergeRequestPanel.ClearInfo();
        }

        internal void SetSelectedObject(SelectedRepObjectInfoData selectedRepObjectInfoData)
        {
            mSelectedRepObjectInfoData = selectedRepObjectInfoData;

            UpdateDiffModeVisibility();

            BranchInfo selectedBranchInfo = (BranchInfo)selectedRepObjectInfoData.ObjectInfo;

            if (IsChangesetByChangesetMode())
            {
                mChangesetByChangesetDiffPanel.UpdateInfo(selectedRepObjectInfoData.MountPoint, selectedBranchInfo);
            }
            else
            {
                mPropertiesPanel.UpdateInfo(selectedBranchInfo, selectedRepObjectInfoData.RepSpec);

                if (mMergeRequestPanel != null)
                {
                    mMergeRequestPanel.UpdateInfo(
                        selectedRepObjectInfoData.RepSpec, selectedBranchInfo);
                }

                mDiffPanel.UpdateInfo(selectedRepObjectInfoData.MountPoint, selectedBranchInfo);
            }
        }

        MarkdownAttributeTooltipPopup AttributePanel.IMarkdownTooltipHost.
            CreateMarkdownTooltipPopup()
        {
            return new MarkdownAttributeTooltipPopup(this);
        }

        void DiffModeSelector.IDiffModeListener.SelectedSegmentChanged()
        {
            SessionState.SetInt(TOOLBAR_INDEX_KEY, mDiffModeSelector.SelectedSegment);

            SetSelectedObject(mSelectedRepObjectInfoData);
        }

        bool IsChangesetByChangesetMode()
        {
            return mDiffModeSelector.SelectedSegment ==
                DiffModeSelector.DIFF_CHANGESET_BY_CHANGESET;
        }

        bool IsTopLevelBranchSelected()
        {
            if (mSelectedRepObjectInfoData == null)
                return false;

            return BranchOperations.IsTopLevelBranch(
                (BranchInfo)mSelectedRepObjectInfoData.ObjectInfo);
        }

        void UpdateDiffModeVisibility()
        {
            bool bIsChangesetByChangesetMode = IsChangesetByChangesetMode();
            bool bIsMergeRequestPanelVisible = mMergeRequestPanel != null &&
                !bIsChangesetByChangesetMode && !IsTopLevelBranchSelected();

            mPropertiesPanel.SetVisible(!bIsChangesetByChangesetMode);
            mPropertiesPanel.SetIsFollowedByPanel(bIsMergeRequestPanelVisible);
            mPropertiesSeparator.SetVisible(!bIsChangesetByChangesetMode);
            mDiffPanel.SetVisible(!bIsChangesetByChangesetMode);
            mChangesetByChangesetDiffPanel.SetVisible(bIsChangesetByChangesetMode);

            if (mMergeRequestPanel != null)
                mMergeRequestPanel.SetVisible(bIsMergeRequestPanelVisible);
        }

        void BuildComponents(
            int diffMode,
            out DiffModeSelector diffModeSelector,
            out VisualElement propertiesSeparator)
        {
            style.flexGrow = 1;

            diffModeSelector = new DiffModeSelector(this, diffMode);
            diffModeSelector.style.flexShrink = 0;

            propertiesSeparator = ControlBuilder.Separators.CreateHorizontalSeparator();

            mDiffPanel.style.flexGrow = 1;
            mDiffPanel.style.flexBasis = 0;

            mChangesetByChangesetDiffPanel.style.flexBasis = 0;

            Add(diffModeSelector);
            Add(ControlBuilder.Separators.CreateHorizontalSeparator());
            Add(mPropertiesPanel);

            if (mMergeRequestPanel != null)
                Add(mMergeRequestPanel);

            Add(propertiesSeparator);
            Add(mDiffPanel);
            Add(mChangesetByChangesetDiffPanel);
        }

        static int GetSavedDiffMode()
        {
            int savedDiffMode = SessionState.GetInt(
                TOOLBAR_INDEX_KEY, DiffModeSelector.DIFF_ENTIRE_BRANCH);

            return savedDiffMode == DiffModeSelector.DIFF_CHANGESET_BY_CHANGESET ?
                DiffModeSelector.DIFF_CHANGESET_BY_CHANGESET :
                DiffModeSelector.DIFF_ENTIRE_BRANCH;
        }

        DiffPanel mDiffPanel;
        PropertiesPanel mPropertiesPanel;
        ChangesetByChangesetDiffPanel mChangesetByChangesetDiffPanel;
        SelectedRepObjectInfoData mSelectedRepObjectInfoData;
        readonly BranchMergeRequestPanel mMergeRequestPanel;
        readonly DiffModeSelector mDiffModeSelector;
        readonly VisualElement mPropertiesSeparator;
        readonly Action mRepaint;

        const string TOOLBAR_INDEX_KEY = "BranchPropertiesPanel.ToolbarIndex";
    }
}
