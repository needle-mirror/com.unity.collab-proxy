using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.Client.Common.Authentication;
using Codice.Client.Common.Connection;
using Codice.Client.Common.WebApi.Responses;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Home;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Configuration
{
    internal class SSOCredentialsDialog :
        PlasticDialog,
        OAuthSignIn.INotify,
        GetCloudOrganizations.INotify
    {
        internal Label UnityIdLabel { get { return mUnityIdLabel; } }
        internal Button UnityIdButton { get { return mUnityIdButton; } }
        internal Label OrLabel { get { return mOrLabel; } }
        internal TextField EmailField { get { return mEmailField; } }
        internal TextField PasswordField { get { return mPasswordField; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static AskCredentialsToUser.DialogData RequestCredentials(
            string cloudServer,
            EditorWindow parentWindow)
        {
            return RequestCredentials(cloudServer, new OAuthSignIn.Browser(), parentWindow);
        }

        internal static AskCredentialsToUser.DialogData RequestCredentials(
            string cloudServer,
            OAuthSignIn.IOpenBrowser browser,
            EditorWindow parentWindow)
        {
            SSOCredentialsDialog dialog = Create(cloudServer, browser);

            ResponseType dialogResult = dialog.ShowModal(parentWindow);

            return dialog.BuildCredentialsDialogData(dialogResult);
        }

        internal static SSOCredentialsDialog Create(
            string cloudServer,
            OAuthSignIn.IOpenBrowser browser)
        {
            SSOCredentialsDialog dialog = CreateInstance<SSOCredentialsDialog>();
            dialog.mOrganizationInfo = OrganizationsInformation.FromServer(cloudServer);
            dialog.mBrowser = browser;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.CredentialsDialogTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(PlasticLocalization.Name.CredentialsDialogExplanation.GetString(
                mOrganizationInfo.DisplayName));

            mUnityIdLabel = ControlBuilder.Label.CreateParagraphLabel("Sign in with Unity ID");

            mOrLabel = ControlBuilder.Label.CreateParagraphLabel("    --or--    ");
            mOrLabel.style.marginTop = OR_TOP_MARGIN;

            AddComponents(
                mUnityIdLabel,
                CreateUnityIdButton(),
                mOrLabel,
                ControlBuilder.Label.CreateParagraphLabel("Sign in with email"),
                CreateEmailArea(),
                CreatePasswordArea());

            mOkButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.OkButton.GetString(), OkButton_Clicked);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mOkButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mOkButton, mUnityIdButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddFillPanelInButtonsArea(mProgressControls);

            mEmailField.schedule.Execute(() => mEmailField.Focus());
        }

        protected override void OnClosed()
        {
            mbIsClosed = true;

            if (mOAuthSignIn != null)
                mOAuthSignIn.Cancel();
        }

        void OAuthSignIn.INotify.SignedInForCloud(
            string chosenProviderName, Credentials credentials)
        {
            mCredentials = credentials;

            GetOrganizations();
        }

        void OAuthSignIn.INotify.SignedInForOnPremise(
            string server, string proxy, Credentials credentials)
        {
            // The Plugin does not support SSO for on-premise (OIDCWorkingMode / SAMLWorkingMode)
            // as it is not prepared to show the necessary UI
        }

        void OAuthSignIn.INotify.Cancel(string errorMessage)
        {
            if (mbIsClosed)
                return;

            CancelButtonAction();
        }

        void GetCloudOrganizations.INotify.CloudOrganizationsRetrieved(
            List<string> cloudOrganizations)
        {
            if (mbIsClosed)
                return;

            if (!cloudOrganizations.Contains(mOrganizationInfo.Server))
            {
                CancelButtonAction();
                return;
            }

            ClientConfiguration.Save(
                mOrganizationInfo.Server,
                mCredentials.Mode,
                mCredentials.User.Data,
                mCredentials.User.Password);

            UVCSWindow window = GetWindowIfOpened.UVCS();

            if (window != null)
                window.RefreshWorkspaceUI();

            OkButtonAction();
        }

        void GetCloudOrganizations.INotify.Error(ErrorResponse.ErrorFields error)
        {
            if (mbIsClosed)
                return;

            CancelButtonAction();
        }

        void UnityIdButton_Clicked()
        {
            Guid state = Guid.NewGuid();

            mOAuthSignIn = new OAuthSignIn();
            mOAuthSignIn.SignInForProviderInThreadWaiter(
                GetAuthProviders.GetUnityIdAuthProvider(string.Empty, state),
                string.Empty,
                mProgressControls,
                this,
                mBrowser,
                GetCredentialsFromState.Build(
                    string.Empty,
                    state,
                    SEIDWorkingMode.SSOWorkingMode,
                    PlasticGui.Plastic.WebRestAPI));
        }

        void OkButton_Clicked()
        {
            mCredentials = new Credentials(
                new SEID(mEmailField.value, false, mPasswordField.value),
                SEIDWorkingMode.LDAPWorkingMode);

            GetOrganizations();
        }

        void GetOrganizations()
        {
            GetCloudOrganizations.GetOrganizationsInThreadWaiter(
                mCredentials.User.Data,
                mCredentials.User.Password,
                mProgressControls,
                this,
                PlasticGui.Plastic.WebRestAPI,
                CmConnection.Get());
        }

        AskCredentialsToUser.DialogData BuildCredentialsDialogData(ResponseType dialogResult)
        {
            return dialogResult == ResponseType.Ok
                ? AskCredentialsToUser.DialogData.Success(mCredentials)
                : AskCredentialsToUser.DialogData.Failure(SEIDWorkingMode.SSOWorkingMode);
        }

        Button CreateUnityIdButton()
        {
            mUnityIdButton = ControlBuilder.Button.CreateButton(
                "Sign in with Unity ID", UnityIdButton_Clicked);
            mUnityIdButton.focusable = false;
            mUnityIdButton.style.alignSelf = Align.FlexStart;
            mUnityIdButton.style.minWidth = ControlBuilder.Button.DIALOG_BUTTON_MIN_WIDTH;
            mUnityIdButton.style.height = ControlBuilder.Button.DIALOG_BUTTON_HEIGHT;
            mUnityIdButton.style.marginTop = UNITY_ID_BUTTON_TOP_MARGIN;

            return mUnityIdButton;
        }

        VisualElement CreateEmailArea()
        {
            mEmailField = ControlBuilder.TextField.CreateTextField();

            return EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.Email.GetString()),
                LABEL_WIDTH,
                mEmailField);
        }

        VisualElement CreatePasswordArea()
        {
            mPasswordField = ControlBuilder.TextField.CreatePasswordField();

            VisualElement result = EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.Password.GetString()),
                LABEL_WIDTH,
                mPasswordField);
            result.style.marginBottom = 0;
            return result;
        }

        Label mUnityIdLabel;
        Button mUnityIdButton;
        Label mOrLabel;
        TextField mEmailField;
        TextField mPasswordField;
        Button mOkButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        Credentials mCredentials;
        OrganizationInfo mOrganizationInfo;
        OAuthSignIn.IOpenBrowser mBrowser;
        OAuthSignIn mOAuthSignIn;
        bool mbIsClosed;

        const float DIALOG_WIDTH = 525f;
        const float LABEL_WIDTH = 80f;
        const float UNITY_ID_BUTTON_TOP_MARGIN = 13f;
        const float OR_TOP_MARGIN = 29f;
    }
}
