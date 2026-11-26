using UnityEditor;
using UnityEngine.UIElements;

using Codice.Client.Commands;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.PendingChanges.Changelists;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges.Dialogs
{
    internal class CreateChangelistDialog : PlasticDialog
    {
        internal TextField NameField { get { return mNameField; } }
        internal TextField DescriptionField { get { return mDescriptionField; } }
        internal Toggle PersistentToggle { get { return mPersistentToggle; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static ChangelistCreationData CreateChangelist(
            WorkspaceInfo wkInfo,
            EditorWindow parentWindow)
        {
            return ShowChangelistDialog(Create(wkInfo, null), parentWindow);
        }

        internal static ChangelistCreationData EditChangelist(
            WorkspaceInfo wkInfo,
            ChangeListInfo changelistToEdit,
            EditorWindow parentWindow)
        {
            return ShowChangelistDialog(Create(wkInfo, changelistToEdit), parentWindow);
        }

        internal static CreateChangelistDialog Create(
            WorkspaceInfo wkInfo,
            ChangeListInfo changelistToEdit)
        {
            CreateChangelistDialog dialog = CreateInstance<CreateChangelistDialog>();
            dialog.mWkInfo = wkInfo;
            dialog.mChangelistToEdit = changelistToEdit;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return IsCreateMode() ?
                PlasticLocalization.Name.CreateChangelistTitle.GetString() :
                PlasticLocalization.Name.EditChangelistTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(IsCreateMode() ?
                PlasticLocalization.Name.CreateChangelistExplanation.GetString() :
                PlasticLocalization.Name.EditChangelistExplanation.GetString());

            AddComponents(
                CreateNameArea(),
                CreateDescriptionArea(),
                CreatePersistentArea());

            mOkButton = ControlBuilder.Button.CreateButton(
                IsCreateMode() ?
                    PlasticLocalization.Name.CreateButton.GetString() :
                    PlasticLocalization.Name.EditButton.GetString(),
                OkButton_Clicked);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mOkButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mOkButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddFillPanelInButtonsArea(mProgressControls);

            AddControlConsumingEnterKey(mDescriptionField);

            mNameField.schedule.Execute(() =>
            {
                mNameField.Focus();
                mNameField.SelectAll();
            });
        }

        void OkButton_Clicked()
        {
            ChangelistCreationValidation.Validation(
                mWkInfo,
                mNameField.value,
                IsCreateMode() || !mNameField.value.Equals(mChangelistToEdit.Name),
                this,
                mProgressControls);
        }

        ChangelistCreationData GetResultData()
        {
            ChangeListInfo changelistInfo = new ChangeListInfo();
            changelistInfo.Name = mNameField.value;
            changelistInfo.Description = mDescriptionField.value;
            changelistInfo.IsPersistent = mPersistentToggle.value;
            changelistInfo.Type = ChangeListType.UserDefined;

            return new ChangelistCreationData(changelistInfo);
        }

        bool IsCreateMode()
        {
            return mChangelistToEdit == null;
        }

        VisualElement CreateNameArea()
        {
            mNameField = ControlBuilder.TextField.CreateTextField();
            mNameField.value = IsCreateMode() ? string.Empty : mChangelistToEdit.Name;

            VisualElement result = EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.ChangelistNameEntry.GetString()),
                LABEL_WIDTH,
                mNameField);
            result.style.marginRight = ControlBuilder.Margin.DEFAULT;
            result.style.marginBottom = NAME_AREA_BOTTOM_MARGIN;
            return result;
        }

        VisualElement CreateDescriptionArea()
        {
            mDescriptionField = ControlBuilder.TextField.CreateTextFieldMultiline();
            mDescriptionField.value = IsCreateMode() ?
                string.Empty : mChangelistToEdit.Description;
            mDescriptionField.style.height = DESCRIPTION_HEIGHT;

            Label label = new Label(
                PlasticLocalization.Name.ChangelistDescriptionEntry.GetString());
            label.style.alignSelf = Align.Center;

            VisualElement result = EntriesPacker.CreateEntriesHPanel(
                label, LABEL_WIDTH, mDescriptionField);
            result.style.marginRight = ControlBuilder.Margin.DEFAULT;
            result.style.marginBottom = DESCRIPTION_AREA_BOTTOM_MARGIN;
            return result;
        }

        VisualElement CreatePersistentArea()
        {
            mPersistentToggle = ControlBuilder.Toggle.CreateToggle(
                PlasticLocalization.Name.ChangelistPersistentCheckBoxEntry.GetString());
            mPersistentToggle.value = !IsCreateMode() && mChangelistToEdit.IsPersistent;
            mPersistentToggle.style.marginBottom = ControlBuilder.Margin.DIALOG_TOGGLE_BOTTOM;

            return mPersistentToggle;
        }

        static ChangelistCreationData ShowChangelistDialog(
            CreateChangelistDialog dialog,
            EditorWindow parentWindow)
        {
            ResponseType response = dialog.ShowModal(parentWindow);

            ChangelistCreationData result = dialog.GetResultData();
            result.Result = response == ResponseType.Ok;
            return result;
        }

        TextField mNameField;
        TextField mDescriptionField;
        Toggle mPersistentToggle;
        Button mOkButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        WorkspaceInfo mWkInfo;
        ChangeListInfo mChangelistToEdit;

        const float DIALOG_WIDTH = 710f;
        const float LABEL_WIDTH = 100f;
        const float DESCRIPTION_HEIGHT = 100f;
        const float NAME_AREA_BOTTOM_MARGIN = 7f;
        const float DESCRIPTION_AREA_BOTTOM_MARGIN = 3f;
    }
}
