using UnityEditor;
using UnityEngine.UIElements;

using Codice.Client.Common.Connection;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Home;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Configuration
{
    internal class CredentialsDialog : PlasticDialog
    {
        internal TextField UserField { get { return mUserField; } }
        internal TextField PasswordField { get { return mPasswordField; } }
        internal Toggle RememberCredentialsToggle { get { return mRememberCredentialsToggle; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static AskCredentialsToUser.DialogData RequestCredentials(
            string server,
            SEIDWorkingMode seidWorkingMode,
            EditorWindow parentWindow)
        {
            CredentialsDialog dialog = Create(server, seidWorkingMode);

            ResponseType dialogResult = dialog.ShowModal(parentWindow);

            return dialog.BuildCredentialsDialogData(dialogResult);
        }

        internal static CredentialsDialog Create(string server, SEIDWorkingMode seidWorkingMode)
        {
            CredentialsDialog dialog = CreateInstance<CredentialsDialog>();
            dialog.mOrganizationInfo = OrganizationsInformation.FromServer(server);
            dialog.mSeidWorkingMode = seidWorkingMode;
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

            AddComponents(
                CreateUserArea(),
                CreatePasswordArea(),
                CreateRememberCredentialsArea());

            mOkButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.OkButton.GetString(), OkButton_Clicked);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mOkButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mOkButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddFillPanelInButtonsArea(mProgressControls);

            mUserField.schedule.Execute(() => mUserField.Focus());
        }

        void OkButton_Clicked()
        {
            CredentialsDialogValidation.Validate(
                mUserField.value, mPasswordField.value, this, mProgressControls);
        }

        AskCredentialsToUser.DialogData BuildCredentialsDialogData(ResponseType dialogResult)
        {
            return dialogResult == ResponseType.Ok
                ? AskCredentialsToUser.DialogData.Success(
                    new Credentials(
                        new SEID(mUserField.value, false, mPasswordField.value),
                        mSeidWorkingMode))
                : AskCredentialsToUser.DialogData.Failure(mSeidWorkingMode);
        }

        VisualElement CreateUserArea()
        {
            mUserField = ControlBuilder.TextField.CreateTextField();

            return EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.UserName.GetString()),
                LABEL_WIDTH,
                mUserField);
        }

        VisualElement CreatePasswordArea()
        {
            mPasswordField = ControlBuilder.TextField.CreatePasswordField();

            return EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.Password.GetString()),
                LABEL_WIDTH,
                mPasswordField);
        }

        VisualElement CreateRememberCredentialsArea()
        {
            mRememberCredentialsToggle = ControlBuilder.Toggle.CreateToggle(
                PlasticLocalization.Name.RememberCredentialsAsProfile.GetString());
            mRememberCredentialsToggle.style.marginTop = REMEMBER_CREDENTIALS_TOP_MARGIN;
            mRememberCredentialsToggle.style.marginBottom =
                ControlBuilder.Margin.DIALOG_TOGGLE_BOTTOM;

            return mRememberCredentialsToggle;
        }

        TextField mUserField;
        TextField mPasswordField;
        Toggle mRememberCredentialsToggle;
        Button mOkButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        OrganizationInfo mOrganizationInfo;
        SEIDWorkingMode mSeidWorkingMode;

        const float DIALOG_WIDTH = 525f;
        const float LABEL_WIDTH = 80f;
        const float REMEMBER_CREDENTIALS_TOP_MARGIN = 5f;
    }
}
