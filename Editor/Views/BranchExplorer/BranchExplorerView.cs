using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.BaseCommands;
using Codice.Client.BaseCommands.BranchExplorer;
using Codice.Client.BaseCommands.BranchExplorer.ExplorerTree;
using Codice.Client.BaseCommands.BranchExplorer.Layout;
using Codice.Client.BaseCommands.Config;
using Codice.Client.Common;
using Codice.Client.Common.EventTracking;
using Codice.Client.Common.Threading;
using Codice.Client.Common.WebApi;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.BranchExplorer;
using PlasticGui.WorkspaceWindow.BranchExplorer.Search;
using PlasticGui.WorkspaceWindow.Configuration;
using PlasticGui.WorkspaceWindow.Filters;
using PlasticGui.WorkspaceWindow.MergeRequest;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.Headless;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.BranchExplorer.Options;
using Unity.PlasticSCM.Editor.Views.BranchExplorer.Virtualization;
using Unity.PlasticSCM.Editor.Views.Filters;
using LayoutFilters = Codice.Client.BaseCommands.LayoutFilters;

namespace Unity.PlasticSCM.Editor.Views.BranchExplorer
{
    internal class BranchExplorerView :
        VisualElement,
        IRefreshableView,
        IQueryRefreshableView,
        IWorkingObjectRefreshableView,
        IFocusedObjectObserver,
        IVirtualCanvasUpdateVisualsListener,
        IVirtualCanvasUpdateListener,
        FiltersPanel.IFilterableView,
        BranchExplorerOptionsWindow.IBranchExplorerView,
        ShowObjectInBranchExplorer.IView
    {
        internal BranchExplorerViewer BranchExplorerViewer { get { return mBranchExplorerViewer; } }
        internal ToolbarToggle ShowHiddenBranchesToggle => mShowHiddenBranchesToggle;

        internal BranchExplorerView(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            IPlasticWebRestApi restApi,
            LaunchTool.IProcessExecutor processExecutor,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            EditorWindow window,
            AsyncMergeRequestLoader mergeRequestLoader)
        {
            mWkInfo = wkInfo;
            mRepSpec = repSpec;
            mParentWindow = window;
            mShowObjectInBranchExplorer = new ShowObjectInBranchExplorer(this);

            CreateGUI(
                repSpec,
                restApi,
                processExecutor,
                showDownloadPlasticExeWindow,
                window,
                mergeRequestLoader);

            mBranchExplorerViewer.InitializeBranchExplorerViewMenu(
                restApi,
                mWkInfo,
                window,
                new HeadlessWorkspaceWindow(() => { }, SetWorkingObjectInfo),
                new HeadlessViewSwitcher(),
                new HeadlessMergeViewLauncher(UVCSPlugin.Instance),
                this,
                mSelectedObjectResolver,
                mProgressControls,
                null, //guiHelpEvents,
                null, //mOpenedCodeReviewWindows,
                UVCSPlugin.Instance.AssetStatusCache,
                UVCSPlugin.Instance.PendingChangesUpdater,
                PlasticGui.Plastic.API.IsGluonWorkspace(mWkInfo) ?
                    UVCSPlugin.Instance.GluonIncomingChangesUpdater :
                    UVCSPlugin.Instance.DeveloperIncomingChangesUpdater,
                GetShelvedChangesUpdater(),
                null,
                processExecutor,
                showDownloadPlasticExeWindow);

            ((IRefreshableView)this).Refresh();
        }

        internal void Dispose()
        {
            if (mFocusListener != null)
                mFocusListener.RemoveFocusedObjectObserver();

            mBranchExplorerViewer.Dispose();
            mEmptyStatePanel.Dispose();

            UnregisterCallback<KeyDownEvent>(OnKeyDown);

            mShowHiddenBranchesToggle.UnregisterValueChangedCallback(
                OnShowHiddenBranchesToggleChanged);

            mSearchField.DelayedSearchTextChanged -= OnDelayedSearchChanged;
            mSearchField.NextSearchResultRequested -= OnNextSearchrResultRequested;
            mSearchField.PreviousSearchResultRequested -= OnPreviousSearchrResultRequested;
            mSearchField.Dispose();
        }

        internal void RecalculateLayout()
        {
            mProgressControls.ShowProgress(
                PlasticLocalization.GetString(PlasticLocalization.Name.CalculatingViewLayout),
                TimeSpan.FromMilliseconds(1000));

            mBranchExplorerViewer.SaveRelativePosition();

            IThreadWaiter waiter = ThreadWaiter.GetWaiter();
            waiter.Execute(
                threadOperationDelegate: delegate
                {
                    mBranchExplorerViewer.RecalculateLayout(mRepSpec);
                },
                afterOperationDelegate: delegate
                {
                    ((IProgressControls)mProgressControls).HideProgress();

                    if (waiter.Exception != null)
                    {
                        mShowObjectInBranchExplorer.CancelPendingShow();
                        ExceptionsHandler.DisplayException(waiter.Exception);
                        return;
                    }

                    mBranchExplorerViewer.UpdateLayout();

                    RefreshSearchResultsIfNeeded();
                    UpdateEmptyStateVisibility();
                });
        }

        void IVirtualCanvasUpdateVisualsListener.OnVisualsUpdated()
        {
            try
            {
                if (mShowObjectInBranchExplorer.ShowPending())
                    return;

                if (mIsPendingToApplySearch)
                {
                    ApplySearch();
                    return;
                }

                if (mIsFirstLoad)
                {
                    mBranchExplorerViewer.NavigateToHome(false, false);
                    return;
                }

                mBranchExplorerViewer.RestoreRelativePosition();
            }
            finally
            {
                mIsFirstLoad = false;
            }
        }

        internal void OnWindowFocused()
        {
            if (mBranchExplorerViewer == null)
                return;

            ObjectDrawInfo selectedObject =
                mBranchExplorerViewer.Selection.GetSingleSelectedObject();

            if (selectedObject == null)
                return;

            mSelectedObjectDataUpdater.UpdateDisplayData(selectedObject);
        }

        void IFocusedObjectObserver.DelayedFocusedObjectChanged(ObjectDrawInfo focusedObject)
        {
            mSelectedObjectDataUpdater.UpdateDisplayData(focusedObject);
        }

        void IVirtualCanvasUpdateListener.OnDelayedCanvasUpdate()
        {
            // pending to check if it is needed
        }

        void FiltersPanel.IFilterableView.ApplyFilter()
        {
            RecalculateLayout();
        }

        bool FiltersPanel.IFilterableView.ApplyDateFilter(
            LayoutFilters.DateFilter oldFilter, LayoutFilters.DateFilter newFilter)
        {
            ((IRefreshableView)this).Refresh();
            return true;
        }

        void IRefreshableView.Refresh()
        {
            ((IQueryRefreshableView)this).RefreshAndSelect(null);
        }

        void IWorkingObjectRefreshableView.Refresh(WorkingObjectInfo workingObjectInfo)
        {
            SetWorkingObjectInfo(workingObjectInfo);
        }

        void BranchExplorerOptionsWindow.IBranchExplorerView.Redraw()
        {
            mBranchExplorerViewer.UpdateColorConfig();
            mBranchExplorerViewer.Redraw();
        }

        void BranchExplorerOptionsWindow.IBranchExplorerView.Refresh()
        {
            ((IRefreshableView)this).Refresh();
        }

        void BranchExplorerOptionsWindow.IBranchExplorerView.ClearSearchResults()
        {
            mBranchExplorerViewer.Search.ClearSearchResults();
        }

        void IQueryRefreshableView.RefreshAndSelect(RepObjectInfo objectToSelect)
        {
            if (mIsUpdating)
                return;

            mIsUpdating = true;

            // queued before the reload so the visuals updated
            // callback navigates to it on the refreshed layout
            if (objectToSelect != null)
                mShowObjectInBranchExplorer.Show(objectToSelect);

            CheckRepositorySpecChanged();

            RefreshIncomingChangesUpdater();
            RefreshShelvedChangesUpdater();

            ((IProgressControls)mProgressControls).ShowProgress(PlasticLocalization.GetString(
                PlasticLocalization.Name.LoadingBranchExplorer));

            mBranchExplorerViewer.SaveRelativePosition();

            /*List<ResolvedUser> availableUsers = new List<ResolvedUser>();*/

            BrExLayout brExLayout = null;
            BrExTree brExTree = null;

            WorkingObjectInfo workingObjectInfo = null;
            bool bInitializeConfig = false;
            //ResolvedUser currentUser = null;
            CmClientException hiddenBranchesNotSupportedException = null;
            IThreadWaiter waiter = ThreadWaiter.GetWaiter();
            waiter.Execute(
                threadOperationDelegate: delegate
                {
                    if (mConfig == null)
                    {
                        mConfig = WorkspaceUIConfiguration.Get(mWkInfo);

                        mBranchExplorerViewer.SetWorkspaceUIConfiguration(mConfig);
                        mFiltersPanel.SetWorkspaceUIConfiguration(mConfig);

                        bInitializeConfig = true;
                    }

                    workingObjectInfo = CalculateWorkingObjectInfo(mWkInfo);
                    //UpdateWorkingBranchInBranchFilter(workingObjectInfo);

                    brExLayout = CalculateBrExLayout.DisablingUnsupportedHiddenBranches(
                        mWkInfo,
                        mConfig,
                        (out BrExTree tree) => CalculateLayout(
                            mWkInfo,
                            mRepSpec,
                            mConfig,
                            workingObjectInfo,
                            out tree),
                        out brExTree,
                        out hiddenBranchesNotSupportedException);

                    mBranchExplorerViewer.SetLayout(brExLayout, brExTree);

                    /*currentUser = PlasticGui.Plastic.API.GetCurrentUser(mRepSpec.Server);

                    UpdateFilterBranchNames(mConfig, brExTree.GetBranches());
                    UpdateFilterUserNames(mConfig, availableUsers);*/
                },
                afterOperationDelegate: delegate
                {
                    try
                    {
                        mBranchExplorerViewer.SetColorConfig(
                            mWkInfo,
                            mRepSpec);

                        if (bInitializeConfig)
                        {
                            mBranchExplorerViewer.Zoom.InitializeZoomLevel();
                        }

                        // the option can be turned off by the load, even when it fails
                        if (mConfig != null)
                            UpdateShowHiddenBranchesToggle();

                        if (waiter.Exception != null)
                        {
                            mShowObjectInBranchExplorer.CancelPendingShow();
                            ExceptionsHandler.DisplayException(waiter.Exception);
                            return;
                        }

                        if (hiddenBranchesNotSupportedException != null)
                            ExceptionsHandler.DisplayException(hiddenBranchesNotSupportedException);

                        mBranchExplorerViewer.UpdateLayout();

                        RefreshSearchResultsIfNeeded();
                        UpdateEmptyStateVisibility();

                        /*mFiltersPanel.SetData(
                            UserFilterModel.ToModel(availableUsers),
                            UserFilterModel.ToModel(currentUser),
                            BranchFilterModel.ToModel(brExTree.GetBranches(), workingObjectInfo.BranchInfo),
                            BranchFilterModel.ToModel(workingObjectInfo.BranchInfo));*/
                        mFiltersPanel.LoadConfiguration();
                    }
                    finally
                    {
                        ((IProgressControls)mProgressControls).HideProgress();
                        mIsUpdating = false;
                    }
                });
        }

        internal void ShowObject(RepObjectInfo objectToShow)
        {
            mShowObjectInBranchExplorer.Show(objectToShow);
        }

        RepositorySpec ShowObjectInBranchExplorer.IView.RepSpec
        {
            get { return mRepSpec; }
        }

        WorkspaceUIConfiguration ShowObjectInBranchExplorer.IView.Config
        {
            get { return mConfig; }
        }

        BrExLayout ShowObjectInBranchExplorer.IView.ExplorerLayout
        {
            get { return mBranchExplorerViewer.ExplorerLayout; }
        }

        bool ShowObjectInBranchExplorer.IView.IsRefreshing
        {
            get { return mIsUpdating; }
        }

        bool ShowObjectInBranchExplorer.IView.CanWidenDateFilter
        {
            get { return mConfig != null; }
        }

        void ShowObjectInBranchExplorer.IView.SelectObject(ObjectDrawInfo drawInfo)
        {
            // centered because the user did not have the object on screen:
            // the other callers keep scrolling only when it is not visible
            mBranchExplorerViewer.SelectObject(drawInfo, ScrollPosition.Center);

            // only this flow shows an object on demand, so only here the
            // diagram takes the focus and the keyboard navigation continues
            // from the object, as it does after a click
            mBranchExplorerViewer.FocusCanvas();
        }

        void ShowObjectInBranchExplorer.IView.SaveConfiguration()
        {
            mConfig.Save(mWkInfo);
        }

        void ShowObjectInBranchExplorer.IView.LoadFiltersConfiguration()
        {
            mFiltersPanel.LoadConfiguration();
        }

        void ShowObjectInBranchExplorer.IView.Refresh()
        {
            ((IQueryRefreshableView)this).RefreshAndSelect(null);
        }

        void ShowObjectInBranchExplorer.IView.ShowObjectNotVisibleWarning()
        {
            mParentWindow.ShowNotification(new GUIContent(
                PlasticLocalization.Name.ObjectNotVisibleInBranchExplorer.GetString()));
        }

        void ShowObjectInBranchExplorer.IView.Post(Action action)
        {
            schedule.Execute(action);
        }

        void SetWorkingObjectInfo(WorkingObjectInfo workingObjectInfo)
        {
            if (mIsUpdating)
                return;

            if (IsHomeChangesetVisible(workingObjectInfo.GetChangesetId()))
            {
                SetWorkingObjectInfoAndRecalculateLayout(workingObjectInfo);
                return;
            }

            ((IRefreshableView)this).Refresh();
        }

        bool IsHomeChangesetVisible(long homeChangesetId)
        {
            return FindDrawInfo.GetChangeset(
                mBranchExplorerViewer?.ExplorerLayout?.ChangesetDraws,
                homeChangesetId) != null;
        }

        void SetWorkingObjectInfoAndRecalculateLayout(WorkingObjectInfo workingObjectInfo)
        {
            if (mIsUpdating)
                return;

            mIsUpdating = true;

            mProgressControls.ShowProgress(
                PlasticLocalization.GetString(PlasticLocalization.Name.CalculatingViewLayout),
                TimeSpan.FromMilliseconds(1000));

            CheckRepositorySpecChanged();

            IThreadWaiter waiter = ThreadWaiter.GetWaiter();
            waiter.Execute(
                threadOperationDelegate: delegate
                {
                    Guid currentObject;
                    mBranchExplorerViewer.ExplorerTree.SetCurrentBranchAndChangeset(
                        workingObjectInfo.GetChangesetId(),
                        workingObjectInfo.BranchInfo != null ? workingObjectInfo.BranchInfo.Name : string.Empty,
                        out currentObject);

                    //UpdateWorkingBranchInBranchFilter(workingObjectInfo);

                    mBranchExplorerViewer.ExplorerTree.CalculateRelevantChangesets();

                    BrExLayout brExLayout = null;
                    BrExTree brExTree = null;

                    brExLayout = CalculateLayout(
                        mWkInfo,
                        mRepSpec,
                        mConfig,
                        workingObjectInfo,
                        out brExTree);

                    mBranchExplorerViewer.SetLayout(brExLayout, brExTree);
                },
                afterOperationDelegate: delegate
                {
                    ((IProgressControls)mProgressControls).HideProgress();

                    mIsUpdating = false;

                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.DisplayException(waiter.Exception);
                        return;
                    }

                    /*mFiltersPanel.BranchFilterButtonPanel.FilterPopup.UpdateCurrentModel(
                        BranchFilterModel.ToModel(workingObjectInfo.BranchInfo));*/

                    mBranchExplorerViewer.UpdateLayout();
                });
        }

        static BrExLayout CalculateLayout(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            WorkspaceUIConfiguration config,
            WorkingObjectInfo workingObjectInfo,
            out BrExTree brExTree)
        {
            return PlasticGui.Plastic.API.GetBranchExplorerLayout(
                wkInfo,
                repSpec,
                GetFilters(wkInfo, repSpec, config.Rules, null),
                config.DisplayOptions,
                workingObjectInfo,
                out brExTree);
        }

        static FilterCollection GetFilters(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            List<Rule> rulesConfig,
            CustomFilterData customFilterData)
        {
            if (customFilterData == null)
                return ObtainFilters.FromRules(wkInfo, repSpec, rulesConfig);
            return CustomBranchExplorer.BuildCustomSelectedBranchesFilter(customFilterData);
        }

        static WorkingObjectInfo CalculateWorkingObjectInfo(WorkspaceInfo wkInfo)
        {
            if (wkInfo.IsTemporary)
                return WorkingObjectInfo.Empty;

            return WorkingObjectInfo.Calculate(wkInfo);
        }

        void UpdateEmptyStateVisibility()
        {
            if (mBranchExplorerViewer.ExplorerLayout == null)
                return;

            if (mBranchExplorerViewer.ExplorerLayout.ColumnDraws.Count == 0)
            {
                mBranchExplorerViewer.visible = false;
                mEmptyStatePanel.visible = true;
                return;
            }

            mBranchExplorerViewer.visible = true;
            mEmptyStatePanel.visible = false;
        }

        void CheckRepositorySpecChanged()
        {
            RepositorySpec repSpec = PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo);
            if (repSpec == null || repSpec.Equals(mRepSpec))
                return;

            mRepSpec = repSpec;
            UpdateRepositorySpecInViews(mRepSpec);
        }

        void UpdateRepositorySpecInViews(RepositorySpec repSpec)
        {
            mSelectedObjectResolver.UpdateRepositorySpec(repSpec);
            mSelectedObjectDataUpdater.UpdateRepositorySpec(repSpec);
            mBranchExplorerViewer.UpdateRepositorySpec(repSpec);
            mFiltersPanel.UpdateRepositorySpec(repSpec);
        }

        void ResetFiltersClick()
        {
            TrackFeatureUseEvent.For(
                mRepSpec,
                TrackFeatureUseEvent.Features.DesktopGUI.Filters.Reset);

            ResetBrExFilters.ToDefault(mConfig.DisplayOptions, out bool bRefreshView);

            mConfig.Save(mWkInfo);
            mFiltersPanel.LoadConfiguration();

            if (bRefreshView)
            {
                ((IRefreshableView)this).Refresh();
                return;
            }

            RecalculateLayout();
        }

        void OnRefreshClicked()
        {
            ((IRefreshableView)this).Refresh();
        }

        void OnShowHiddenBranchesToggleChanged(ChangeEvent<bool> evt)
        {
            TrackFeatureUseEvent.For(
                mRepSpec,
                TrackFeatureUseEvent.Features.DesktopGUI.Filters.Other.IncludeHiddenButton);

            mConfig.DisplayOptions.ShowHiddenBranches = evt.newValue;
            mConfig.Save(mWkInfo);

            ((IRefreshableView)this).Refresh();
        }

        void UpdateShowHiddenBranchesToggle()
        {
            mShowHiddenBranchesToggle.SetValueWithoutNotify(
                mConfig.DisplayOptions.ShowHiddenBranches);
        }

        void OnOptionsClicked()
        {
            BranchExplorerOptionsWindow.ShowWindow();
        }

        void RefreshIncomingChangesUpdater()
        {
            if (UVCSPlugin.Instance.DeveloperIncomingChangesUpdater != null)
                UVCSPlugin.Instance.DeveloperIncomingChangesUpdater.Update(DateTime.Now);

            if (UVCSPlugin.Instance.GluonIncomingChangesUpdater != null)
                UVCSPlugin.Instance.GluonIncomingChangesUpdater.Update(DateTime.Now);
        }

        void RefreshShelvedChangesUpdater()
        {
            UVCSWindow window = GetWindowIfOpened.UVCS();

            if (window == null)
                return;

            window.ShelvedChangesUpdater?.Update(DateTime.Now);
        }

        void CreateGUI(
            RepositorySpec repSpec,
            IPlasticWebRestApi restApi,
            LaunchTool.IProcessExecutor processExecutor,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            EditorWindow window,
            AsyncMergeRequestLoader mergeRequestLoader)
        {
            style.flexDirection = FlexDirection.Column;
            style.flexGrow = 1;

            var toolbar = ControlBuilder.Toolbar.Create();

            mRefreshButton = ControlBuilder.Toolbar.CreateImageButtonLeft(
                Images.GetRefreshIcon(),
                PlasticLocalization.Name.RefreshButton.GetString(),
                OnRefreshClicked);

            mFiltersPanel = new FiltersPanel(
                mWkInfo,
                mRepSpec,
                FilterableViewType.BranchExplorerView,
                this);

            mShowHiddenBranchesToggle = ControlBuilder.Toolbar.CreateToggle(
                PlasticLocalization.Name.HiddenBranchesText.GetString(),
                PlasticLocalization.Name.HiddenBranchesExplanation.GetString());
            mShowHiddenBranchesToggle.RegisterValueChangedCallback(
                OnShowHiddenBranchesToggleChanged);

            toolbar.Add(mRefreshButton);
            toolbar.Add(mFiltersPanel);
            toolbar.Add(mShowHiddenBranchesToggle);

            var flexibleSpacer = new ToolbarSpacer();
            flexibleSpacer.style.flexGrow = 1;
            toolbar.Add(flexibleSpacer);

            mSearchField = new BrExSearchField();
            mSearchField.DelayedSearchTextChanged += OnDelayedSearchChanged;
            mSearchField.NextSearchResultRequested += OnNextSearchrResultRequested;
            mSearchField.PreviousSearchResultRequested += OnPreviousSearchrResultRequested;
            toolbar.Add(mSearchField);

            Add(toolbar);

            mBranchExplorerViewer = CreateBranchExplorerArea(
                repSpec,
                restApi,
                processExecutor,
                showDownloadPlasticExeWindow,
                window,
                mergeRequestLoader);

            mEmptyStatePanel = new BranchExplorerEmptyStatePanel(
                ResetFiltersClick);
            mEmptyStatePanel.visible = false;
            mEmptyStatePanel.style.position = Position.Absolute;
            mEmptyStatePanel.style.left = 0;
            mEmptyStatePanel.style.right = 0;
            mEmptyStatePanel.style.top = 0;
            mEmptyStatePanel.style.bottom = 0;

            var contentContainer = new VisualElement();
            contentContainer.style.flexGrow = 1;
            contentContainer.Add(mBranchExplorerViewer);
            contentContainer.Add(mEmptyStatePanel);
            Add(contentContainer);

            mSelectedObjectDataUpdater = new SelectedObjectDataUpdater(mRepSpec, window);

            mProgressControls = new OverlayProgressControls(
                mRefreshButton,
                mBranchExplorerViewer.OptionsButton,
                mBranchExplorerViewer.HomeButton,
                mBranchExplorerViewer.ZoomInButton,
                mBranchExplorerViewer.ZoomOutButton,
                mFiltersPanel,
                mShowHiddenBranchesToggle);
            Add(mProgressControls);

            RegisterCallback<KeyDownEvent>(OnKeyDown);
        }

        void OnKeyDown(KeyDownEvent evt)
        {
            if (!KeyboardEvents.IsFindShortcutPressed(evt))
                return;

            evt.StopPropagation();

            mSearchField.FocusSearchField();
        }

        void OnPreviousSearchrResultRequested()
        {
            FocusPreviousSearchResult();
        }

        void OnNextSearchrResultRequested()
        {
            FocusNextSearchResult();
        }

        void OnDelayedSearchChanged()
        {
            if (mIsUpdating)
            {
                mIsPendingToApplySearch = true;
                return;
            }

            ApplySearch();
        }

        void ApplySearch()
        {
            mIsPendingToApplySearch = false;
            ApplyNewSearchIfChanged();
        }

        bool ApplyNewSearchIfChanged()
        {
            BranchExplorerSearch search = mBranchExplorerViewer.Search;

            if (!search.FindItemsIfChanged(mSearchField.Text.Trim()))
                return false;

            search.FocusFirstSearchResult();

            UpdateSearchCounter();

            return true;
        }

        void FocusNextSearchResult()
        {
            if (mIsUpdating)
                return;

            if (ApplyNewSearchIfChanged())
                return;

            mBranchExplorerViewer.Search.FocusNextSearchResult();
            UpdateSearchCounter();
        }

        void FocusPreviousSearchResult()
        {
            if (mIsUpdating)
                return;

            if (ApplyNewSearchIfChanged())
                return;

            mBranchExplorerViewer.Search.FocusPreviousSearchResult();
            UpdateSearchCounter();
        }

        void RefreshSearchResultsIfNeeded()
        {
            if (mIsPendingToApplySearch)
                return;

            mBranchExplorerViewer.Search.RefreshCurrentSearch();
            UpdateSearchCounter();
        }

        void UpdateSearchCounter()
        {
            BranchExplorerSearch search = mBranchExplorerViewer.Search;

            mSearchField.UpdateSearchCounter(
                search.CurrentSearchIndex,
                search.TotalSearchResults);
        }

        BranchExplorerViewer CreateBranchExplorerArea(
            RepositorySpec repSpec,
            IPlasticWebRestApi restApi,
            LaunchTool.IProcessExecutor processExecutor,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            EditorWindow window,
            AsyncMergeRequestLoader mergeRequestLoader)
        {
            mFocusListener = new BranchExplorerFocusListener();
            mFocusListener.AddFocusedObjectObserver(this);

            IIssueTrackerExtension extension = PlasticGui.Plastic.API.GetIssueTracker(
                GlobalConfig.Instance, mWkInfo);

            BranchExplorerSelection selectionHandler =
                new BranchExplorerSelection(mFocusListener);

            mSelectedObjectResolver = new BranchExplorerSelectedObjectResolver(
                repSpec, selectionHandler);

            return new BranchExplorerViewer(
                mWkInfo,
                mRepSpec,
                extension,
                selectionHandler,
                this,
                this,
                mergeRequestLoader,
                OnOptionsClicked);
        }

        static IShelvedChangesUpdater GetShelvedChangesUpdater()
        {
            UVCSWindow window = GetWindowIfOpened.UVCS();

            if (window == null)
                return null;

            return window.ShelvedChangesUpdater;
        }

        WorkspaceInfo mWkInfo;
        RepositorySpec mRepSpec;

        OverlayProgressControls mProgressControls;
        BranchExplorerFocusListener mFocusListener;
        BranchExplorerSelectedObjectResolver mSelectedObjectResolver;

        volatile bool mIsUpdating;
        bool mIsPendingToApplySearch;
        bool mIsFirstLoad = true;

        ShowObjectInBranchExplorer mShowObjectInBranchExplorer;

        WorkspaceUIConfiguration mConfig;
        ToolbarButton mRefreshButton;
        FiltersPanel mFiltersPanel;
        ToolbarToggle mShowHiddenBranchesToggle;
        BranchExplorerViewer mBranchExplorerViewer;
        BranchExplorerEmptyStatePanel mEmptyStatePanel;

        BrExSearchField mSearchField;

        SelectedObjectDataUpdater mSelectedObjectDataUpdater;

        readonly EditorWindow mParentWindow;
    }
}
