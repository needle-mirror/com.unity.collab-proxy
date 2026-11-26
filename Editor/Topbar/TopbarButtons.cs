using System;

using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.Client.Common.Threading;
using Codice.CM.Common;
using Codice.LogWrapper;
using PlasticGui;
using Unity.PlasticSCM.Editor.AssetUtils.Processor;
using Unity.PlasticSCM.Editor.Configuration.CloudEdition.Welcome;
using Unity.PlasticSCM.Editor.Settings;
using Unity.PlasticSCM.Editor.Tool;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.WebApi;

namespace Unity.PlasticSCM.Editor.Topbar
{
    internal class TopbarButtons : VisualElement
    {
        internal ToolbarButton ConfigureButton { get { return mConfigureButton; } }
        internal ToolbarButton BranchExplorerButton { get { return mBranchExplorerButton; } }
        internal ToolbarButton InviteMembersButton { get { return mInviteMembersButton; } }
        internal ToolbarButton UpgradePlanButton { get { return mUpgradePlanButton; } }
        internal ToolbarButton SettingsButton { get { return mSettingsButton; } }
        internal Image SettingsIcon { get { return mSettingsIcon; } }

        internal TopbarButtons(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            bool isGluonMode,
            LaunchTool.IShowDownloadPlasticExeWindow showDownloadPlasticExeWindow,
            LaunchTool.IProcessExecutor processExecutor,
            IInviteMembersOperations inviteMembersOperations,
            IExternalUrlOpener externalUrlOpener)
        {
            mWkInfo = wkInfo;
            mRepSpec = repSpec;
            mIsGluonMode = isGluonMode;
            mShowDownloadPlasticExeWindow = showDownloadPlasticExeWindow;
            mProcessExecutor = processExecutor;
            mInviteMembersOperations = inviteMembersOperations;
            mExternalUrlOpener = externalUrlOpener;

            CreateGUI();

            RegisterSettingsButtonEvents();

            UpdateOrganization(false, false, false);
            UpdatePackageVersion(PackageInfo.VersionData.Default);
        }

        internal void OnEnable()
        {
            RegisterSettingsButtonEvents();
        }

        internal void OnDisable()
        {
            UnRegisterSettingsButtonEvents();
        }

        internal void UpdateOrganization(
            bool isCloudOrganization,
            bool isUnityOrganization,
            bool isUGOSubscription)
        {
            mIsCloudOrganization = isCloudOrganization;
            mIsUnityOrganization = isUnityOrganization;

            mInviteMembersButton.tooltip = isUnityOrganization ?
                PlasticLocalization.Name.InviteMembersToProject.GetString() :
                PlasticLocalization.Name.InviteMembersToOrganization.GetString();
            mInviteMembersButton.SetVisible(isCloudOrganization);

            mUpgradePlanButton.SetVisible(isCloudOrganization && isUGOSubscription);
        }

        internal void UpdatePackageVersion(PackageInfo.VersionData versionData)
        {
            mVersionData = versionData;

            string tooltip = GetSettingsTooltip(versionData);

            if (mSettingsButton.tooltip == tooltip)
                return;

            mSettingsIcon.image = versionData.IsLatestVersion() ?
                Images.GetSettingsIcon() :
                Images.GetPackageUpdateAvailableIcon();
            mSettingsButton.tooltip = tooltip;
        }

        void RegisterSettingsButtonEvents()
        {
            mSettingsButton.RegisterCallback<ClickEvent>(SettingsButton_Click);
            mSettingsButton.RegisterCallback<ContextualMenuPopulateEvent>(
                SettingsButton_ContextualMenuPopulate);
        }

        void UnRegisterSettingsButtonEvents()
        {
            mSettingsButton.UnregisterCallback<ClickEvent>(SettingsButton_Click);
            mSettingsButton.UnregisterCallback<ContextualMenuPopulateEvent>(
                SettingsButton_ContextualMenuPopulate);
        }

        void ConfigureButton_Clicked()
        {
            LaunchTool.OpenWorkspaceConfiguration(
                mShowDownloadPlasticExeWindow, mProcessExecutor, mWkInfo, mIsGluonMode);
        }

        void BranchExplorerButton_Clicked()
        {
            ShowWindow.BranchExplorer();
        }

        void InviteMembersButton_Clicked()
        {
            string organizationName = ServerOrganizationParser.GetOrganizationFromServer(
                mRepSpec.Server);

            CurrentUserAdminCheckResponse response = null;

            IThreadWaiter waiter = ThreadWaiter.GetWaiter(50);
            waiter.Execute(
                /*threadOperationDelegate*/
                delegate
                {
                    response = mInviteMembersOperations.IsUserAdmin(
                        mRepSpec.Server, organizationName);
                },
                /*afterOperationDelegate*/
                delegate
                {
                    if (waiter.Exception != null)
                    {
                        ExceptionsHandler.LogException("IsUserAdmin", waiter.Exception);

                        mInviteMembersOperations.OpenUnityDashboardInviteUsersUrl(mRepSpec);
                        return;
                    }

                    if (response == null)
                    {
                        mLog.DebugFormat(
                            "Error checking if the user is the organization admin for {0}",
                            organizationName);

                        mInviteMembersOperations.OpenUnityDashboardInviteUsersUrl(mRepSpec);
                        return;
                    }

                    if (response.Error != null)
                    {
                        mLog.DebugFormat(
                            "Error checking if the user is the organization admin: {0}",
                            string.Format("Unable to get IsUserAdminResponse: {0} [code {1}]",
                                response.Error.Message,
                                response.Error.ErrorCode));

                        mInviteMembersOperations.OpenUnityDashboardInviteUsersUrl(mRepSpec);
                        return;
                    }

                    if (!response.IsCurrentUserAdmin)
                    {
                        GuiMessage.ShowInformation(
                            PlasticLocalization.Name.InviteMembersTitle.GetString(),
                            PlasticLocalization.Name.InviteMembersToOrganizationNotAdminError
                                .GetString());
                        return;
                    }

                    if (mIsUnityOrganization &&
                        mInviteMembersOperations.TryShowInviteMembersDialog(mRepSpec))
                        return;

                    mInviteMembersOperations.OpenUnityDashboardInviteUsersUrl(mRepSpec);
                });
        }

        void UpgradePlanButton_Clicked()
        {
            mExternalUrlOpener.Open(UnityUrl.DevOps.GetSignUp());
        }

        void SettingsButton_Click(ClickEvent evt)
        {
            mSettingsButton.panel?.contextualMenuManager?.DisplayMenu(evt, mSettingsButton);
        }

        void SettingsButton_ContextualMenuPopulate(ContextualMenuPopulateEvent evt)
        {
            PopulateSettingsMenu(evt.menu);
        }

        void PopulateSettingsMenu(DropdownMenu menu)
        {
            menu.AppendAction(
                mIsGluonMode ?
                    PlasticLocalization.Name.OpenInGluon.GetString() :
                    PlasticLocalization.Name.OpenInDesktopApp.GetString(),
                action => LaunchTool.OpenGUIForMode(
                    mShowDownloadPlasticExeWindow,
                    mProcessExecutor,
                    mWkInfo,
                    mIsGluonMode));

            if (mIsCloudOrganization)
            {
                menu.AppendAction(
                    PlasticLocalization.Name.OpenInUnityCloud.GetString(),
                    action => OpenUnityCloudRepository.Run(mWkInfo));
            }

            menu.AppendSeparator();

            menu.AppendAction(
                PlasticLocalization.Name.Settings.GetString(),
                action => OpenUVCSProjectSettings.ByDefault());

            menu.AppendAction(
                UVCSAssetModificationProcessor.IsManualCheckoutEnabled ?
                    PlasticLocalization.Name.DisableManualCheckout.GetString() :
                    PlasticLocalization.Name.EnableManualCheckout.GetString(),
                action => UVCSAssetModificationProcessor.ToggleManualCheckoutPreference(mRepSpec));

            menu.AppendSeparator();

            PackageInfo.VersionData versionData = mVersionData;

            if (versionData.IsLatestVersion())
            {
                menu.AppendAction(
                    PlasticLocalization.Name.UnityVersionControlPackageIsUpToDate.GetString(),
                    action => { },
                    DropdownMenuAction.AlwaysDisabled);
            }
            else
            {
                menu.AppendAction(
                    PlasticLocalization.Name.UnityUpdateVersionControlPackage.GetString(),
                    action => LaunchPackageManager.AddByName(
                        PackageInfo.NAME, versionData.LatestVersion));
            }

            menu.AppendAction(
                PlasticLocalization.Name.MainSidebarAboutItem.GetString(),
                action => LaunchPackageManager.Open(PackageInfo.NAME));
        }

        void CreateGUI()
        {
            style.flexDirection = FlexDirection.Row;
            style.flexShrink = 0;

            if (mIsGluonMode)
            {
                mConfigureButton = ControlBuilder.Toolbar.CreateButton(
                    PlasticLocalization.Name.Configure.GetString(),
                    ConfigureButton_Clicked);
                Add(mConfigureButton);
            }
            else
            {
                mBranchExplorerButton = CreateIconButton(
                    Images.GetBranchExplorerIcon(),
                    PlasticLocalization.Name.BranchExplorerMenu.GetString(),
                    BranchExplorerButton_Clicked);
                Add(mBranchExplorerButton);
            }

            mInviteMembersButton = CreateIconButton(
                Images.GetInviteUsersIcon(),
                string.Empty,
                InviteMembersButton_Clicked);
            Add(mInviteMembersButton);

            mUpgradePlanButton = ControlBuilder.Toolbar.CreateButton(
                PlasticLocalization.Name.UpgradePlan.GetString(),
                UpgradePlanButton_Clicked);
            Add(mUpgradePlanButton);

            mSettingsButton = CreateIconButton(null, string.Empty, null);
            mSettingsIcon = mSettingsButton.Q<Image>();
            Add(mSettingsButton);
        }

        static ToolbarButton CreateIconButton(
            Texture icon,
            string tooltip,
            Action onClick)
        {
            ToolbarButton result = ControlBuilder.Toolbar.CreateImageButton(
                icon, tooltip, onClick);
            result.style.width = UnityConstants.TOOLBAR_ICON_BUTTON_WIDTH +
                TOOLBAR_BUTTON_BORDER_OVERLAP;
            return result;
        }

        static string GetSettingsTooltip(PackageInfo.VersionData versionData)
        {
            if (versionData.IsLatestVersion())
            {
                return PlasticLocalization.Name.UnityVersionControlPackageIsUpToDateTooltip
                    .GetString(versionData.Version);
            }

            return PlasticLocalization.Name.UnityUpdateVersionControlPackageTooltip
                .GetString(versionData.Version, versionData.LatestVersion);
        }

        bool mIsCloudOrganization;
        bool mIsUnityOrganization;
        PackageInfo.VersionData mVersionData;

        ToolbarButton mConfigureButton;
        ToolbarButton mBranchExplorerButton;
        ToolbarButton mInviteMembersButton;
        ToolbarButton mUpgradePlanButton;
        ToolbarButton mSettingsButton;
        Image mSettingsIcon;

        readonly IExternalUrlOpener mExternalUrlOpener;
        readonly IInviteMembersOperations mInviteMembersOperations;
        readonly LaunchTool.IProcessExecutor mProcessExecutor;
        readonly LaunchTool.IShowDownloadPlasticExeWindow mShowDownloadPlasticExeWindow;
        readonly bool mIsGluonMode;
        readonly RepositorySpec mRepSpec;
        readonly WorkspaceInfo mWkInfo;

        const int TOOLBAR_BUTTON_BORDER_OVERLAP = 1;

        static readonly ILog mLog = PlasticApp.GetLogger("Topbar");
    }
}
