using UnityEditor;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.QueryViews.Changesets;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.Changesets.Dialogs
{
    internal class LabelChangesetDialog : PlasticDialog
    {
        internal TextField NameField { get { return mNameField; } }
        internal TextField CommentField { get { return mCommentField; } }
        internal Toggle LabelAllXlinksToggle { get { return mLabelAllXlinksToggle; } }
        internal Button LabelButton { get { return mLabelButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static ChangesetLabelData Label(
            EditorWindow parentWindow,
            RepositorySpec repSpec,
            ChangesetInfo changesetInfo)
        {
            BranchInfo parentBranchInfo = BranchInfoCache.GetBranch(
                repSpec, changesetInfo.BranchId);
            string explanation = ChangesetLabelUserInfo.GetExplanation(
                repSpec, parentBranchInfo.BranchName, changesetInfo);

            LabelChangesetDialog dialog = Create(repSpec, changesetInfo, explanation);

            ResponseType response = dialog.ShowModal(parentWindow);

            ChangesetLabelData result = dialog.GetResultData();
            result.Result = response == ResponseType.Ok;
            return result;
        }

        internal static LabelChangesetDialog Create(
            RepositorySpec repSpec, ChangesetInfo changesetInfo, string explanation)
        {
            LabelChangesetDialog dialog = CreateInstance<LabelChangesetDialog>();
            dialog.mRepSpec = repSpec;
            dialog.mChangesetId = changesetInfo.ChangesetId;
            dialog.mExplanation = explanation;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.CreateLabelTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(mExplanation);

            AddComponents(
                CreateLabelNameArea(),
                CreateCommentsArea(),
                CreateLabelAllXlinksArea());

            mLabelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.LabelButton.GetString(), LabelButtonAction);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mLabelButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mLabelButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddFillPanelInButtonsArea(mProgressControls);

            AddControlConsumingEnterKey(mCommentField);

            mNameField.schedule.Execute(() => mNameField.Focus());
        }

        void LabelButtonAction()
        {
            ChangesetLabelValidation.AsyncValidation(
                GetResultData(), this, mProgressControls);
        }

        ChangesetLabelData GetResultData()
        {
            mResultData = new ChangesetLabelData(
                mRepSpec,
                mNameField.value,
                mChangesetId,
                mCommentField.value,
                mLabelAllXlinksToggle.value,
                (mResultData != null) ? mResultData.XlinksToLabel : null);

            return mResultData;
        }

        VisualElement CreateLabelNameArea()
        {
            mNameField = new TextField();
            mNameField.style.flexShrink = 1;

            VisualElement result = EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.LabelNameEntry.GetString()),
                LABEL_WIDTH,
                mNameField);
            result.style.marginBottom = NAME_AREA_BOTTOM_MARGIN;
            return result;
        }

        VisualElement CreateCommentsArea()
        {
            mCommentField = ControlBuilder.TextField.CreateTextFieldMultiline();
            mCommentField.style.height = COMMENT_HEIGHT;
            mCommentField.style.flexShrink = 1;

            Label label = new Label(PlasticLocalization.Name.CommentsEntry.GetString());
            label.style.alignSelf = Align.Center;

            return EntriesPacker.CreateEntriesHPanel(label, LABEL_WIDTH, mCommentField);
        }

        VisualElement CreateLabelAllXlinksArea()
        {
            mLabelAllXlinksToggle = new Toggle();
            mLabelAllXlinksToggle.text =
                PlasticLocalization.Name.LabelAllXlinksCheckButton.GetString();
            mLabelAllXlinksToggle.focusable = false;
            mLabelAllXlinksToggle.style.marginTop = LABEL_ALL_XLINKS_TOP_MARGIN;
            mLabelAllXlinksToggle.style.marginBottom = ControlBuilder.Margin.DIALOG_TOGGLE_BOTTOM;

            return mLabelAllXlinksToggle;
        }

        TextField mNameField;
        TextField mCommentField;
        Toggle mLabelAllXlinksToggle;
        Button mLabelButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        ChangesetLabelData mResultData;

        RepositorySpec mRepSpec;
        long mChangesetId;
        string mExplanation;

        const float DIALOG_WIDTH = 710f;
        const float LABEL_WIDTH = 100f;
        const float COMMENT_HEIGHT = 100f;
        const float NAME_AREA_BOTTOM_MARGIN = 7f;
        const float LABEL_ALL_XLINKS_TOP_MARGIN = 10f;
    }
}
