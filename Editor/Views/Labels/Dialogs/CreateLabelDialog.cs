using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.QueryViews.Labels;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.Changesets;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.Labels.Dialogs
{
    internal class CreateLabelDialog : PlasticDialog
    {
        internal TextField NameField { get { return mNameField; } }
        internal TextField CommentField { get { return mCommentField; } }
        internal Label ChangesetIdLabel { get { return mChangesetIdLabel; } }
        internal Button ChooseButton { get { return mChooseButton; } }
        internal Toggle LabelAllXlinksToggle { get { return mLabelAllXlinksToggle; } }
        internal Toggle SwitchToLabelToggle { get { return mSwitchToLabelToggle; } }
        internal Button CreateButton { get { return mCreateButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }
        internal ChangesetExplorerView ChangesetExplorer { get { return mChangesetExplorerView; } }
        internal Button ChangesetOkButton { get { return mChangesetOkButton; } }
        internal Button ChangesetBackButton { get { return mChangesetBackButton; } }

        internal long ChangesetId { get { return mChangesetId; } }

        internal static LabelCreationData CreateLabel(
            EditorWindow parentWindow,
            WorkspaceInfo wkInfo)
        {
            RepositorySpec repSpec = PlasticGui.Plastic.API.GetRepositorySpec(wkInfo);
            long currentChangesetId =
                PlasticGui.Plastic.API.GetCurrentChangesetOnWorkspace(wkInfo);

            CreateLabelDialog dialog = Create(wkInfo, repSpec, currentChangesetId);

            ResponseType response = dialog.ShowModal(parentWindow);

            LabelCreationData result = dialog.GetResultData();
            result.Result = response == ResponseType.Ok;
            return result;
        }

        internal static CreateLabelDialog Create(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            long changesetId)
        {
            CreateLabelDialog dialog = CreateInstance<CreateLabelDialog>();
            dialog.mWkInfo = wkInfo;
            dialog.mRepSpec = repSpec;
            dialog.mChangesetId = changesetId;
            return dialog;
        }

        internal void SetChangesetId(long changesetId)
        {
            mChangesetId = changesetId;
            mChangesetIdLabel.text = changesetId.ToString();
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
            SetExplanation(PlasticLocalization.Name.CreateLabelExplanation.GetString());

            AddComponents(
                CreateLabelNameArea(),
                CreateCommentsArea(),
                CreateChangesetArea(),
                CreateCheckButtonsArea());

            mCreateButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CreateButton.GetString(), CreateLabelButtonAction);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mCreateButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mCreateButton, mCancelButton, mChooseButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);
            AddFillPanelInButtonsArea(mProgressControls);

            AddControlConsumingEnterKey(mCommentField);

            mNameField.schedule.Execute(() =>
            {
                mNameField.Focus();
                mNameField.SelectAll();
            });
        }

        protected override void OnClosed()
        {
            mChangesetExplorerView?.OnDisable();
        }

        VisualElement CreateLabelNameArea()
        {
            mNameField = ControlBuilder.TextField.CreateTextField();

            return EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.LabelNameEntry.GetString()),
                LABEL_WIDTH,
                mNameField);
        }

        VisualElement CreateCommentsArea()
        {
            mCommentField = ControlBuilder.TextField.CreateTextFieldMultiline();
            mCommentField.style.height = COMMENT_HEIGHT;

            return EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.CommentsEntry.GetString()),
                LABEL_WIDTH,
                mCommentField);
        }

        VisualElement CreateChangesetArea()
        {
            mChangesetIdLabel = new Label(mChangesetId.ToString());

            mChooseButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.ChooseMessage.GetString(), ShowChangesetExplorer);

            return EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.ChangesetToLabelEntry.GetString()),
                LABEL_WIDTH,
                mChangesetIdLabel,
                mChooseButton);
        }

        VisualElement CreateCheckButtonsArea()
        {
            mLabelAllXlinksToggle = ControlBuilder.Toggle.CreateToggle(
                PlasticLocalization.Name.LabelAllXlinksCheckButton.GetString());

            mSwitchToLabelToggle = ControlBuilder.Toggle.CreateToggle(
                PlasticLocalization.Name.SwitchToLabelCheckButton.GetString());

            VisualElement panel = new VisualElement();
            panel.Add(mLabelAllXlinksToggle);
            panel.Add(mSwitchToLabelToggle);

            return panel;
        }

        LabelCreationData GetResultData()
        {
            mResultData = new LabelCreationData(
                mRepSpec,
                mChangesetId,
                mNameField.value,
                mCommentField.value,
                mSwitchToLabelToggle.value,
                mLabelAllXlinksToggle.value,
                (mResultData != null) ? mResultData.XlinksToLabel : null);

            return mResultData;
        }

        void CreateLabelButtonAction()
        {
            LabelCreationValidation.AsyncValidation(
                GetResultData(), this, mProgressControls);
        }

        void SelectChangesetAction()
        {
            ChangesetInfo changesetInfo = mChangesetExplorerView.GetSelectedChangeset();

            if (changesetInfo == null)
                return;

            SetChangesetId(changesetInfo.ChangesetId);

            ShowForm();
        }

        void ShowChangesetExplorer()
        {
            if (mExplorerContainer == null)
                BuildExplorer();

            DialogPanel.style.display = DisplayStyle.None;
            mExplorerContainer.style.display = DisplayStyle.Flex;

            SetWindowFixedSize(new Vector2(DIALOG_WIDTH, EXPLORER_HEIGHT));

            SetTitle(PlasticLocalization.Name.AvailableChangesets.GetString());

            mChangesetExplorerView.schedule.Execute(mChangesetExplorerView.FocusTable);
        }

        void ShowForm()
        {
            mExplorerContainer.style.display = DisplayStyle.None;
            DialogPanel.style.display = DisplayStyle.Flex;

            SetTitle(PlasticLocalization.Name.CreateLabelTitle.GetString());
        }

        void BuildExplorer()
        {
            mChangesetOkButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.OkButton.GetString(), SelectChangesetAction);
            mChangesetBackButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.BackButton.GetString(), ShowForm);

            mChangesetExplorerView = new ChangesetExplorerView(
                mWkInfo, mChangesetOkButton, SelectChangesetAction);

            mExplorerContainer = BuildExplorerContainer();
            rootVisualElement.Add(mExplorerContainer);

            RegisterKeyDownCallback(OnExplorerKeyDown);

            mChangesetExplorerView.Refresh();
        }

        VisualElement BuildExplorerContainer()
        {
            VisualElement container = new VisualElement();
            container.style.flexGrow = 1;
            container.style.paddingTop = ControlBuilder.Margin.DIALOG_PADDING;
            container.style.paddingBottom = ControlBuilder.Margin.DIALOG_PADDING;
            container.style.paddingLeft = ControlBuilder.Margin.DIALOG_PADDING;
            container.style.paddingRight = ControlBuilder.Margin.DIALOG_PADDING;

            Label explanation = ControlBuilder.Label.CreateParagraphLabel(
                PlasticLocalization.Name.SelectChangesetBelow.GetString());

            ProgressControlsForDialogs progressControls = mChangesetExplorerView.ProgressControls;
            progressControls.style.marginRight = ControlBuilder.Margin.DEFAULT;
            progressControls.style.overflow = Overflow.Hidden;

            VisualElement progressPanel = new VisualElement();
            progressPanel.style.flexGrow = 1;
            progressPanel.style.flexShrink = 1;
            progressPanel.style.flexBasis = 0;
            progressPanel.style.minWidth = 1;
            progressPanel.Add(progressControls);

            VisualElement buttonsRow = EntriesPacker.CreateHPanel(progressPanel);
            buttonsRow.style.alignItems = Align.FlexEnd;
            AddButtons(buttonsRow, mChangesetOkButton, mChangesetBackButton);

            container.Add(explanation);
            container.Add(mChangesetExplorerView);
            container.Add(buttonsRow);

            return container;
        }

        void OnExplorerKeyDown(KeyDownEvent e)
        {
            if (mExplorerContainer.resolvedStyle.display == DisplayStyle.None)
                return;

            if (e.keyCode == KeyCode.Return ||
                e.keyCode == KeyCode.KeypadEnter)
            {
                if (mChangesetOkButton.enabledInHierarchy)
                    SelectChangesetAction();

                e.StopPropagation();
                return;
            }

            if (e.keyCode == KeyCode.Escape)
            {
                ShowForm();
                e.StopPropagation();
            }
        }

        TextField mNameField;
        TextField mCommentField;
        Label mChangesetIdLabel;
        Button mChooseButton;
        Toggle mLabelAllXlinksToggle;
        Toggle mSwitchToLabelToggle;
        Button mCreateButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        ChangesetExplorerView mChangesetExplorerView;
        Button mChangesetOkButton;
        Button mChangesetBackButton;
        VisualElement mExplorerContainer;

        LabelCreationData mResultData;
        long mChangesetId;

        WorkspaceInfo mWkInfo;
        RepositorySpec mRepSpec;

        const float DIALOG_WIDTH = 710f;
        const float EXPLORER_HEIGHT = 480f;
        const float LABEL_WIDTH = 150f;
        const float COMMENT_HEIGHT = 100f;
    }
}
