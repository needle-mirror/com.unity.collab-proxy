using UnityEditor;
using UnityEngine.UIElements;

using Codice.Utils;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Home;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Configuration
{
    internal class EncryptionConfigurationDialog : PlasticDialog
    {
        internal Label EnterPasswordLabel { get { return mEnterPasswordLabel; } }
        internal TextField PasswordField { get { return mPasswordField; } }
        internal TextField RetypePasswordField { get { return mRetypePasswordField; } }
        internal Label RemarksLabel { get { return mRemarksLabel; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static EncryptionConfigurationDialogData RequestEncryptionPassword(
            string server,
            EditorWindow parentWindow)
        {
            EncryptionConfigurationDialog dialog = Create(server);

            ResponseType dialogResult = dialog.ShowModal(parentWindow);

            EncryptionConfigurationDialogData result = dialog.BuildEncryptionConfigurationData();
            result.Result = dialogResult == ResponseType.Ok;
            return result;
        }

        internal static EncryptionConfigurationDialog Create(string server)
        {
            EncryptionConfigurationDialog dialog = CreateInstance<EncryptionConfigurationDialog>();
            dialog.mOrganizationInfo = OrganizationsInformation.FromServer(server);
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.EncryptionConfiguration.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(PlasticLocalization.Name.EncryptionConfigurationExplanation.GetString(
                mOrganizationInfo.DisplayName));

            mEnterPasswordLabel = ControlBuilder.Label.CreateParagraphLabel(
                PlasticLocalization.Name.EncryptionConfigurationEnterPassword.GetString());

            mRemarksLabel = ControlBuilder.Label.CreateParagraphLabel(
                PlasticLocalization.Name.EncryptionConfigurationRemarks.GetString(
                    mOrganizationInfo.DisplayName));
            mRemarksLabel.style.marginTop = REMARKS_TOP_MARGIN;

            AddComponents(
                mEnterPasswordLabel,
                CreatePasswordArea(),
                CreateRetypePasswordArea(),
                mRemarksLabel);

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

            mPasswordField.schedule.Execute(() => mPasswordField.Focus());
        }

        void OkButton_Clicked()
        {
            string errorMessage;

            if (IsValidPassword(
                    mPasswordField.value.Trim(),
                    mRetypePasswordField.value.Trim(),
                    out errorMessage))
            {
                OkButtonAction();
                return;
            }

            ((IProgressControls)mProgressControls).ShowError(errorMessage);

            mPasswordField.value = string.Empty;
            mRetypePasswordField.value = string.Empty;
        }

        EncryptionConfigurationDialogData BuildEncryptionConfigurationData()
        {
            return new EncryptionConfigurationDialogData(
                CryptoServices.GetEncryptedPassword(mPasswordField.value.Trim()));
        }

        VisualElement CreatePasswordArea()
        {
            mPasswordField = ControlBuilder.TextField.CreatePasswordField();

            VisualElement result = EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.Password.GetString()),
                LABEL_WIDTH,
                mPasswordField);
            result.style.marginTop = ControlBuilder.Margin.DEFAULT;

            return result;
        }

        VisualElement CreateRetypePasswordArea()
        {
            mRetypePasswordField = ControlBuilder.TextField.CreatePasswordField();

            return EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.RetypePassword.GetString()),
                LABEL_WIDTH,
                mRetypePasswordField);
        }

        static bool IsValidPassword(
            string password, string retypePassword, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (string.IsNullOrEmpty(password))
            {
                errorMessage = PlasticLocalization.Name.InvalidEmptyPassword.GetString();
                return false;
            }

            if (!password.Equals(retypePassword))
            {
                errorMessage = PlasticLocalization.Name.PasswordDoesntMatch.GetString();
                return false;
            }

            return true;
        }

        Label mEnterPasswordLabel;
        TextField mPasswordField;
        TextField mRetypePasswordField;
        Label mRemarksLabel;
        Button mOkButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        OrganizationInfo mOrganizationInfo;

        const float DIALOG_WIDTH = 650f;
        const float LABEL_WIDTH = 120f;
        const float REMARKS_TOP_MARGIN = 17f;
    }
}
