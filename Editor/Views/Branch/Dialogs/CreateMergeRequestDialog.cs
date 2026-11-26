using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.MergeRequest;
using PlasticGui.WorkspaceWindow.QueryViews.Branches;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.Views.Branches.Dialogs.Reviewers;
using Unity.PlasticSCM.Editor.Views.MergeRequests;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.Branches.Dialogs
{
    internal class CreateMergeRequestDialog :
        PlasticDialog,
        ExistingMergeRequestPanel.IActions
    {
        internal BranchDropDown SourceBranchDropDown { get { return mSourceBranchDropDown; } }
        internal BranchDropDown DestinationBranchDropDown
        {
            get { return mDestinationBranchDropDown; }
        }
        internal ExistingMergeRequestPanel ExistingMergeRequestPanel
        {
            get { return mExistingMergeRequestPanel; }
        }
        internal TextField TitleField { get { return mTitleField; } }
        internal TextField DescriptionField { get { return mDescriptionField; } }
        internal ReviewersPanel ReviewersPanel { get { return mReviewersPanel; } }
        internal SplitButton CreateButton { get { return mCreateButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static void CreateMergeRequest(
            EditorWindow parentWindow,
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            BranchInfo sourceBranch,
            IWorkspaceWindow workspaceWindow,
            ILaunchCodeReviewWindow codeReviewWindowLauncher,
            IBranchResolver branchResolver,
            Action<MergeRequestCreationData> createAction)
        {
            CreateMergeRequestDialog dialog = Create(
                wkInfo,
                repSpec,
                sourceBranch,
                workspaceWindow,
                codeReviewWindowLauncher,
                branchResolver,
                createAction);

            dialog.Show(parentWindow);
        }

        internal static CreateMergeRequestDialog Create(
            WorkspaceInfo wkInfo,
            RepositorySpec repSpec,
            BranchInfo sourceBranch,
            IWorkspaceWindow workspaceWindow,
            ILaunchCodeReviewWindow codeReviewWindowLauncher,
            IBranchResolver branchResolver,
            Action<MergeRequestCreationData> createAction)
        {
            CreateMergeRequestDialog dialog = CreateInstance<CreateMergeRequestDialog>();
            dialog.mWkInfo = wkInfo;
            dialog.mRepSpec = repSpec;
            dialog.mSourceBranch = sourceBranch;
            dialog.mWorkspaceWindow = workspaceWindow;
            dialog.mCodeReviewWindowLauncher = codeReviewWindowLauncher;
            dialog.mBranchResolver = branchResolver;
            dialog.mCreateAction = createAction;
            return dialog;
        }

        internal MergeRequestCreationData BuildCreationData()
        {
            MergeRequestCreationData result = new MergeRequestCreationData();
            result.SourceBranch = mSourceBranch;
            result.DestinationBranch = mDestinationBranchDropDown.SelectedBranch;
            result.Title = mTitleField.value.Trim();
            result.Description = mDescriptionField.value;
            result.Reviewers = mReviewersPanel.Reviewers;
            result.IsDraft = mbCreateAsDraft;
            return result;
        }

        internal override void OkButtonAction()
        {
            MergeRequestCreationData data = BuildCreationData();

            base.OkButtonAction();

            mCreateAction(data);
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.CreateMergeRequestDialogTitle.GetString();
        }

        protected override void BuildComponents()
        {
            AddComponents(
                CreateBranchesArea(),
                CreateExistingMergeRequestPanel(),
                CreateTitleArea(),
                CreateDescriptionArea(),
                CreateReviewersArea());

            mCreateButton = ControlBuilder.Button.CreateSplitButton(
                PlasticLocalization.Name.CreateMergeRequestButton.GetString(),
                CreateButton_Clicked,
                PopulateCreateMenu);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mCreateButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[]
                {
                    mCreateButton, mSourceBranchDropDown, mDestinationBranchDropDown
                },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddLeftPanelInButtonsArea(mProgressControls);

            AddControlConsumingEnterKey(mSourceBranchDropDown);
            AddControlConsumingEnterKey(mDestinationBranchDropDown);
            AddControlConsumingEnterKey(mExistingMergeRequestPanel);
            AddControlConsumingEnterKey(mDescriptionField);
            AddControlConsumingEnterKey(mReviewersPanel);

            mSourceBranchDropDown.SetForSource(mWkInfo, mSourceBranch);

            mLastAutoGeneratedTitle = mTitleField.value;

            AddCurrentUserAsReviewerIfNotOwner();

            mTitleField.schedule.Execute(() =>
            {
                mTitleField.Focus();
                mTitleField.SelectAll();
            });

            LoadAncestorBranches();
        }

        void OnDisable()
        {
            if (mSourceBranchDropDown == null)
                return;

            mSourceBranchDropDown.OnDisable();
            mDestinationBranchDropDown.OnDisable();
            mExistingMergeRequestPanel.OnDisable();
            mReviewersPanel.OnDisable();
            mCreateButton.OnDisable();
        }

        void ExistingMergeRequestPanel.IActions.OnViewMergeRequestClicked()
        {
            if (mExistingMergeRequest == null)
                return;

            mCodeReviewWindowLauncher.Show(
                mWkInfo,
                mRepSpec,
                mExistingMergeRequest,
                mSourceBranch,
                bShowReviewChangesTab: false);
        }

        void ExistingMergeRequestPanel.IActions.OnCloseMergeRequestClicked()
        {
            ReviewInfo existingMergeRequest = mExistingMergeRequest;
            if (existingMergeRequest == null)
                return;

            GuiMessage.GuiMessageResponseButton confirmation = GuiMessage.ShowQuestion(
                PlasticLocalization.Name.CloseExistingMergeRequestConfirmationTitle.GetString(),
                PlasticLocalization.Name.CloseExistingMergeRequestConfirmationMessage.GetString(
                    existingMergeRequest.Title),
                PlasticLocalization.Name.CloseExistingMergeRequestConfirmButton.GetString(),
                PlasticLocalization.Name.CancelButton.GetString(),
                null,
                GuiMessage.GuiMessageType.Warning);

            if (confirmation != GuiMessage.GuiMessageResponseButton.Positive)
                return;

            CloseExistingMergeRequest(existingMergeRequest);
        }

        void AddCurrentUserAsReviewerIfNotOwner()
        {
            SEID currentUser = PlasticGui.Plastic.API.GetRemoteSeidForServer(mRepSpec.Server);

            if (currentUser.Equals(mSourceBranch.Owner))
                return;

            mReviewersPanel.AddReviewer(currentUser);
        }

        void SourceBranchSelected(BranchInfo newSourceBranch)
        {
            if (newSourceBranch.Id == mSourceBranch.Id)
                return;

            mSourceBranch = newSourceBranch;

            if (mTitleField.value == mLastAutoGeneratedTitle)
            {
                string newAutoTitle = BuildReviewInfo.GetTitle.FromBranch(
                    newSourceBranch, isMergeRequest: true);
                mTitleField.value = newAutoTitle;
                mLastAutoGeneratedTitle = newAutoTitle;
            }

            LoadAncestorBranches();
        }

        void CreateButton_Clicked()
        {
            IProgressControls progressControls = mProgressControls;

            if (string.IsNullOrWhiteSpace(mTitleField.value))
            {
                progressControls.ShowError(
                    PlasticLocalization.Name.MergeRequestTitleEmpty.GetString());
                return;
            }

            if (mSourceBranch.IsMainBranch())
            {
                progressControls.ShowError(
                    PlasticLocalization.Name.SourceBranchCannotBeMainBranch.GetString());
                return;
            }

            BranchInfo destinationBranch = mDestinationBranchDropDown.SelectedBranch;

            if (destinationBranch == null)
            {
                progressControls.ShowError(
                    PlasticLocalization.Name.DestinationBranchNotSelected.GetString());
                return;
            }

            if (mSourceBranch.Id == destinationBranch.Id)
            {
                progressControls.ShowError(
                    PlasticLocalization.Name.SourceAndDestinationBranchesEqual.GetString());
                return;
            }

            OkButtonAction();
        }

        void PopulateCreateMenu(DropdownMenu menu)
        {
            menu.AppendAction(
                PlasticLocalization.Name.CreateMergeRequestButton.GetString(),
                action => SetCreateAsDraft(false),
                action => mbCreateAsDraft ?
                    DropdownMenuAction.Status.Normal :
                    DropdownMenuAction.Status.Checked);

            menu.AppendAction(
                PlasticLocalization.Name.CreateDraftMergeRequestButton.GetString(),
                action => SetCreateAsDraft(true),
                action => mbCreateAsDraft ?
                    DropdownMenuAction.Status.Checked :
                    DropdownMenuAction.Status.Normal);
        }

        void SetCreateAsDraft(bool bAsDraft)
        {
            mbCreateAsDraft = bAsDraft;
            mCreateButton.MainButton.text = bAsDraft ?
                PlasticLocalization.Name.CreateDraftMergeRequestButton.GetString() :
                PlasticLocalization.Name.CreateMergeRequestButton.GetString();
        }

        void CloseExistingMergeRequest(ReviewInfo mergeRequest)
        {
            CreateMergeRequestDialogOperations.CloseExistingMergeRequest(
                mRepSpec,
                mergeRequest,
                mWorkspaceWindow,
                mProgressControls,
                afterClosedAction: () =>
                {
                    mExistingMergeRequest = null;
                    SetCreateButtonEnabled(true, disabledTooltip: null);

                    mExistingMergeRequestPanel.ShowMergeRequestClosedSuccess(mergeRequest);
                },
                afterFailedAction: () => SetCreateButtonEnabled(
                    false,
                    PlasticLocalization.Name.CreateDisabledExistingMergeRequestTooltip
                        .GetString()));
        }

        void LoadAncestorBranches()
        {
            CreateMergeRequestDialogOperations.LoadAncestorBranches(
                mRepSpec,
                mSourceBranch,
                mBranchResolver,
                mProgressControls,
                getCurrentSourceBranch: () => mSourceBranch,
                afterLoadedAction: (ancestors, topLevelBranchId) =>
                {
                    mDestinationBranchDropDown.SetForDestination(
                        mSourceBranch.Id, ancestors, topLevelBranchId);

                    CheckExistingMergeRequestForBranches();
                },
                afterFailedAction: () => SetCreateButtonEnabled(false, disabledTooltip: null));
        }

        void CheckExistingMergeRequestForBranches()
        {
            BranchInfo destinationBranch = mDestinationBranchDropDown.SelectedBranch;

            mExistingMergeRequestPanel.Hide();
            mExistingMergeRequest = null;
            SetCreateButtonEnabled(false, disabledTooltip: null);

            if (destinationBranch == null)
                return;

            CreateMergeRequestDialogOperations.FindExistingMergeRequest(
                mRepSpec,
                mSourceBranch,
                destinationBranch,
                mProgressControls,
                getCurrentSourceBranch: () => mSourceBranch,
                getSelectedDestinationBranch: () => mDestinationBranchDropDown.SelectedBranch,
                afterFoundAction: (foundReviewInfo, bIsActive) =>
                {
                    mExistingMergeRequest = foundReviewInfo;
                    SetCreateButtonEnabled(
                        !bIsActive,
                        PlasticLocalization.Name.CreateDisabledExistingMergeRequestTooltip
                            .GetString());

                    if (foundReviewInfo == null)
                    {
                        mExistingMergeRequestPanel.Hide();
                        return;
                    }

                    if (bIsActive)
                    {
                        mExistingMergeRequestPanel.ShowActiveMergeRequestWarning(
                            foundReviewInfo);
                        return;
                    }

                    mExistingMergeRequestPanel.ShowInactiveMergeRequestInfo(foundReviewInfo);
                },
                afterFailedAction: () => SetCreateButtonEnabled(false, disabledTooltip: null));
        }

        void SetCreateButtonEnabled(bool bEnabled, string disabledTooltip)
        {
            mCreateButton.SetEnabled(bEnabled);
            mCreateButton.tooltip = bEnabled ? null : disabledTooltip;
        }

        VisualElement CreateBranchesArea()
        {
            mSourceBranchDropDown = new BranchDropDown(mRepSpec, SourceBranchSelected);
            mSourceBranchDropDown.style.flexGrow = 1;

            Label arrow = new Label(BRANCHES_ARROW);
            arrow.style.alignSelf = Align.Center;
            arrow.style.marginLeft = ControlBuilder.Margin.DEFAULT;
            arrow.style.marginRight = ControlBuilder.Margin.DEFAULT;

            VisualElement sourceRow = EntriesPacker.CreateHPanel(mSourceBranchDropDown, arrow);

            VisualElement sourceArea = EntriesPacker.CreateVPanel(
                CreateAreaLabel(PlasticLocalization.Name.SourceBranchLabel.GetString()),
                sourceRow);

            mDestinationBranchDropDown = new BranchDropDown(
                mRepSpec,
                branch => CheckExistingMergeRequestForBranches());

            VisualElement destinationArea = EntriesPacker.CreateVPanel(
                CreateAreaLabel(PlasticLocalization.Name.DestinationBranchLabel.GetString()),
                mDestinationBranchDropDown);

            foreach (VisualElement area in new[] { sourceArea, destinationArea })
            {
                area.style.flexGrow = 1;
                area.style.flexShrink = 1;
                area.style.flexBasis = 0;
                area.style.minWidth = 0;
            }

            return EntriesPacker.CreateHPanel(sourceArea, destinationArea);
        }

        VisualElement CreateExistingMergeRequestPanel()
        {
            mExistingMergeRequestPanel = new ExistingMergeRequestPanel(this);
            return mExistingMergeRequestPanel;
        }

        VisualElement CreateTitleArea()
        {
            mTitleField = ControlBuilder.TextField.CreateTextField();
            mTitleField.value = BuildReviewInfo.GetTitle.FromBranch(
                mSourceBranch, isMergeRequest: true);

            return CreateLabeledArea(
                PlasticLocalization.Name.MergeRequestTitleLabel.GetString(), mTitleField);
        }

        VisualElement CreateDescriptionArea()
        {
            mDescriptionField = ControlBuilder.TextField.CreateTextFieldMultiline();
            mDescriptionField.style.height = DESCRIPTION_HEIGHT;
            mDescriptionField.textEdition.placeholder =
                PlasticLocalization.Name.MergeRequestDescriptionPlaceholder.GetString();

            return CreateLabeledArea(
                PlasticLocalization.Name.MergeRequestDescriptionLabel.GetString(),
                mDescriptionField);
        }

        VisualElement CreateReviewersArea()
        {
            mReviewersPanel = new ReviewersPanel(mRepSpec.Server);
            mReviewersPanel.style.marginTop = ControlBuilder.Margin.DEFAULT;
            return mReviewersPanel;
        }

        static VisualElement CreateLabeledArea(string labelText, VisualElement control)
        {
            Label label = CreateAreaLabel(labelText);
            label.style.marginTop = ControlBuilder.Margin.DEFAULT;

            return EntriesPacker.CreateVPanel(label, control);
        }

        static Label CreateAreaLabel(string text)
        {
            Label result = new Label(text);
            result.style.marginBottom = 2;
            return result;
        }

        BranchDropDown mSourceBranchDropDown;
        BranchDropDown mDestinationBranchDropDown;
        ExistingMergeRequestPanel mExistingMergeRequestPanel;
        TextField mTitleField;
        TextField mDescriptionField;
        ReviewersPanel mReviewersPanel;
        SplitButton mCreateButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        WorkspaceInfo mWkInfo;
        RepositorySpec mRepSpec;
        BranchInfo mSourceBranch;
        IWorkspaceWindow mWorkspaceWindow;
        ILaunchCodeReviewWindow mCodeReviewWindowLauncher;
        IBranchResolver mBranchResolver;
        Action<MergeRequestCreationData> mCreateAction;

        ReviewInfo mExistingMergeRequest;
        string mLastAutoGeneratedTitle = string.Empty;
        bool mbCreateAsDraft;

        const float DIALOG_WIDTH = 720f;
        const float DESCRIPTION_HEIGHT = 100f;
        const string BRANCHES_ARROW = "→";
    }
}
