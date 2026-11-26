using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.QueryViews.Branches;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.Branches.Dialogs
{
    internal class CreateBranchDialog : PlasticDialog
    {
        internal RadioButton MainBranchRadioButton { get { return mMainBranchRadioButton; } }
        internal RadioButton CurrentBranchRadioButton { get { return mCurrentBranchRadioButton; } }
        internal TextField NameField { get { return mNameField; } }
        internal TextField CommentField { get { return mCommentField; } }
        internal Toggle SwitchToBranchToggle { get { return mSwitchToBranchToggle; } }
        internal Button CreateButton { get { return mCreateButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static BranchCreationData CreateBranchFromMainOrCurrentBranch(
            EditorWindow parentWindow,
            RepositorySpec repSpec,
            BranchInfo mainBranch,
            BranchInfo currentBranch,
            string proposedBranchName)
        {
            string changesetStr = PlasticLocalization.Name.LastChangeset.GetString();

            string explanation = BranchCreationUserInfo.GetFromObjectString(
                repSpec, currentBranch, changesetStr);

            return CreateBranch(
                parentWindow,
                repSpec,
                mainBranch,
                mainBranch,
                currentBranch,
                -1,
                explanation,
                true,
                proposedBranchName);
        }

        internal static BranchCreationData CreateBranchFromLastParentBranchChangeset(
            EditorWindow parentWindow,
            RepositorySpec repSpec,
            BranchInfo parentBranchInfo,
            string proposedBranchName)
        {
            string changesetStr = PlasticLocalization.Name.LastChangeset.GetString();

            string explanation = BranchCreationUserInfo.GetFromObjectString(
                repSpec, parentBranchInfo, changesetStr);

            return CreateBranch(
                parentWindow,
                repSpec,
                parentBranchInfo,
                null,
                null,
                -1,
                explanation,
                false,
                proposedBranchName);
        }

        internal static BranchCreationData CreateBranchFromChangeset(
            EditorWindow parentWindow,
            RepositorySpec repSpec,
            ChangesetInfo changesetInfo,
            string proposedBranchName)
        {
            BranchInfo parentBranchInfo = BranchInfoCache.GetBranch(
                repSpec, changesetInfo.BranchId);

            string changesetStr = SpecPreffix.CHANGESET + changesetInfo.ChangesetId.ToString();

            string explanation = BranchCreationUserInfo.GetFromObjectString(
                repSpec, parentBranchInfo, changesetStr);

            return CreateBranch(
                parentWindow,
                repSpec,
                parentBranchInfo,
                null,
                null,
                changesetInfo.ChangesetId,
                explanation,
                false,
                proposedBranchName);
        }

        internal static BranchCreationData CreateBranchFromLabel(
            EditorWindow parentWindow,
            RepositorySpec repSpec,
            MarkerExtendedInfo labelInfo)
        {
            BranchInfo parentBranchInfo = BranchInfoCache.GetBranch(
                repSpec, labelInfo.BranchId);

            string explanation = BranchCreationUserInfo.GetFromObjectString(
                repSpec, labelInfo);

            return CreateBranch(
                parentWindow,
                repSpec,
                parentBranchInfo,
                null,
                null,
                labelInfo.Changeset,
                explanation,
                false,
                null);
        }

        internal static CreateBranchDialog Create(
            RepositorySpec repSpec,
            BranchInfo baseBranch,
            BranchInfo mainBranch,
            BranchInfo currentBranch,
            long changesetId,
            string explanation,
            bool allowToChangeBaseBranch,
            string proposedBranchName)
        {
            CreateBranchDialogAssertions.AssertValidBaseBranchChangeArguments(
                mainBranch,
                currentBranch,
                allowToChangeBaseBranch);

            if (allowToChangeBaseBranch && currentBranch.IsMainBranch())
                allowToChangeBaseBranch = false;

            CreateBranchDialog dialog = CreateInstance<CreateBranchDialog>();
            dialog.mRepSpec = repSpec;
            dialog.mSelectedBaseBranch = baseBranch;
            dialog.mMainBranch = mainBranch;
            dialog.mCurrentBranch = currentBranch;
            dialog.mChangesetId = changesetId;
            dialog.mExplanation = explanation;
            dialog.mbAllowToChangeBaseBranch = allowToChangeBaseBranch;
            dialog.mProposedBranchName = proposedBranchName;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return mbAllowToChangeBaseBranch ?
                PlasticLocalization.Name.CreateChildBranchBasedOnTitle.GetString() :
                PlasticLocalization.Name.CreateChildBranchTitle.GetString();
        }

        protected override void BuildComponents()
        {
            if (mbAllowToChangeBaseBranch)
                AddComponents(CreateBranchSelectionArea());
            else
                SetExplanation(BuildExplanationText(mExplanation));

            AddComponents(
                CreateBranchNameArea(),
                CreateCommentsArea(),
                CreateSwitchToBranchArea());

            mCreateButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CreateButton.GetString(), CreateButtonAction);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mCreateButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mCreateButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddFillPanelInButtonsArea(mProgressControls);

            AddControlConsumingEnterKey(mCommentField);

            mNameField.schedule.Execute(() =>
            {
                mNameField.Focus();
                mNameField.SelectAll();
            });
        }

        void OnDisable()
        {
            if (mMainBranchRadioButton == null)
                return;

            mMainBranchRadioButton.UnregisterValueChangedCallback(
                MainBranchRadioButton_ValueChanged);
            mCurrentBranchRadioButton.UnregisterValueChangedCallback(
                CurrentBranchRadioButton_ValueChanged);
        }

        void MainBranchRadioButton_ValueChanged(ChangeEvent<bool> e)
        {
            if (!e.newValue)
                return;

            mSelectedBaseBranch = mMainBranch;
        }

        void CurrentBranchRadioButton_ValueChanged(ChangeEvent<bool> e)
        {
            if (!e.newValue)
                return;

            mSelectedBaseBranch = mCurrentBranch;
        }

        void CreateButtonAction()
        {
            BranchCreationValidation.AsyncValidation(
                GetBranchCreationData(), this, mProgressControls);
        }

        BranchCreationData GetBranchCreationData()
        {
            return new BranchCreationData(
                mRepSpec,
                mSelectedBaseBranch,
                mChangesetId,
                mNameField.value,
                mCommentField.value,
                null,
                mSwitchToBranchToggle.value);
        }

        VisualElement CreateBranchSelectionArea()
        {
            mMainBranchRadioButton = CreateBaseBranchRadioButton(mMainBranch);
            mCurrentBranchRadioButton = CreateBaseBranchRadioButton(mCurrentBranch);

            mMainBranchRadioButton.RegisterValueChangedCallback(
                MainBranchRadioButton_ValueChanged);
            mCurrentBranchRadioButton.RegisterValueChangedCallback(
                CurrentBranchRadioButton_ValueChanged);

            GroupBox result = CreateBaseBranchGroupBox();
            result.Add(mMainBranchRadioButton);
            result.Add(CreateBaseBranchExplanationLabel(
                PlasticLocalization.Name.CreateChildBranchBasedOnMainExplanation.GetString()));
            result.Add(mCurrentBranchRadioButton);
            result.Add(CreateBaseBranchExplanationLabel(
                PlasticLocalization.Name.CreateChildBranchBasedOnCurrentBranchExplanation
                    .GetString()));

            return result;
        }

        RadioButton CreateBaseBranchRadioButton(BranchInfo branch)
        {
            RadioButton result = new RadioButton();
            result.text = GetBranchName.FromFullBranchName(branch.Name);
            result.value = branch.Equals(mSelectedBaseBranch);
            result.focusable = false;
            result.style.marginLeft = BASE_BRANCH_RADIO_LEFT_MARGIN;
            result.style.marginTop = 0;
            result.style.fontSize = BASE_BRANCH_RADIO_FONT_SIZE;
            result.style.unityFontStyleAndWeight = FontStyle.Bold;
            return result;
        }

        VisualElement CreateBranchNameArea()
        {
            mNameField = ControlBuilder.TextField.CreateTextField();
            mNameField.value = mProposedBranchName ?? string.Empty;

            VisualElement result = EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.BranchNameEntry.GetString()),
                LABEL_WIDTH,
                mNameField);
            result.style.marginBottom = NAME_AREA_BOTTOM_MARGIN;
            return result;
        }

        VisualElement CreateCommentsArea()
        {
            mCommentField = ControlBuilder.TextField.CreateTextFieldMultiline();
            mCommentField.style.height = COMMENT_HEIGHT;

            Label label = new Label(PlasticLocalization.Name.CommentsEntry.GetString());
            label.style.alignSelf = Align.Center;

            return EntriesPacker.CreateEntriesHPanel(label, LABEL_WIDTH, mCommentField);
        }

        VisualElement CreateSwitchToBranchArea()
        {
            mSwitchToBranchToggle = ControlBuilder.Toggle.CreateToggle(
                PlasticLocalization.Name.SwitchToBranchCheckButton.GetString());
            mSwitchToBranchToggle.value = true;
            mSwitchToBranchToggle.style.marginTop = SWITCH_TO_BRANCH_TOP_MARGIN;
            mSwitchToBranchToggle.style.marginBottom =
                ControlBuilder.Margin.DIALOG_TOGGLE_BOTTOM + ControlBuilder.Margin.DEFAULT;

            return mSwitchToBranchToggle;
        }

        static BranchCreationData CreateBranch(
            EditorWindow parentWindow,
            RepositorySpec repSpec,
            BranchInfo baseBranch,
            BranchInfo mainBranch,
            BranchInfo currentBranch,
            long changesetId,
            string explanation,
            bool allowToChangeBaseBranch,
            string proposedBranchName)
        {
            CreateBranchDialog dialog = Create(
                repSpec,
                baseBranch,
                mainBranch,
                currentBranch,
                changesetId,
                explanation,
                allowToChangeBaseBranch,
                proposedBranchName);

            ResponseType response = dialog.ShowModal(parentWindow);

            BranchCreationData result = dialog.GetBranchCreationData();
            result.Result = response == ResponseType.Ok;
            return result;
        }

        static GroupBox CreateBaseBranchGroupBox()
        {
            GroupBox result = new GroupBox();
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = BRANCH_SELECTION_AREA_BOTTOM_MARGIN;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;
            return result;
        }

        static Label CreateBaseBranchExplanationLabel(string text)
        {
            Label result = new Label(text);
            result.style.marginLeft = BASE_BRANCH_EXPLANATION_LEFT_MARGIN;
            result.style.marginTop = BASE_BRANCH_EXPLANATION_TOP_MARGIN;
            result.style.marginBottom = BASE_BRANCH_EXPLANATION_BOTTOM_MARGIN;
            result.style.fontSize = BASE_BRANCH_EXPLANATION_FONT_SIZE;
            result.style.whiteSpace = WhiteSpace.Normal;
            return result;
        }

        static string BuildExplanationText(string explanation)
        {
            return string.Format("{0} {1}",
                PlasticLocalization.Name.CreateChildBranchExplanation.GetString(), explanation);
        }

        RadioButton mMainBranchRadioButton;
        RadioButton mCurrentBranchRadioButton;
        TextField mNameField;
        TextField mCommentField;
        Toggle mSwitchToBranchToggle;
        Button mCreateButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        RepositorySpec mRepSpec;
        BranchInfo mSelectedBaseBranch;
        BranchInfo mMainBranch;
        BranchInfo mCurrentBranch;
        long mChangesetId;
        string mExplanation;
        bool mbAllowToChangeBaseBranch;
        string mProposedBranchName;

        const float DIALOG_WIDTH = 710f;
        const float LABEL_WIDTH = 100f;
        const float COMMENT_HEIGHT = 100f;
        const float NAME_AREA_BOTTOM_MARGIN = 7f;
        const float SWITCH_TO_BRANCH_TOP_MARGIN = 10f;
        const float BRANCH_SELECTION_AREA_BOTTOM_MARGIN = 13f;
        const float BASE_BRANCH_RADIO_LEFT_MARGIN = 5f;
        const float BASE_BRANCH_RADIO_FONT_SIZE = 13f;
        const float BASE_BRANCH_EXPLANATION_LEFT_MARGIN = 26f;
        const float BASE_BRANCH_EXPLANATION_TOP_MARGIN = 4f;
        const float BASE_BRANCH_EXPLANATION_BOTTOM_MARGIN = 3f;
        const float BASE_BRANCH_EXPLANATION_FONT_SIZE = 10f;
    }
}
