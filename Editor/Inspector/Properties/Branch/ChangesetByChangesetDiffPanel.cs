using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.CM.Common;
using Codice.CM.Common.Mount;
using Codice.Utils;
using PlasticGui;
using PlasticGui.Diff;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.Diff.Type;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Inspector.Properties.Branch
{
    internal class ChangesetByChangesetDiffPanel :
        VisualElement,
        ExploreChangesetsPanel.IChangesetByChangesetPanel
    {
        internal ExploreChangesetsPanel ExploreChangesetsPanel =>
            mExploreChangesetsPanel;
        internal PropertiesPanel PropertiesPanel => mPropertiesPanel;
        internal DiffPanel DiffPanel => mDiffPanel;
        internal TwoPaneSplitView SplitView => mSplitView;

        internal ChangesetByChangesetDiffPanel(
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
            mRelativeSizes = SplitViewRelativeSizes.Load(
                UnityConstants.DIFF_SPLITTER_SETTINGS_NAME,
                new float[]
                {
                    DEFAULT_CHANGESETS_RELATIVE_SIZE,
                    DEFAULT_DETAILS_RELATIVE_SIZE
                });

            mShowDiffsDataCalculator = ShowChangesetDiffsDataCalculator.BuildForUnix(
                new GetDifferences());

            mExploreChangesetsPanel = new ExploreChangesetsPanel(this);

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

            mExploreChangesets = new ExploreChangesets(mDiffPanel, mExploreChangesetsPanel);

            BuildComponents();

            RegisterEvents();
        }

        internal void ClearInfo()
        {
            mSelectedMountWithPath = null;
            mSelectedRepObjectInfo = null;

            RefreshChangesetsList();
        }

        internal void UpdateInfo(
            MountPointWithPath mountWithPath,
            RepObjectInfo repObjectInfo)
        {
            if (mSelectedRepObjectInfo != null &&
                mSelectedRepObjectInfo.Equals(repObjectInfo))
                return;

            mSelectedMountWithPath = mountWithPath;
            mSelectedRepObjectInfo = repObjectInfo;

            if (repObjectInfo is BranchInfo)
                RefreshChangesetsList();
        }

        internal void OnEnable()
        {
            mExploreChangesetsPanel.OnEnable();
            mPropertiesPanel.OnEnable();
            mDiffPanel.OnEnable();

            RegisterEvents();
        }

        internal void OnDisable()
        {
            mExploreChangesetsPanel.OnDisable();
            mPropertiesPanel.OnDisable();
            mDiffPanel.OnDisable();

            UnRegisterEvents();

            SplitterSettings.Save(mRelativeSizes, UnityConstants.DIFF_SPLITTER_SETTINGS_NAME);
        }

        internal void Update()
        {
            mExploreChangesetsPanel.Update();
            mDiffPanel.Update();
            mPropertiesPanel.Update();
        }

        void ExploreChangesetsPanel.IChangesetByChangesetPanel.ShowSelectedChangesetDiffs()
        {
            ChangesetInfo selectedChangeset = mExploreChangesetsPanel.GetSelectedChangeset();

            if (selectedChangeset == null || mSelectedMountWithPath == null)
                return;

            mPropertiesPanel.UpdateInfo(selectedChangeset, mSelectedMountWithPath.RepSpec);

            mExploreChangesets.LoadChangesetDiffs(
                selectedChangeset,
                mShowDiffsDataCalculator,
                new CancelToken());
        }

        void ExploreChangesetsPanel.IChangesetByChangesetPanel.ShowContentOrEmptyState(
            IEnumerable<ChangesetInfo> changesets)
        {
            mExploreChangesets.ShowContentOrEmptyState(changesets);
        }

        void RefreshChangesetsList()
        {
            mPropertiesPanel.ClearInfo();
            mDiffPanel.ClearInfo();
            mExploreChangesets.CleanSelectedChangeset();

            mExploreChangesets.SetBranchInfo(
                (BranchInfo)mSelectedRepObjectInfo,
                mSelectedMountWithPath?.RepSpec);

            mExploreChangesets.LoadChangesets();
        }

        void RegisterEvents()
        {
            mSplitView.RegisterCallback<GeometryChangedEvent>(OnSplitViewGeometryChanged);
            mSplitView.RegisterCallback<PointerCaptureOutEvent>(OnSplitViewPointerCaptureOut);
        }

        void UnRegisterEvents()
        {
            mSplitView.UnregisterCallback<GeometryChangedEvent>(OnSplitViewGeometryChanged);
            mSplitView.UnregisterCallback<PointerCaptureOutEvent>(OnSplitViewPointerCaptureOut);
        }

        void OnSplitViewGeometryChanged(GeometryChangedEvent evt)
        {
            if (evt.newRect.height <= 0 || evt.newRect.height == evt.oldRect.height)
                return;

            mSplitView.schedule.Execute(ApplyRelativeSizes);
        }

        void OnSplitViewPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            mRelativeSizes = SplitViewRelativeSizes.FromSplitterDrag(
                mSplitView, evt.target, CHANGESETS_PANE_INDEX, mRelativeSizes);
        }

        void ApplyRelativeSizes()
        {
            SplitViewRelativeSizes.Apply(
                mSplitView, mRelativeSizes, CHANGESETS_PANE_INDEX, CHANGESETS_PANE_MIN_HEIGHT);
        }

        void BuildComponents()
        {
            style.flexGrow = 1;

            mExploreChangesetsPanel.style.minHeight = CHANGESETS_PANE_MIN_HEIGHT;

            mDiffPanel.style.flexGrow = 1;
            mDiffPanel.style.flexBasis = 0;

            VisualElement detailsPane = new VisualElement();
            detailsPane.style.minHeight = DETAILS_PANE_MIN_HEIGHT;
            detailsPane.Add(ControlBuilder.Separators.CreateHorizontalSeparator());
            detailsPane.Add(mPropertiesPanel);
            detailsPane.Add(ControlBuilder.Separators.CreateHorizontalSeparator());
            detailsPane.Add(mDiffPanel);

            mSplitView = ControlBuilder.SplitView.CreateVertical(
                CHANGESETS_PANE_INDEX, CHANGESETS_PANE_MIN_HEIGHT);
            mSplitView.Add(mExploreChangesetsPanel);
            mSplitView.Add(detailsPane);
            mSplitView.style.flexGrow = 1;

            Add(mSplitView);
        }

        float[] mRelativeSizes;
        RepObjectInfo mSelectedRepObjectInfo;
        MountPointWithPath mSelectedMountWithPath;
        TwoPaneSplitView mSplitView;

        readonly ExploreChangesetsPanel mExploreChangesetsPanel;
        readonly PropertiesPanel mPropertiesPanel;
        readonly DiffPanel mDiffPanel;
        readonly ExploreChangesets mExploreChangesets;
        readonly ExploreChangesets.IShowDiffsDataCalculator mShowDiffsDataCalculator;

        const int CHANGESETS_PANE_INDEX = 0;
        const float CHANGESETS_PANE_MIN_HEIGHT = 100;
        const float DETAILS_PANE_MIN_HEIGHT = 233;
        const float DEFAULT_CHANGESETS_RELATIVE_SIZE = 0.3f;
        const float DEFAULT_DETAILS_RELATIVE_SIZE = 0.7f;
    }
}
