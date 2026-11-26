using System.Collections.Generic;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.Branches.Dialogs
{
    internal class DeleteBranchDialog : PlasticDialog
    {
        internal Toggle ConfirmationToggle { get { return mConfirmationToggle; } }
        internal Button DeleteButton { get { return mDeleteButton; } }
        internal Button CancelButton { get { return mCancelButton; } }

        internal static bool ConfirmDelete(
            EditorWindow parentWindow,
            IList<BranchInfo> branches)
        {
            DeleteBranchDialog dialog = Create(branches);

            return dialog.ShowModal(parentWindow) == ResponseType.Ok;
        }

        internal static DeleteBranchDialog Create(IList<BranchInfo> branches)
        {
            DeleteBranchDialog dialog = CreateInstance<DeleteBranchDialog>();
            dialog.mMessage = DeleteObjectsAlert.BuildDeleteBranchConfirmationMessage(branches);
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.ConfirmDeleteTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(mMessage);

            mDeleteButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.DeleteButton.GetString(), OkButtonAction);
            mDeleteButton.SetEnabled(false);

            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.NoButton.GetString(), CancelButtonAction);

            AddButtons(mDeleteButton, mCancelButton);

            mConfirmationToggle = new Toggle();
            mConfirmationToggle.text = PlasticLocalization.Name.ConfirmationCheckBox.GetString();
            mConfirmationToggle.style.alignSelf = Align.FlexEnd;
            mConfirmationToggle.RegisterValueChangedCallback(ConfirmationToggle_ValueChanged);

            AddFillPanelInButtonsArea(mConfirmationToggle);

            mConfirmationToggle.schedule.Execute(mConfirmationToggle.Focus);
        }

        void OnDisable()
        {
            if (mConfirmationToggle == null)
                return;

            mConfirmationToggle.UnregisterValueChangedCallback(ConfirmationToggle_ValueChanged);
        }

        void ConfirmationToggle_ValueChanged(ChangeEvent<bool> e)
        {
            mDeleteButton.SetEnabled(e.newValue);
        }

        Toggle mConfirmationToggle;
        Button mDeleteButton;
        Button mCancelButton;

        string mMessage;

        const float DIALOG_WIDTH = 500f;
    }
}
