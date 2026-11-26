using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Attributes;
using PlasticGui.WorkspaceWindow.QueryViews.Attributes;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Attributes
{
    internal class CreateAttributeView : VisualElement, IPlasticDialogCloser
    {
        internal TextField NameField { get { return mNameField; } }
        internal TextField CommentField { get { return mCommentField; } }
        internal Label HelpLabel { get { return mHelpLabel; } }

        internal CreateAttributeView(
            RepositorySpec repSpec,
            IWorkspaceWindow workspaceWindow,
            ApplyAttributeDialogOperations.IApplyAttributeDialog applyAttributeView,
            IProgressControls progressControls,
            AttributeDataDialog parentWindow)
        {
            mRepSpec = repSpec;
            mWorkspaceWindow = workspaceWindow;
            mApplyAttributeView = applyAttributeView;
            mProgressControls = progressControls;
            mParentWindow = parentWindow;

            BuildComponents();
        }

        internal void CreateAttribute()
        {
            AttributeDataValidation.AsyncValidation(
                BuildCreationData(),
                this,
                mProgressControls);
        }

        internal void FocusNameField()
        {
            mNameField.schedule.Execute(() => mNameField.Focus());
        }

        void IPlasticDialogCloser.CloseDialog()
        {
            mParentWindow.ToggleCreateAttributeView(false);

            AttributeData creationData = BuildCreationData();
            creationData.Result = true;

            mNameField.value = string.Empty;
            mCommentField.value = string.Empty;

            ApplyAttributeDialogOperations.CreateAttribute(
                creationData,
                mWorkspaceWindow,
                mProgressControls,
                mApplyAttributeView);
        }

        AttributeData BuildCreationData()
        {
            return new AttributeData(
                mRepSpec,
                null,
                mNameField.value,
                mCommentField.value);
        }

        void BuildComponents()
        {
            mNameField = ControlBuilder.TextField.CreateTextField();

            mCommentField = ControlBuilder.TextField.CreateTextFieldMultiline();
            mCommentField.style.height = COMMENTS_HEIGHT;

            mHelpLabel = new Label(PlasticLocalization.Name.AttributeHelpLabel.GetString());
            mHelpLabel.style.marginLeft = LABEL_WIDTH;
            mHelpLabel.style.marginTop = ControlBuilder.Margin.DEFAULT;
            mHelpLabel.style.fontSize = HELP_LABEL_FONT_SIZE;
            mHelpLabel.style.whiteSpace = WhiteSpace.Normal;

            Label commentLabel = new Label(
                PlasticLocalization.Name.AttributeCommentLabel.GetString());
            commentLabel.style.alignSelf = Align.Center;

            Add(EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.AttributeNameLabel.GetString()),
                LABEL_WIDTH,
                mNameField));

            Add(EntriesPacker.CreateEntriesHPanel(
                commentLabel,
                LABEL_WIDTH,
                mCommentField));

            Add(mHelpLabel);
        }

        TextField mNameField;
        TextField mCommentField;
        Label mHelpLabel;

        readonly RepositorySpec mRepSpec;
        readonly IWorkspaceWindow mWorkspaceWindow;
        readonly ApplyAttributeDialogOperations.IApplyAttributeDialog mApplyAttributeView;
        readonly IProgressControls mProgressControls;
        readonly AttributeDataDialog mParentWindow;

        const float LABEL_WIDTH = 100f;
        const float COMMENTS_HEIGHT = 200f;
        const float HELP_LABEL_FONT_SIZE = 9f;
    }
}
