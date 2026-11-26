using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.BaseCommands;
using Codice.Client.Common;
using Codice.Client.Common.WebApi;
using PlasticGui;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.Configuration.CloudEdition.Welcome;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Progress;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.CreateWorkspace;

using HubCreateWorkspace = Unity.PlasticSCM.Editor.Hub.Operations.CreateWorkspace;

namespace Unity.PlasticSCM.Editor.Views.Welcome
{
    internal class WelcomeView : AutoLogin.IWelcomeView
    {
        internal interface IConfigurationWindows
        {
            bool RunAutoLogin(AutoLogin.IWelcomeView welcomeView);

            void ShowCloudEditionWelcomeWindow(
                IPlasticWebRestApi restApi,
                AutoLogin.IWelcomeView welcomeView);

            void ShowTeamEditionConfigurationWindow(
                IPlasticWebRestApi restApi,
                AutoLogin.IWelcomeView welcomeView);
        }

        AutoLogin.State AutoLogin.IWelcomeView.AutoLoginState
        {
            get { return mAutoLoginState; }
            set { mAutoLoginState = value; }
        }

        internal bool IsCreateWorkspaceButtonClicked
        {
            get { return mIsCreateWorkspaceButtonClicked; }
        }

        internal VisualElement Root { get { return mRoot; } }
        internal VisualElement ContentArea { get { return mContentArea; } }
        internal Label TitleLabel { get { return mTitleLabel; } }
        internal Image Step1Icon { get { return mStep1Icon; } }
        internal Label Step1Label { get { return mStep1Label; } }
        internal Label Step2Label { get { return mStep2Label; } }
        internal Button LoginButton { get { return mLoginButton; } }
        internal Button CreateWorkspaceButton { get { return mCreateWorkspaceButton; } }
        internal VisualElement EnterpriseArea { get { return mEnterpriseArea; } }
        internal Button EnterpriseLink { get { return mEnterpriseLink; } }
        internal NotificationPanel NotificationPanel { get { return mNotificationPanel; } }
        internal ViewProgressOverlay ProgressOverlay { get { return mProgressOverlay; } }
        internal ProgressControlsForViews ProgressControls { get { return mConfigureProgress; } }

        internal WelcomeView(
            UVCSWindow parentWindow,
            CreateWorkspaceView.ICreateWorkspaceListener createWorkspaceListener,
            IPlasticAPI plasticApi,
            IPlasticWebRestApi plasticWebRestApi)
        {
            mParentWindow = parentWindow;
            mCreateWorkspaceListener = createWorkspaceListener;
            mPlasticApi = plasticApi;
            mPlasticWebRestApi = plasticWebRestApi;
            mConfigurationWindows = new LaunchConfigurationWindows();

            mConfigureProgress = new ProgressControlsForViews();

            BuildComponents();
        }

        internal void SetConfigurationWindowsForTesting(IConfigurationWindows configurationWindows)
        {
            mConfigurationWindows = configurationWindows;
        }

        internal void OnEnable()
        {
            if (mCreateWorkspaceView != null)
                mCreateWorkspaceView.OnEnable();
        }

        internal void OnDisable()
        {
            if (mCreateWorkspaceView != null)
                mCreateWorkspaceView.OnDisable();
        }

        internal void Update(bool bClientNeedsConfiguration)
        {
            if (bClientNeedsConfiguration && mAutoLoginState == AutoLogin.State.Off)
                mAutoLoginState = AutoLogin.State.Started;

            bool bIsHubOperationInProgress = HubCreateWorkspace.IsOperationInProgress;

            mContentArea.SetVisible(!bIsHubOperationInProgress);
            mProgressOverlay.Update(bIsHubOperationInProgress, mHubProgressData);

            if (bIsHubOperationInProgress)
                return;

            ProgressControlsForViews.Data progressData = mConfigureProgress.ProgressData;

            bool bIsStep1Completed =
                !bClientNeedsConfiguration &&
                !progressData.IsOperationRunning;

            UpdateLoginOrSignUpStep(
                mStep1Icon,
                mStep1Label,
                bIsStep1Completed,
                progressData.IsOperationRunning);

            mLoginButton.SetVisible(!bIsStep1Completed);
            mEnterpriseArea.SetVisible(!bIsStep1Completed);
            mCreateWorkspaceButton.SetVisible(bIsStep1Completed);

            bool bAreConfigurationControlsEnabled =
                !(progressData.IsOperationRunning || IsAutoLoginRunning(mAutoLoginState));

            mLoginButton.SetEnabled(bAreConfigurationControlsEnabled);
            mEnterpriseLink.SetEnabled(bAreConfigurationControlsEnabled);

            mNotificationPanel.Update(progressData);
        }

        internal CreateWorkspaceView GetCreateWorkspaceView()
        {
            if (mCreateWorkspaceView != null)
                return mCreateWorkspaceView;

            mCreateWorkspaceView = new CreateWorkspaceView(
                mParentWindow,
                mCreateWorkspaceListener,
                mPlasticWebRestApi,
                mPlasticApi,
                ProjectPath.Get());
            mCreateWorkspaceView.OnEnable();

            return mCreateWorkspaceView;
        }

        void AutoLogin.IWelcomeView.OnUserClosedConfigurationWindow()
        {
            ((IProgressControls)mConfigureProgress).HideProgress();

            ClientConfig.Reset();
            CmConnection.ResetForTesting();
            ClientHandlers.Register();
        }

        void AutoLogin.IWelcomeView.Repaint()
        {
            mParentWindow?.Repaint();
        }

        void LoginButton_Clicked()
        {
            if (mConfigurationWindows.RunAutoLogin(this))
                return;

            ((IProgressControls)mConfigureProgress).ShowProgress(string.Empty);

            mConfigurationWindows.ShowCloudEditionWelcomeWindow(mPlasticWebRestApi, this);
        }

        void CreateWorkspaceButton_Clicked()
        {
            mIsCreateWorkspaceButtonClicked = true;
        }

        void EnterpriseLink_Clicked()
        {
            mConfigurationWindows.ShowTeamEditionConfigurationWindow(mPlasticWebRestApi, this);
        }

        void BuildComponents()
        {
            mHubProgressData = new ProgressControlsForViews.Data()
            {
                IsOperationRunning = true,
                ProgressPercent = -1,
                ProgressMessage = PlasticLocalization.Name.CreatingWorkspaceProgress.GetString()
            };

            mTitleLabel = CreateTitleLabel();

            mStep1Icon = CreateStepIcon(Images.GetStep1Icon());
            mStep1Label = CreateStepLabel(
                PlasticLocalization.Name.LoginOrSignUpUnityVersionControl.GetString());

            mStep2Label = CreateStepLabel(
                PlasticLocalization.Name.CreateAUnityVersionControlWorkspace.GetString());

            mLoginButton = CreateActionButton(
                PlasticLocalization.Name.LoginOrSignUp.GetString(),
                LoginButton_Clicked);

            mCreateWorkspaceButton = CreateActionButton(
                PlasticLocalization.Name.CreateWorkspaceUnityVCS.GetString(),
                CreateWorkspaceButton_Clicked);

            mEnterpriseLink = CreateEnterpriseLink(EnterpriseLink_Clicked);

            mEnterpriseArea = EntriesPacker.CreateVPanel(mEnterpriseLink);
            mEnterpriseArea.style.flexGrow = 1;
            mEnterpriseArea.style.justifyContent = Justify.FlexEnd;

            mNotificationPanel = new NotificationPanel();
            mNotificationPanel.style.flexShrink = 0;

            mContentArea = EntriesPacker.CreateVPanel(
                CreateTitleArea(mTitleLabel),
                CreateStepsArea(mStep1Icon, mStep1Label, mStep2Label),
                CreateActionButtonsArea(mLoginButton, mCreateWorkspaceButton),
                mEnterpriseArea,
                mNotificationPanel);
            mContentArea.style.flexGrow = 1;
            mContentArea.style.paddingLeft = HORIZONTAL_MARGIN;
            mContentArea.style.paddingRight = HORIZONTAL_MARGIN;
            mContentArea.style.paddingTop = TOP_MARGIN;

            mProgressOverlay = new ViewProgressOverlay();

            mRoot = EntriesPacker.CreateVPanel(mContentArea, mProgressOverlay.Element);
            mRoot.style.flexGrow = 1;
        }

        static void UpdateLoginOrSignUpStep(
            Image stepIcon,
            Label stepLabel,
            bool bIsStepCompleted,
            bool bIsOperationRunning)
        {
            stepIcon.image = bIsStepCompleted ?
                Images.GetStatusBarSuccessIcon() :
                Images.GetStep1Icon();

            stepLabel.style.unityFontStyleAndWeight =
                !bIsStepCompleted && bIsOperationRunning ?
                    FontStyle.Bold :
                    FontStyle.Normal;
        }

        static bool IsAutoLoginRunning(AutoLogin.State autoLoginState)
        {
            return autoLoginState >= AutoLogin.State.Running &&
                autoLoginState <= AutoLogin.State.ResponseSuccess;
        }

        static VisualElement CreateTitleArea(Label titleLabel)
        {
            Image icon = new Image();
            icon.image = Images.GetInfoIcon();
            icon.style.width = TITLE_ICON_SIZE;
            icon.style.height = TITLE_ICON_SIZE;
            icon.style.marginLeft = TITLE_ICON_LEFT_MARGIN;
            icon.style.flexShrink = 0;

            VisualElement result = EntriesPacker.CreateHPanel(icon, titleLabel);
            result.style.alignItems = Align.Center;
            return result;
        }

        static VisualElement CreateStepsArea(
            Image step1Icon,
            Label step1Label,
            Label step2Label)
        {
            VisualElement result = EntriesPacker.CreateVPanel(
                CreateStepRow(step1Icon, step1Label),
                CreateStepRow(CreateStepIcon(Images.GetStep2Icon()), step2Label));
            result.style.marginTop = STEPS_TOP_MARGIN;
            return result;
        }

        static VisualElement CreateStepRow(Image stepIcon, Label stepLabel)
        {
            VisualElement result = EntriesPacker.CreateHPanel(stepIcon, stepLabel);
            result.style.alignItems = Align.Center;
            result.style.height = STEP_ROW_HEIGHT;
            result.style.marginLeft = STEPS_LEFT_MARGIN;
            result.style.marginTop = STEP_ROW_TOP_MARGIN;
            return result;
        }

        static VisualElement CreateActionButtonsArea(
            Button loginButton,
            Button createWorkspaceButton)
        {
            VisualElement result = EntriesPacker.CreateVPanel(
                loginButton, createWorkspaceButton);
            result.style.alignItems = Align.FlexStart;
            result.style.marginTop = BUTTON_MARGIN;
            return result;
        }

        static Label CreateTitleLabel()
        {
            Label result = new Label(PlasticLocalization.Name.NextStepsToSetup.GetString());
            result.style.unityFontStyleAndWeight = FontStyle.Bold;
            result.style.marginLeft = TITLE_LABEL_LEFT_MARGIN;
            return result;
        }

        static Image CreateStepIcon(Texture2D image)
        {
            Image result = new Image();
            result.image = image;
            result.style.width = STEP_ICON_SIZE;
            result.style.height = STEP_ICON_SIZE;
            result.style.marginLeft = STEP_ICON_LEFT_MARGIN;
            result.style.flexShrink = 0;
            return result;
        }

        static Label CreateStepLabel(string text)
        {
            Label result = new Label(text);
            result.style.marginLeft = STEP_LABEL_LEFT_MARGIN;
            return result;
        }

        static Button CreateActionButton(string text, System.Action handler)
        {
            Button result = ControlBuilder.Button.CreateButton(text, handler);
            result.style.width = BUTTON_WIDTH;
            return result;
        }

        static Button CreateEnterpriseLink(System.Action handler)
        {
            Button result = ControlBuilder.Button.CreateLinkLabel(
                PlasticLocalization.Name.NeedEnterprise.GetString(),
                handler);
            result.style.width = BUTTON_WIDTH;
            result.style.height = LINK_HEIGHT;
            result.style.marginLeft = ENTERPRISE_LINK_LEFT_MARGIN;
            result.style.marginBottom = BUTTON_MARGIN;
            result.style.unityTextAlign = TextAnchor.MiddleLeft;
            return result;
        }

        VisualElement mRoot;
        VisualElement mContentArea;
        Label mTitleLabel;
        Image mStep1Icon;
        Label mStep1Label;
        Label mStep2Label;
        Button mLoginButton;
        Button mCreateWorkspaceButton;
        VisualElement mEnterpriseArea;
        Button mEnterpriseLink;
        NotificationPanel mNotificationPanel;
        ViewProgressOverlay mProgressOverlay;
        ProgressControlsForViews.Data mHubProgressData;

        IConfigurationWindows mConfigurationWindows;
        AutoLogin.State mAutoLoginState;
        bool mIsCreateWorkspaceButtonClicked = false;

        CreateWorkspaceView mCreateWorkspaceView;
        readonly ProgressControlsForViews mConfigureProgress;
        readonly IPlasticAPI mPlasticApi;
        readonly IPlasticWebRestApi mPlasticWebRestApi;
        readonly CreateWorkspaceView.ICreateWorkspaceListener mCreateWorkspaceListener;
        readonly UVCSWindow mParentWindow;

        const int HORIZONTAL_MARGIN = 30;
        const int TOP_MARGIN = 20;
        const int TITLE_ICON_SIZE = 16;
        const int TITLE_ICON_LEFT_MARGIN = 4;
        const int TITLE_LABEL_LEFT_MARGIN = 4;
        const int STEPS_TOP_MARGIN = 5;
        const int STEPS_LEFT_MARGIN = 12;
        const int STEP_ROW_HEIGHT = 20;
        const int STEP_ROW_TOP_MARGIN = 2;
        const int STEP_ICON_SIZE = 18;
        const int STEP_ICON_LEFT_MARGIN = 2;
        const int STEP_LABEL_LEFT_MARGIN = 8;
        const int BUTTON_MARGIN = 10;
        const int BUTTON_WIDTH = 170;
        const int ENTERPRISE_LINK_LEFT_MARGIN = 6;
        const int LINK_HEIGHT = 20;
    }
}
