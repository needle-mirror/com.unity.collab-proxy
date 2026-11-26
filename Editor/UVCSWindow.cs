using System;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.BaseCommands;
using Codice.Client.Common;
using Codice.Client.Common.Threading;
using Codice.CM.Common;
using Codice.LogWrapper;
using CodiceApp.EventTracking.Plastic;
using CodiceApp.EventTracking;
using GluonGui;
using PlasticGui;
using PlasticGui.EventTracking;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.Merge;
using PlasticGui.WorkspaceWindow.NotificationBar;
using PlasticGui.WorkspaceWindow.PendingChanges;
using Unity.PlasticSCM.Editor.AssetsOverlays.Cache;
using Unity.PlasticSCM.Editor.AssetMenu;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.Configuration;
using Unity.PlasticSCM.Editor.Configuration.CloudEdition.Welcome;
using Unity.PlasticSCM.Editor.Developer;
using Unity.PlasticSCM.Editor.Inspector;
using Unity.PlasticSCM.Editor.Settings;
using Unity.PlasticSCM.Editor.StatusBar;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.Toolbar;
using Unity.PlasticSCM.Editor.Topbar;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Avatar;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.CreateWorkspace;
using Unity.PlasticSCM.Editor.Views.Welcome;
using Unity.PlasticSCM.Editor.WebApi;

using GluonShelvedChangesNotification = Unity.PlasticSCM.Editor.Gluon.ShelvedChangesNotification;
using HubCreateWorkspace = Unity.PlasticSCM.Editor.Hub.Operations.CreateWorkspace;
using IGluonWorkspaceStatusChangeListener = PlasticGui.Gluon.IWorkspaceStatusChangeListener;
using ShelvedChangesNotification = Unity.PlasticSCM.Editor.Developer.ShelvedChangesNotification;

namespace Unity.PlasticSCM.Editor
{
    internal class UVCSWindow : EditorWindow,
        CheckShelvedChanges.IAutoRefreshApplyShelveView,
        CreateWorkspaceView.ICreateWorkspaceListener
    {
        internal WelcomeView WelcomeViewForTesting { get { return mWelcomeView; } }

        internal WorkspaceWindow WorkspaceWindowForTesting { get { return mWorkspaceWindow; } }

        internal ViewSwitcher ViewSwitcherForTesting { get { return mViewSwitcher; } }

        internal Topbar.Topbar TopbarForTesting { get { return mTopbar; } }

        internal NotificationsArea NotificationsAreaForTesting
        {
            get { return mNotificationsArea; }
        }

        internal NotificationsArea.IShelvedChangesNotification ShelvedChangesNotificationForTesting
        {
            get { return mShelvedChangesNotification; }
        }

        internal AIAssistantSkillBanner AIAssistantSkillBannerForTesting
        {
            get { return mAIAssistantSkillBanner; }
        }

        internal IViewSwitcher IViewSwitcher { get { return mViewSwitcher; } }

        internal IMergeViewLauncher IMergeViewLauncher { get { return mViewSwitcher; } }

        internal IHistoryViewLauncher IHistoryViewLauncher { get { return mViewSwitcher; } }

        internal IWorkspaceWindow IWorkspaceWindow { get { return mWorkspaceWindow; } }

        internal IRefreshView IRefreshView { get { return mWorkspaceWindow; } }

        internal IGluonWorkspaceStatusChangeListener IWorkspaceStatusChangeListener { get { return mWorkspaceWindow; } }

        internal ViewHost ViewHost { get { return mViewHost; } }

        internal CmConnection CmConnectionForTesting { get { return CmConnection.Get(); } }

        internal IShelvedChangesUpdater ShelvedChangesUpdater { get { return mShelvedChangesUpdater; } }

        internal RepositorySpec RepSpec { get { return mRepSpec; } }

        internal EmptyStateMessagePanel NotConnectedPanel { get { return mNotConnectedPanel; } }

        internal EmptyStateMessagePanel ErrorPanel { get { return mErrorPanel; } }

        internal OperationProgressPanel OperationProgressPanel
        {
            get { return mOperationProgressPanel; }
        }

        internal VisualElement SidebarPanel { get { return mSidebarPanel; } }

        internal VisualElement ViewContainer { get { return mViewContainer; } }

        internal VisualElement IMGUIViewsContainer { get { return mIMGUIViewsContainer; } }

        internal WindowStatusBar WindowStatusBar { get { return mWindowStatusBar; } }

        internal WelcomeView GetWelcomeView()
        {
            if (mWelcomeView != null)
                return mWelcomeView;

            mWelcomeView = new WelcomeView(
                this,
                this,
                PlasticGui.Plastic.API,
                PlasticGui.Plastic.WebRestAPI);

            return mWelcomeView;
        }

        internal PendingChangesSettings.IAutoRefreshView GetPendingChangesView()
        {
            return mViewSwitcher != null ? mViewSwitcher.PendingChangesTab : null;
        }

        internal void UpdateWindowIcon(Texture2D windowIcon)
        {
            if (titleContent.image == windowIcon)
                return;

            titleContent.image = windowIcon;
            Repaint();
        }

        internal void UpdateIncomingChangesNotification(
            UVCSNotificationStatus.IncomingChangesStatus status,
            string infoText,
            string actionText,
            string tooltipText,
            bool hasUpdateAction)
        {
            if (mIncomingChangesNotification == null)
                return;

            if (status == UVCSNotificationStatus.IncomingChangesStatus.None)
            {
                mIncomingChangesNotification.Hide();
                UpdateNotificationsArea();
                return;
            }

            mIncomingChangesNotification.Show(
                infoText, actionText, tooltipText, hasUpdateAction, status);
            UpdateNotificationsArea();
        }

        internal void RefreshWorkspaceUI()
        {
            ExecuteFullReload();
            Repaint();

            OnFocus();
        }

        internal void RefreshPendingChangesView(PendingChangesStatus pendingChangesStatus)
        {
            if (mViewSwitcher == null)
                return;

            mViewSwitcher.RefreshPendingChangesView(pendingChangesStatus);
        }

        internal void AutoRefreshIncomingChangesView()
        {
            if (mViewSwitcher == null)
                return;

            mViewSwitcher.AutoRefreshIncomingChangesView();
        }

        internal void ShowPendingChangesView()
        {
            if (mViewSwitcher == null)
                return;

            mViewSwitcher.ShowPendingChangesView();
        }

        internal void ShowIncomingChangesView()
        {
            if (mViewSwitcher == null)
                return;

            mViewSwitcher.ShowIncomingChangesView();
        }

        internal void InitializePlastic()
        {
            if (mForceToReOpen)
            {
                mForceToReOpen = false;
                return;
            }

            try
            {
                if (UnityConfigurationChecker.NeedsConfiguration() ||
                    TestingPreference.IsShowUVCSWelcomeViewEnabled())
                    return;

                mWkInfo = FindWorkspace.InfoForApplicationPath(
                    ApplicationDataPath.Get(), PlasticGui.Plastic.API);

                if (mWkInfo == null)
                    return;

                mUVCSPlugin.EnableForWorkspace(mWkInfo);

                // UVCSPlugin.EnableForWorkspace may trigger a workspace metadata
                // upgrade that modifies the repSpec. So, we need to calculate the repSpec
                // after calling it to ensure it is up-to-date.
                mRepSpec = PlasticGui.Plastic.API.GetRepositorySpec(mWkInfo);

                mIsGluonMode = PlasticGui.Plastic.API.IsGluonWorkspace(mWkInfo);

                mViewHost = new ViewHost();

                mViewHost.AddRefreshableView(
                    ViewType.BranchesListPopup,
                    UVCSToolbar.Controller);

                mWindowStatusBar = new WindowStatusBar();

                mTopbar = new Topbar.Topbar(
                    mWkInfo,
                    mRepSpec,
                    mIsGluonMode,
                    mShowDownloadPlasticExeWindow,
                    mProcessExecutor,
                    new InviteMembersOperations(),
                    new DefaultExternalUrlOpener());

                mViewSwitcher = new ViewSwitcher(
                    mRepSpec,
                    mWkInfo,
                    mViewHost,
                    mIsGluonMode,
                    mUVCSPlugin,
                    mUVCSPlugin.AssetStatusCache,
                    mSaveAssets,
                    mShowDownloadPlasticExeWindow,
                    mProcessExecutor,
                    mUVCSPlugin.WorkspaceOperationsMonitor,
                    mWindowStatusBar,
                    mUVCSPlugin,
                    mUVCSPlugin.NewChangesInWk,
                    mUVCSPlugin.PendingChangesUpdater,
                    mUVCSPlugin.DeveloperIncomingChangesUpdater,
                    mUVCSPlugin.GluonIncomingChangesUpdater,
                    mUVCSPlugin,
                    mUVCSPlugin.MergeRequestLoader);

                InitializeIncomingChanges(
                    mWkInfo, mUVCSPlugin, mViewSwitcher, mIsGluonMode);

                InitializeShelvedChanges(
                    mWkInfo,
                    mRepSpec,
                    mViewSwitcher,
                    mUVCSPlugin.AssetStatusCache,
                    mShowDownloadPlasticExeWindow,
                    mIsGluonMode);

                // Create a DelayedActionBySecondsRunner to make the auto-refresh changes delayed.
                // In this way, we cover the following scenario:
                // * When Unity Editor window is activated it writes some files to its Temp
                //   folder. This causes the fswatcher to process those events.
                // * We need to wait until the fswatcher finishes processing the events,
                //   otherwise the NewChangesInWk method will return TRUE because there
                //   are pending events to process, which causes an unwanted 'get pending
                //   changes' operation when there are no new changes.
                // * So, we need to delay the auto-refresh call in order
                //   to give the fswatcher enough time to process the events.
                mDelayedAutoRefreshChangesAction = new DelayedActionBySecondsRunner(
                    () =>
                    {
                        mViewSwitcher.AutoRefreshPendingChangesView();
                        mViewSwitcher.AutoRefreshIncomingChangesView();
                    },
                    UnityConstants.AUTO_REFRESH_CHANGES_DELAYED_INTERVAL);

                mWorkspaceWindow = new WorkspaceWindow(
                    mWkInfo,
                    mViewHost,
                    mViewSwitcher,
                    mTopbar,
                    mWindowStatusBar,
                    mUVCSPlugin.AssetStatusCache,
                    mViewSwitcher,
                    mUVCSPlugin.PendingChangesUpdater,
                    mUVCSPlugin.DeveloperIncomingChangesUpdater,
                    mUVCSPlugin.GluonIncomingChangesUpdater,
                    mShelvedChangesUpdater,
                    mUVCSPlugin);

                mViewSwitcher.SetWorkspaceWindow(mWorkspaceWindow);

                mNotificationsArea = new NotificationsArea(
                        mWorkspaceWindow,
                        mIncomingChangesNotification,
                    mShelvedChangesNotification);

                mTopbar.SetNotificationsArea(mNotificationsArea);

                mViewSwitcher.InitializeFromState(mViewSwitcherState);

                SetViewSwitcherViewContainer();

                SetTopbarContainer();

                SetWindowStatusBarContainer();

                mUVCSPlugin.WorkspaceOperationsMonitor.RegisterWindow(
                    mWorkspaceWindow,
                    mViewHost);

                UnityStyles.Initialize(Repaint);

                ProjectViewUVCSAssetMenu.BuildOperations(
                    mWkInfo,
                    PlasticGui.Plastic.API,
                    mViewHost,
                    mWorkspaceWindow,
                    mViewSwitcher,
                    mViewSwitcher,
                    mViewSwitcher,
                    mViewSwitcher,
                    mUVCSPlugin.AssetStatusCache,
                    mSaveAssets,
                    mShowDownloadPlasticExeWindow,
                    mProcessExecutor,
                    mUVCSPlugin.WorkspaceOperationsMonitor,
                    mUVCSPlugin.PendingChangesUpdater,
                    mUVCSPlugin.DeveloperIncomingChangesUpdater,
                    mUVCSPlugin.GluonIncomingChangesUpdater,
                    mShelvedChangesUpdater,
                    mIsGluonMode);

                HierarchyViewAssetMenu.BuildOperations(
                    mWkInfo,
                    PlasticGui.Plastic.API,
                    mViewHost,
                    mWorkspaceWindow,
                    mViewSwitcher,
                    mViewSwitcher,
                    mViewSwitcher,
                    mViewSwitcher,
                    mUVCSPlugin.AssetStatusCache,
                    mSaveAssets,
                    mShowDownloadPlasticExeWindow,
                    mProcessExecutor,
                    mUVCSPlugin.WorkspaceOperationsMonitor,
                    mUVCSPlugin.PendingChangesUpdater,
                    mUVCSPlugin.DeveloperIncomingChangesUpdater,
                    mUVCSPlugin.GluonIncomingChangesUpdater,
                    mShelvedChangesUpdater,
                    mIsGluonMode);

                DrawInspectorOperations.BuildOperations(
                    mWkInfo,
                    PlasticGui.Plastic.API,
                    mViewHost,
                    mWorkspaceWindow,
                    mViewSwitcher,
                    mViewSwitcher,
                    mViewSwitcher,
                    mViewSwitcher,
                    mUVCSPlugin.AssetStatusCache,
                    mSaveAssets,
                    mShowDownloadPlasticExeWindow,
                    mProcessExecutor,
                    mUVCSPlugin.WorkspaceOperationsMonitor,
                    mUVCSPlugin.PendingChangesUpdater,
                    mUVCSPlugin.DeveloperIncomingChangesUpdater,
                    mUVCSPlugin.GluonIncomingChangesUpdater,
                    mShelvedChangesUpdater,
                    mIsGluonMode);

                mLastUpdateTime = EditorApplication.timeSinceStartup;

                MergeInProgress.ShowIfNeeded(mWkInfo, mViewSwitcher);

                // Note: this need to be initialized regardless of the type of the UVCS Edition installed
                InitializeCloudSubscriptionData();
                InitializeCurrentUser(mRepSpec, mViewSwitcher);

                new DelayedActionByFramesRunner(
                        DelayedRecommendToEnableManualCheckout,
                        UnityConstants.RECOMMEND_MANUAL_CHECKOUT_DELAYED_FRAMES)
                    .Run();

                if (!EditionToken.IsCloudEdition())
                    return;

                InitializeNotificationBarUpdater(
                    mWkInfo, mWindowStatusBar.NotificationBar);
            }
            catch (Exception ex)
            {
                mException = ex;

                ExceptionsHandler.TrackAndHandleUnhandledException(
                    ex,
                    isTerminating: true,
                    () => GetEventCloudOrganization.FromWorkspace(mWkInfo));
            }
        }

        internal void ExecuteFullReload()
        {
            mException = null;

            ClosePlastic(this);

            InitializePlastic();
        }

        internal void SetExceptionForTesting(Exception ex)
        {
            mException = ex;
        }

        internal void OnApplicationActivated()
        {
            mLog.Debug("OnApplicationActivated");

            if (mException != null)
                return;

            if (UnityConfigurationChecker.NeedsConfiguration() ||
                TestingPreference.IsShowUVCSWelcomeViewEnabled())
                return;

            if (mWkInfo == null)
                return;

            mShelvedChangesUpdater.Start();
            mShelvedChangesUpdater.AutoUpdate();

            ((IWorkspaceWindow)mWorkspaceWindow).UpdateTitle();
        }

        internal void OnApplicationDeactivated()
        {
            mLog.Debug("OnApplicationDeactivated");

            if (mException != null)
                return;

            if (mWkInfo == null)
                return;

            mShelvedChangesUpdater.Stop();
        }

        internal static void SetCloudOrganizationOperationsForTesting(
            ICloudOrganizationOperations cloudOrganizationOperations)
        {
            mCloudOrganizationOperations = cloudOrganizationOperations;
        }

        void CheckShelvedChanges.IAutoRefreshApplyShelveView.IfVisible(WorkspaceInfo wkInfo)
        {
            if (mWkInfo == null || !mWkInfo.Equals(wkInfo))
                return;

            mViewSwitcher.AutoRefreshMergeView();
        }

        void CreateWorkspaceView.ICreateWorkspaceListener.OnWorkspaceCreated(
            WorkspaceInfo wkInfo, bool isGluonMode)
        {
            mWkInfo = wkInfo;
            mRepSpec = PlasticGui.Plastic.API.GetRepositorySpec(wkInfo);
            mIsGluonMode = isGluonMode;
            mWelcomeView.OnDisable();
            mWelcomeView = null;

            mUVCSPlugin.Enable();

            if (mIsGluonMode)
                ConfigurePartialWorkspace.AsFullyChecked(mWkInfo);

            InitializePlastic();
            Repaint();
        }

        void OnEnable()
        {
            // Note: This log entry is not visible if the window is opened automatically
            // at startup, since the log initialization is deferred for performance
            // reasons until UVCSPlugin.Enable() is called
            mLog.Debug("OnEnable");

            mAIAssistantSkillBanner = new AIAssistantSkillBanner();

            if (!UVCSPluginIsEnabledPreference.IsEnabled())
            {
                CloseWindowIfOpened.OnNextUpdate(this);
                return;
            }

            wantsMouseMove = true;

            if (mOperationProgressPanel != null)
                mOperationProgressPanel.OnEnable();

            if (mException != null)
                return;

            minSize = new Vector2(
                UnityConstants.UVCS_WINDOW_MIN_SIZE_WIDTH,
                UnityConstants.UVCS_WINDOW_MIN_SIZE_HEIGHT);

            mUVCSPlugin = UVCSPlugin.Instance;
            mUVCSPlugin.SetUVCSWindow(this);

            titleContent = EditorGUIUtility.TrTextContent(UnityConstants.UVCS_WINDOW_TITLE);
            UpdateWindowIcon(mUVCSPlugin.GetPluginStatusIcon());

            if (mWelcomeView != null)
                mWelcomeView.OnEnable();

            if (!mUVCSPlugin.ConnectionMonitor.IsConnected)
                return;

            mUVCSPlugin.Enable();

            InitializePlastic();

            mAIAssistantSkillBanner.Refresh();
        }

        void OnDisable()
        {
            mLog.Debug("OnDisable");

            // We need to disable MonoFSWatcher because otherwise it hangs
            // when you move the window between monitors with different scale
            UVCSPlugin.DisableMonoFsWatcherIfNeeded();

            if (mOperationProgressPanel != null)
                mOperationProgressPanel.OnDisable();

            if (mException != null)
                return;

            if (mWelcomeView != null)
                mWelcomeView.OnDisable();

            if (mUVCSPlugin == null)
                return;

            ClosePlastic(this);
        }

        void OnDestroy()
        {
            mLog.Debug("OnDestroy");

            if (Application.isBatchMode)
                return;

            if (mException != null)
                return;

            if (mWkInfo == null)
                return;

            if (!mUVCSPlugin.HasRunningOperation())
                return;

            bool bCloseWindow = GuiMessage.ShowQuestion(
                PlasticLocalization.GetString(PlasticLocalization.Name.OperationRunning),
                PlasticLocalization.GetString(PlasticLocalization.Name.ConfirmClosingRunningOperation),
                PlasticLocalization.GetString(PlasticLocalization.Name.YesButton));

            if (bCloseWindow)
                return;

            mLog.Debug(
                "Show window again because the user doesn't want " +
                "to quit it due to there is an operation running");

            mForceToReOpen = true;

            ReOpenWindow(this);
        }

        void OnFocus()
        {
            mLog.Debug("OnFocus");

            if (mAIAssistantSkillBanner != null)
            mAIAssistantSkillBanner.Refresh();

            if (mException != null)
                return;

            if (mWkInfo == null)
                return;

            if (!mUVCSPlugin.ConnectionMonitor.IsConnected)
                return;

            // We don't want to auto-refresh the views when the window
            // is focused due to a right mouse button click because
            // if there is no internet connection a dialog appears and
            // it prevents being able to open the context menu in order
            // to close the UVCS window
            if (Mouse.IsRightMouseButtonPressed(Event.current))
                return;

            if (mDelayedAutoRefreshChangesAction == null)
                return;

            if (!mUVCSPlugin.HasRunningOperation())
                mDelayedAutoRefreshChangesAction.Run();
        }

        void CreateGUI()
        {
            if (mUVCSPlugin == null)
                return;

            mNotConnectedPanel = BuildNotConnectedPanel();

            mErrorPanel = BuildErrorPanel();

            mWorkspacePanel = BuildWorkspacePanel();

            mContent = new VisualElement();
            mContent.style.flexGrow = 1;
            rootVisualElement.Add(mContent);

            SetViewSwitcherViewContainer();

            SetTopbarContainer();

            SetWindowStatusBarContainer();

            UpdateContent();

            mContent.schedule
                .Execute(UpdateContent)
                .Every(UnityConstants.UVCS_WINDOW_CONTENT_UPDATE_INTERVAL_MS);
        }

        void Update()
        {
            if (mException != null)
                return;

            if (mWkInfo == null)
                return;

            try
            {
                double currentUpdateTime = EditorApplication.timeSinceStartup;
                double elapsedSeconds = currentUpdateTime - mLastUpdateTime;

                mViewSwitcher.Update();
                mWorkspaceWindow.OnParentUpdated(elapsedSeconds);

                mLastUpdateTime = currentUpdateTime;
            }
            catch (Exception ex)
            {
                HandleUnexpectedException(ex);
            }
        }

        void DoGUI(Action guiAction)
        {
            if (mException != null)
                return;

            try
            {
                guiAction();
            }
            catch (Exception ex)
            {
                if (CheckUnityException.IsExitGUIException(ex))
                    throw;

                GUI.enabled = true;

                if (CheckUnityException.IsIMGUIPaintException(ex))
                {
                    ExceptionsHandler.LogException("UVCSWindow", ex);
                    return;
                }

                HandleUnexpectedException(ex);
            }
        }

        EmptyStateMessagePanel BuildNotConnectedPanel()
        {
            EmptyStateMessagePanel result = new EmptyStateMessagePanel();
            result.UpdateContentWithIcon(
                Images.GetInfoDialogIcon(),
                PlasticLocalization.Name.NotConnectedTryingToReconnect.GetString());
            result.SetPrimaryAction(
                PlasticLocalization.Name.TryNowButton.GetString(),
                mUVCSPlugin.ConnectionMonitor.CheckConnection);
            return result;
        }

        void HandleUnexpectedException(Exception ex)
        {
            mException = ex;

            if (mContent != null)
                mContent.schedule.Execute(UpdateContent);

            ExceptionsHandler.TrackAndHandleUnhandledException(
                ex,
                isTerminating: true,
                () => GetEventCloudOrganization.FromWorkspace(mWkInfo));
        }

        EmptyStateMessagePanel BuildErrorPanel()
        {
            EmptyStateMessagePanel result = new EmptyStateMessagePanel();
            result.UpdateContentWithIcon(
                Images.GetErrorDialogIcon(),
                PlasticLocalization.Name.UnexpectedError.GetString());
            result.SetPrimaryAction(
                PlasticLocalization.Name.ReloadButton.GetString(),
                ExecuteFullReload);
            return result;
        }

        VisualElement BuildWorkspacePanel()
        {
            mTopbarContainer = new VisualElement();
            mTopbarContainer.style.flexShrink = 0;

            mSidebarPanel = new VisualElement();
            mSidebarPanel.style.flexShrink = 0;

            mViewContainer = new VisualElement();
            mViewContainer.style.flexGrow = 1;

            mIMGUIViewsContainer = new IMGUIContainer(
                () => DoGUI(() => mViewSwitcher.SelectedViewGUI()));
            mIMGUIViewsContainer.style.flexGrow = 1;

            VisualElement contentRow = EntriesPacker.CreateHPanel(mSidebarPanel, mViewContainer);
            contentRow.style.flexGrow = 1;

            mOperationProgressPanel = new OperationProgressPanel(
                () => mWorkspaceWindow.CancelCurrentOperation());

            mStatusBarContainer = new VisualElement();
            mStatusBarContainer.style.flexShrink = 0;

            VisualElement result = EntriesPacker.CreateVPanel(
                mTopbarContainer,
                mAIAssistantSkillBanner.Root,
                contentRow,
                mOperationProgressPanel,
                mStatusBarContainer);
            result.style.flexGrow = 1;

            return result;
        }

        void SetViewSwitcherViewContainer()
        {
            if (mViewSwitcher == null || mViewContainer == null)
                return;

            mViewSwitcher.SetViewContainer(
                mSidebarPanel, mViewContainer, mIMGUIViewsContainer);
        }

        void SetTopbarContainer()
        {
            if (mTopbar == null || mTopbarContainer == null)
                return;

            mTopbarContainer.ReplaceView(mTopbar);
        }

        void UpdateNotificationsArea()
        {
            if (mNotificationsArea == null)
                return;

            mNotificationsArea.Refresh();
        }

        void SetWindowStatusBarContainer()
        {
            if (mWindowStatusBar == null || mStatusBarContainer == null)
                return;

            mStatusBarContainer.ReplaceView(mWindowStatusBar);
        }

        void UpdateContent()
        {
            try
            {
                VisualElement panelToShow = GetPanelToShow();

                mContent.ReplaceView(panelToShow);

                if (panelToShow == mNotConnectedPanel)
                {
                    mNotConnectedPanel.PrimaryActionButton.SetEnabled(
                        !mUVCSPlugin.ConnectionMonitor.IsTryingReconnection);
                    return;
                }

                if (mWelcomeView != null && panelToShow == mWelcomeView.Root)
                {
                    mWelcomeView.Update(ClientNeedsConfiguration());
                    return;
                }

                if (panelToShow != mWorkspacePanel)
                    return;

                mOperationProgressPanel.Update(
                    mWorkspaceWindow.IsOperationInProgress(), mWorkspaceWindow.Progress);
                mTopbar.UpdatePackageVersion(PackageInfo.Data);
            }
            catch (Exception ex)
            {
                if (mException != null)
                    return;

                HandleUnexpectedException(ex);
            }
        }

        VisualElement GetPanelToShow()
        {
            if (!mUVCSPlugin.ConnectionMonitor.IsConnected)
                return mNotConnectedPanel;

            if (mException != null)
                return mErrorPanel;

            if (!NeedsToDisplayWelcomeView(ClientNeedsConfiguration(), mWkInfo))
                return mWorkspacePanel;

            WelcomeView welcomeView = GetWelcomeView();

            if (welcomeView.IsCreateWorkspaceButtonClicked &&
                !HubCreateWorkspace.IsOperationInProgress)
                return welcomeView.GetCreateWorkspaceView().Root;

            return welcomeView.Root;
        }

        void InitializeCloudSubscriptionData()
        {
            if (mRepSpec == null)
                return;

            string server = mRepSpec.Server;

            if (!PlasticGui.Plastic.API.IsCloud(server))
                return;

            bool isUnityOrganization = mCloudOrganizationOperations.IsUnityOrganization(server);

            mTopbar.UpdateOrganization(true, isUnityOrganization, false);

            string organizationName = ServerOrganizationParser.GetOrganizationFromServer(server);

            SubscriptionDetailsResponse subscriptionDetails = null;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(50);
            waiter.Execute(
                /*threadOperationDelegate*/
                delegate
                {
                    subscriptionDetails = mCloudOrganizationOperations.GetSubscriptionDetails(
                        server, organizationName);
                },
                /*afterOperationDelegate*/
                delegate
                {
                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.LogException(
                            "GetSubscriptionDetails", waiter.Exception);
                        return;
                    }

                    if (subscriptionDetails == null)
                    {
                        mLog.DebugFormat(
                            "Error getting Subscription details for organization {0}",
                            organizationName);
                        return;
                    }

                    mTopbar.UpdateOrganization(
                        true,
                        isUnityOrganization,
                        subscriptionDetails.OrderSource == UGO_ORDER_SOURCE);
                });
        }

        void InitializeIncomingChanges(
            WorkspaceInfo wkInfo,
            UVCSPlugin uvcsPlugin,
            ViewSwitcher viewSwitcher,
            bool bIsGluonMode)
        {
            mIncomingChangesNotification = bIsGluonMode ?
                new Gluon.IncomingChangesNotification(wkInfo, viewSwitcher) :
                new IncomingChangesNotification(
                    () => ShowIncomingChanges.FromNotificationBar(wkInfo, viewSwitcher));
        }

        void InitializeShelvedChanges(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            ViewSwitcher viewSwitcher,
            IAssetStatusCache assetStatusCache,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            bool bIsGluonMode)
        {
            // InitializePlastic can run again on an initialized window (RefreshWorkspaceUI,
            // SSOCredentialsDialog), so stop the previous updater's timer before replacing it
            DisposeShelvedChanges(this);

            mShelvedChangesNotification = bIsGluonMode ?
                new GluonShelvedChangesNotification(
                    wkInfo,
                    repSpec,
                    viewSwitcher,
                    assetStatusCache,
                    showDownloadPlasticExeWindow,
                    UpdateNotificationsArea) :
                new ShelvedChangesNotification(
                    wkInfo,
                    repSpec,
                    viewSwitcher,
                    viewSwitcher,
                    UpdateNotificationsArea);

            mShelvedChangesUpdater = new ShelvedChangesUpdater(
                wkInfo,
                new UnityPlasticTimerBuilder(),
                this,
                new CalculateShelvedChanges(new BaseCommandsImpl()),
                mShelvedChangesNotification);

            viewSwitcher.SetShelvedChanges(mShelvedChangesUpdater, mShelvedChangesNotification);
            mShelvedChangesNotification.SetShelvedChangesUpdater(mShelvedChangesUpdater);

            mShelvedChangesUpdater.Start();
        }

        void InitializeNotificationBarUpdater(
            WorkspaceInfo wkInfo,
            INotificationBar notificationBar)
        {
            DisposeNotificationBarUpdater(this);

            mNotificationBarUpdater = new NotificationBarUpdater(
                notificationBar,
                PlasticGui.Plastic.WebRestAPI,
                new UnityPlasticTimerBuilder(),
                new NotificationBarUpdater.NotificationBarConfig(),
                BuildEventModel.CurrentApplicationString,
                PackageInfo.Data.Version,
                BuildEvent.CurrentPlatform.ToString());
            mNotificationBarUpdater.Start();
            mNotificationBarUpdater.SetWorkspace(wkInfo);
        }

        void DelayedRecommendToEnableManualCheckout()
        {
            RecommendToEnableManualCheckout.IfHasLockRulesFor(mRepSpec);
        }

        static void InitializeCurrentUser(RepositorySpec repSpec, ViewSwitcher viewSwitcher)
        {
            ResolvedUser currentUser = null;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter();
            waiter.Execute(
                /*threadOperationDelegate*/ delegate
                {
                    currentUser = PlasticGui.Plastic.API.GetCurrentUser(repSpec.Server);
                },
                /*afterOperationDelegate*/ delegate
                {
                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.LogException("GetCurrentUser", waiter.Exception);
                        return;
                    }

                    viewSwitcher.SetCurrentUser(currentUser);
                });
        }

        static void DisposeShelvedChanges(UVCSWindow window)
        {
            if (window.mShelvedChangesUpdater == null)
                return;

            window.mShelvedChangesUpdater.Dispose();
            window.mShelvedChangesUpdater = null;
        }

        static void DisposeNotificationBarUpdater(UVCSWindow window)
        {
            if (window.mNotificationBarUpdater == null)
                return;

            window.mNotificationBarUpdater.Dispose();
            window.mNotificationBarUpdater = null;
        }

        static void InitializePlasticOnForceToReOpen(UVCSWindow window)
        {
            if (window.mWkInfo == null)
                return;

            window.mViewSwitcher.OnEnable();

            window.mTopbar.OnEnable();

            window.mWindowStatusBar.OnEnable();

            window.InitializeIncomingChanges(
                window.mWkInfo,
                window.mUVCSPlugin,
                window.mViewSwitcher,
                window.mIsGluonMode);
            window.InitializeShelvedChanges(
                window.mWkInfo,
                window.mRepSpec,
                window.mViewSwitcher,
                window.mUVCSPlugin.AssetStatusCache,
                window.mShowDownloadPlasticExeWindow,
                window.mIsGluonMode);

            window.mNotificationsArea = new NotificationsArea(
                    window.mWorkspaceWindow,
                    window.mIncomingChangesNotification,
                window.mShelvedChangesNotification);

            window.mTopbar.SetNotificationsArea(window.mNotificationsArea);

            window.mUVCSPlugin.WorkspaceOperationsMonitor.RegisterWindow(
                window.mWorkspaceWindow,
                window.mViewHost);

            if (!EditionToken.IsCloudEdition())
                return;

            window.InitializeNotificationBarUpdater(
                window.mWkInfo,
                window.mWindowStatusBar.NotificationBar);
        }

        static void ClosePlastic(UVCSWindow window)
        {
            if (window.mViewSwitcher != null)
                window.mViewSwitcher.OnDisable();

            if (window.mTopbar != null)
                window.mTopbar.OnDisable();

            if (window.mWindowStatusBar != null)
                window.mWindowStatusBar.OnDisable();

            if (window.mUVCSPlugin.WorkspaceOperationsMonitor != null)
                window.mUVCSPlugin.WorkspaceOperationsMonitor.UnRegisterWindow();

            DisposeShelvedChanges(window);

            DisposeNotificationBarUpdater(window);
        }

        static void ReOpenWindow(UVCSWindow closedWindow)
        {
            EditorWindow dockWindow = FindEditorWindow.ToDock<UVCSWindow>();

            UVCSWindow newWindow = InstantiateFrom(closedWindow);

            InitializePlasticOnForceToReOpen(newWindow);

            DockEditorWindow.To(dockWindow, newWindow);

            newWindow.Show();
            newWindow.Focus();
        }

        static bool ClientNeedsConfiguration()
        {
            return UnityConfigurationChecker.NeedsConfiguration() ||
                TestingPreference.IsShowUVCSWelcomeViewEnabled();
        }

        static bool NeedsToDisplayWelcomeView(
            bool clientNeedsConfiguration,
            WorkspaceInfo wkInfo)
        {
            if (clientNeedsConfiguration)
                return true;

            if (wkInfo == null)
                return true;

            return false;
        }

        static UVCSWindow InstantiateFrom(UVCSWindow window)
        {
            UVCSWindow result = Instantiate(window);
            result.mIsGluonMode = window.mIsGluonMode;
            result.mLastUpdateTime = window.mLastUpdateTime;
            result.mWkInfo = window.mWkInfo;
            result.mRepSpec = window.mRepSpec;
            result.mViewSwitcherState = window.mViewSwitcherState;
            result.mException = window.mException;
            result.mUVCSPlugin = window.mUVCSPlugin;
            result.mWelcomeView = window.mWelcomeView;
            result.mViewHost = window.mViewHost;
            result.mViewSwitcher = window.mViewSwitcher;
            result.mWorkspaceWindow = window.mWorkspaceWindow;
            result.mWindowStatusBar = window.mWindowStatusBar;
            result.mTopbar = window.mTopbar;
            result.mIncomingChangesNotification = window.mIncomingChangesNotification;
            result.mShelvedChangesNotification = window.mShelvedChangesNotification;
            result.mShelvedChangesUpdater = window.mShelvedChangesUpdater;
            result.mNotificationBarUpdater = window.mNotificationBarUpdater;
            result.mDelayedAutoRefreshChangesAction = window.mDelayedAutoRefreshChangesAction;
            return result;
        }

        [SerializeField]
        bool mForceToReOpen;
        bool mIsGluonMode;
        double mLastUpdateTime = 0f;
        [NonSerialized]
        WorkspaceInfo mWkInfo;
        RepositorySpec mRepSpec;
        SerializableViewSwitcherState mViewSwitcherState = new SerializableViewSwitcherState();
        Exception mException;
        NotificationBarUpdater mNotificationBarUpdater;
        ShelvedChangesUpdater mShelvedChangesUpdater;
        NotificationsArea.IShelvedChangesNotification mShelvedChangesNotification;
        NotificationsArea.IIncomingChangesNotification mIncomingChangesNotification;
        NotificationsArea mNotificationsArea;
        WindowStatusBar mWindowStatusBar;
        Topbar.Topbar mTopbar;
        AIAssistantSkillBanner mAIAssistantSkillBanner;
        ViewSwitcher mViewSwitcher;
        WorkspaceWindow mWorkspaceWindow;
        DelayedActionBySecondsRunner mDelayedAutoRefreshChangesAction;
        ViewHost mViewHost;
        WelcomeView mWelcomeView;
        UVCSPlugin mUVCSPlugin;

        VisualElement mContent;
        EmptyStateMessagePanel mNotConnectedPanel;
        EmptyStateMessagePanel mErrorPanel;
        VisualElement mWorkspacePanel;
        VisualElement mTopbarContainer;
        VisualElement mSidebarPanel;
        OperationProgressPanel mOperationProgressPanel;
        VisualElement mViewContainer;
        IMGUIContainer mIMGUIViewsContainer;
        VisualElement mStatusBarContainer;

        ISaveAssets mSaveAssets = new SaveAssets();
        LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow =
            new LaunchTool.ShowDownloadPlasticExeWindow();
        LaunchTool.IProcessExecutor mProcessExecutor =
            new LaunchTool.ProcessExecutor();

        const string UGO_ORDER_SOURCE = "UGO";

        static ICloudOrganizationOperations mCloudOrganizationOperations =
            new CloudOrganizationOperations();

        static readonly ILog mLog = PlasticApp.GetLogger("UVCSWindow");
    }
}
