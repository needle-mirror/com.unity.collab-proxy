using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Attributes;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.Markdown;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.Attributes
{
    internal class AttributeDataDialog :
        PlasticDialog,
        ApplyAttributeView.IDialogLayout
    {
        internal ApplyAttributeView ApplyAttributeView { get { return mApplyAttributeView; } }
        internal CreateAttributeView CreateAttributeView { get { return mCreateAttributeView; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static ApplyAttributeData BuildForApplyAttribute(
            RepositorySpec repSpec, IWorkspaceWindow workspaceWindow, EditorWindow parentWindow)
        {
            AttributeDataDialog dialog = Create(null, repSpec, workspaceWindow);

            return RunDialog(dialog, parentWindow);
        }

        internal static ApplyAttributeData BuildForEditAttributeRealization(
            AttributeRealizationInfo attribute,
            RepositorySpec repSpec,
            IWorkspaceWindow workspaceWindow,
            EditorWindow parentWindow)
        {
            AttributeDataDialog dialog = Create(attribute, repSpec, workspaceWindow);

            return RunDialog(dialog, parentWindow);
        }

        internal static AttributeDataDialog Create(
            AttributeRealizationInfo attribute,
            RepositorySpec repSpec,
            IWorkspaceWindow workspaceWindow)
        {
            AttributeDataDialog dialog = CreateInstance<AttributeDataDialog>();
            dialog.mAttributeToEdit = attribute;
            dialog.mbIsResizable =
                attribute != null && MarkdownDetector.IsMarkdown(attribute.Value);
            dialog.mRepSpec = repSpec;
            dialog.mWorkspaceWindow = workspaceWindow;
            return dialog;
        }

        internal void ToggleCreateAttributeView(bool show)
        {
            bool bWasCreateAttributeViewShown = mbIsCreateAttributeViewShown;
            mbIsCreateAttributeViewShown = show;

            mApplyAttributeView.style.display = show ? DisplayStyle.None : DisplayStyle.Flex;
            mCreateAttributeView.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

            mOkButton.text = show ?
                PlasticLocalization.Name.CreateButton.GetString() :
                PlasticLocalization.Name.ApplyButton.GetString();
            mCancelButton.text = show ?
                PlasticLocalization.Name.BackButton.GetString() :
                PlasticLocalization.Name.CancelButton.GetString();

            SetTitle(GetTitle());
            SetExplanation(GetExplanation());

            mProgressControls.ProgressData.StatusMessage = string.Empty;
            mProgressControls.ProgressData.StatusType = MessageType.None;
            ((IProgressControls)mProgressControls).HideProgress();

            if (show)
            {
                if (mbIsResizable)
                    SetFitToContent();

                mCreateAttributeView.FocusNameField();
                return;
            }

            if (bWasCreateAttributeViewShown && mbIsResizable)
                SetResizable();

            mApplyAttributeView.FocusValueField();
        }

        protected override bool IsResizable
        {
            get { return mbIsResizable; }
        }

        protected override Vector2 InitialSize
        {
            get { return new Vector2(MARKDOWN_DIALOG_WIDTH, MARKDOWN_DIALOG_HEIGHT); }
        }

        protected override Vector2 MinimumSize
        {
            get { return new Vector2(MARKDOWN_DIALOG_MIN_WIDTH, MARKDOWN_DIALOG_MIN_HEIGHT); }
        }

        protected override string GetTitle()
        {
            if (mbIsCreateAttributeViewShown)
                return PlasticLocalization.Name.CreateAttribute.GetString();

            if (mAttributeToEdit != null)
                return PlasticLocalization.Name.EditAttributeTitle.GetString();

            return PlasticLocalization.Name.ApplyAttribute.GetString();
        }

        protected override void BuildComponents()
        {
            mOkButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.ApplyButton.GetString(), OkButton_Clicked);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButton_Clicked);
            mNewAttributeButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.New.GetString(), NewAttributeButton_Clicked);

            AddButtons(mOkButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mOkButton, mCancelButton, mNewAttributeButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddFillPanelInButtonsArea(mProgressControls);

            mApplyAttributeView = new ApplyAttributeView(
                mRepSpec,
                mAttributeToEdit,
                mbIsResizable,
                mNewAttributeButton,
                mProgressControls,
                this);
            mCreateAttributeView = new CreateAttributeView(
                mRepSpec, mWorkspaceWindow, mApplyAttributeView, mProgressControls, this);

            AddComponents(mApplyAttributeView, mCreateAttributeView);

            AddControlConsumingEnterKey(mApplyAttributeView.AttributeValueMarkdownField);
            AddControlConsumingEnterKey(mCreateAttributeView.CommentField);

            ToggleCreateAttributeView(false);

            if (mAttributeToEdit != null)
            {
                mApplyAttributeView.LoadAttributeToEdit();
                return;
            }

            ApplyAttributeDialogOperations.LoadAttributes(
                mRepSpec, mProgressControls, mApplyAttributeView);
        }

        void ApplyAttributeView.IDialogLayout.ApplyMarkdownLayout()
        {
            mbIsResizable = true;

            SetResizable();
        }

        void ApplyAttributeView.IDialogLayout.ApplyPlainLayout()
        {
            mbIsResizable = false;

            SetFitToContent();
        }

        void OnDisable()
        {
            if (mApplyAttributeView == null)
                return;

            mApplyAttributeView.OnDisable();
        }

        void OkButton_Clicked()
        {
            if (mbIsCreateAttributeViewShown)
            {
                mCreateAttributeView.CreateAttribute();
                return;
            }

            ApplyAttributeValidation.Validation(
                GetApplyAttributeData(), this, mProgressControls);
        }

        void CancelButton_Clicked()
        {
            if (mbIsCreateAttributeViewShown)
            {
                ToggleCreateAttributeView(false);
                return;
            }

            CancelButtonAction();
        }

        void NewAttributeButton_Clicked()
        {
            ToggleCreateAttributeView(true);
        }

        string GetExplanation()
        {
            if (mbIsCreateAttributeViewShown)
                return PlasticLocalization.Name.CreateAttributeExplanation.GetString(mRepSpec);

            return PlasticLocalization.Name.ApplyAttributeExplanation.GetString();
        }

        ApplyAttributeData GetApplyAttributeData()
        {
            return new ApplyAttributeData(
                mApplyAttributeView.SelectedAttributeName,
                mApplyAttributeView.GetCurrentValue());
        }

        static ApplyAttributeData RunDialog(
            AttributeDataDialog dialog, EditorWindow parentWindow)
        {
            ResponseType dialogResult = dialog.ShowModal(parentWindow);

            ApplyAttributeData result = dialog.GetApplyAttributeData();
            result.Result = dialogResult == ResponseType.Ok;
            return result;
        }

        ApplyAttributeView mApplyAttributeView;
        CreateAttributeView mCreateAttributeView;
        Button mOkButton;
        Button mCancelButton;
        Button mNewAttributeButton;
        ProgressControlsForDialogs mProgressControls;

        AttributeRealizationInfo mAttributeToEdit;
        RepositorySpec mRepSpec;
        IWorkspaceWindow mWorkspaceWindow;
        bool mbIsCreateAttributeViewShown;
        bool mbIsResizable;

        const float MARKDOWN_DIALOG_WIDTH = 720f;
        const float MARKDOWN_DIALOG_HEIGHT = 540f;
        const float MARKDOWN_DIALOG_MIN_WIDTH = 640f;
        const float MARKDOWN_DIALOG_MIN_HEIGHT = 480f;
    }
}
