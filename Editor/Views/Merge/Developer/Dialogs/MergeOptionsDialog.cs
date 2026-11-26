using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Commands;
using Codice.Client.Common;
using Codice.CM.Client.Differences.Merge;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Merge;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.Merge.Developer.Dialogs
{
    internal class MergeOptionsDialog : PlasticDialog
    {
        internal RadioButton MergeBothRadioButton { get { return mMergeBothRadioButton; } }
        internal RadioButton MergeFromDestinationRadioButton
        {
            get { return mMergeFromDestinationRadioButton; }
        }
        internal RadioButton MergeFromSourceRadioButton
        {
            get { return mMergeFromSourceRadioButton; }
        }
        internal RadioButton OnlyOneRadioButton { get { return mOnlyOneRadioButton; } }
        internal RadioButton ForcedRadioButton { get { return mForcedRadioButton; } }
        internal Toggle IgnoreMergeTrackingToggle { get { return mIgnoreMergeTrackingToggle; } }
        internal Button MergeTrackingHelpButton { get { return mMergeTrackingHelpButton; } }
        internal RadioButton AutomaticAncestorRadioButton
        {
            get { return mAutomaticAncestorRadioButton; }
        }
        internal RadioButton ManualAncestorRadioButton
        {
            get { return mManualAncestorRadioButton; }
        }
        internal TextField AncestorField { get { return mAncestorField; } }
        internal Label AncestorExampleLabel { get { return mAncestorExampleLabel; } }
        internal Button SaveButton { get { return mSaveButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static bool MergeOptions(
            EditorWindow parentWindow,
            MergeDialogParameters mergeDialogParameters)
        {
            MergeOptionsDialog dialog = Create(mergeDialogParameters);

            return dialog.ShowModal(parentWindow) == ResponseType.Ok;
        }

        internal static MergeOptionsDialog Create(MergeDialogParameters parameters)
        {
            MergeOptionsDialog dialog = CreateInstance<MergeOptionsDialog>();
            dialog.mParameters = parameters;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.MergeOptionsTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(PlasticLocalization.Name.MergeOptionsExplanation.GetString());

            AddComponents(
                CreateSection(
                    PlasticLocalization.Name.MergeOptionsContributorsTitle.GetString(),
                    CreateMergeContributorsArea(),
                    FIRST_SECTION_TOP_MARGIN),
                CreateSection(
                    PlasticLocalization.Name.ConflictResolutionTitle.GetString(),
                    CreateConflictResolutionArea(),
                    SECTION_TOP_MARGIN),
                CreateSection(
                    PlasticLocalization.Name.MergeOptionSkipMergeTrackingTitle.GetString(),
                    CreateSkipMergeTrackingArea(),
                    SECTION_TOP_MARGIN),
                CreateSection(
                    PlasticLocalization.Name.MergeOptionAdvancedTitle.GetString(),
                    CreateAdvancedArea(),
                    SECTION_TOP_MARGIN));

            mSaveButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.SaveButton.GetString(), SaveButtonAction);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mSaveButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mSaveButton, mCancelButton });

            AddLeftPanelInButtonsArea(mProgressControls);

            SetEnabledStates(mParameters.IsRegularMerge());

            SetMergeOptions();

            UpdateAncestorControls();

            mManualAncestorRadioButton.RegisterValueChangedCallback(
                ManualAncestorRadioButton_ValueChanged);
        }

        void OnDisable()
        {
            if (mManualAncestorRadioButton == null)
                return;

            mManualAncestorRadioButton.UnregisterValueChangedCallback(
                ManualAncestorRadioButton_ValueChanged);
        }

        void ManualAncestorRadioButton_ValueChanged(ChangeEvent<bool> e)
        {
            UpdateAncestorControls();
        }

        void SaveButtonAction()
        {
            mParameters.SaveParameters(
                mMergeBothRadioButton.value,
                mMergeFromDestinationRadioButton.value,
                mMergeFromSourceRadioButton.value,
                mIgnoreMergeTrackingToggle.value,
                mOnlyOneRadioButton.value,
                mAutomaticAncestorRadioButton.value);

            if (mParameters.Strategy != MergeStrategy.Manual)
            {
                OkButtonAction();
                return;
            }

            MergeDialogValidation.AsyncValidation(
                mParameters,
                mAncestorField.value,
                this,
                mProgressControls);
        }

        void UpdateAncestorControls()
        {
            bool bIsManualAncestor = mManualAncestorRadioButton.value;
            bool bIsAncestorEditable = mParameters.IsRegularMerge() && bIsManualAncestor;

            mAncestorField.SetEnabled(bIsAncestorEditable);
            mAncestorExampleLabel.SetEnabled(bIsAncestorEditable);
            mAncestorExampleLabel.style.display = bIsManualAncestor ?
                DisplayStyle.Flex : DisplayStyle.None;
        }

        void SetEnabledStates(bool bIsRegularMerge)
        {
            mMergeFromDestinationRadioButton.SetEnabled(bIsRegularMerge);
            mMergeFromSourceRadioButton.SetEnabled(bIsRegularMerge);
            mIgnoreMergeTrackingToggle.SetEnabled(!bIsRegularMerge);
            mAutomaticAncestorRadioButton.SetEnabled(bIsRegularMerge);
            mManualAncestorRadioButton.SetEnabled(bIsRegularMerge);
        }

        void SetMergeOptions()
        {
            if (mParameters.Options == null)
                return;

            MergeDialogOptions mergeOptions = mParameters.Options;

            SetMergeContributorOptions(mergeOptions);
            mIgnoreMergeTrackingToggle.value = mergeOptions.IgnoreMergeTracking;
            SetConflictResolutionOptions(mergeOptions);
            SetResolutionStrategyOptions(mParameters);
        }

        void SetMergeContributorOptions(MergeDialogOptions mergeOptions)
        {
            switch (mergeOptions.Contributor)
            {
                case MergeContributorType.MergeContributors:
                {
                    mMergeBothRadioButton.value = true;
                    break;
                }
                case MergeContributorType.KeepDestination:
                {
                    mMergeFromDestinationRadioButton.value = true;
                    break;
                }
                case MergeContributorType.KeepSource:
                {
                    mMergeFromSourceRadioButton.value = true;
                    break;
                }
            }
        }

        void SetConflictResolutionOptions(MergeDialogOptions mergeOptions)
        {
            switch (mergeOptions.ResolutionType)
            {
                case MergeResolutionType.OnlyOne:
                {
                    mOnlyOneRadioButton.value = true;
                    break;
                }
                default:
                {
                    mForcedRadioButton.value = true;
                    break;
                }
            }
        }

        void SetResolutionStrategyOptions(MergeDialogParameters parameters)
        {
            if (parameters.Strategy == MergeStrategy.Manual && parameters.AncestorSpec != null)
            {
                mManualAncestorRadioButton.value = true;
                mAncestorField.value = parameters.AncestorSpec.csNumber.ToString();
                return;
            }

            mAutomaticAncestorRadioButton.value = true;
        }

        VisualElement CreateMergeContributorsArea()
        {
            mMergeBothRadioButton = CreateRadioButton(
                PlasticLocalization.Name.MergeOptionBoth.GetString(), null);
            mMergeFromDestinationRadioButton = CreateRadioButton(
                PlasticLocalization.Name.MergeOptionFromDestination.GetString(), null);
            mMergeFromSourceRadioButton = CreateRadioButton(
                PlasticLocalization.Name.MergeOptionFromSource.GetString(), null);

            return CreateRadioButtonsGroupBox(
                mMergeBothRadioButton,
                mMergeFromDestinationRadioButton,
                mMergeFromSourceRadioButton);
        }

        VisualElement CreateConflictResolutionArea()
        {
            mOnlyOneRadioButton = CreateRadioButton(
                PlasticLocalization.Name.ManualConflictResolution.GetString(),
                PlasticLocalization.Name.ManualConflictResolutionTooltip.GetString());
            mForcedRadioButton = CreateRadioButton(
                PlasticLocalization.Name.AutomaticConflictResolution.GetString(),
                PlasticLocalization.Name.AutomaticConflictResolutionTooltip.GetString());

            return CreateRadioButtonsGroupBox(mOnlyOneRadioButton, mForcedRadioButton);
        }

        VisualElement CreateSkipMergeTrackingArea()
        {
            mIgnoreMergeTrackingToggle = new Toggle();
            mIgnoreMergeTrackingToggle.text =
                PlasticLocalization.Name.MergeOptionSkipMergeTrackingExplanation.GetString();
            mIgnoreMergeTrackingToggle.focusable = false;
            mIgnoreMergeTrackingToggle.style.marginLeft = 0;
            mIgnoreMergeTrackingToggle.style.fontSize = OPTION_FONT_SIZE;
            SetOptionVerticalMargins(mIgnoreMergeTrackingToggle);
            mIgnoreMergeTrackingToggle.Q<Label>(className: Toggle.textUssClassName)
                .style.paddingLeft = CHECK_BOX_TEXT_LEFT_PADDING;

            mMergeTrackingHelpButton = ControlBuilder.Button.CreateImageButton(
                Images.GetInfoIcon(), null, ShowSkipMergeTrackingHelp);
            mMergeTrackingHelpButton.style.width = HELP_BUTTON_SIZE;
            mMergeTrackingHelpButton.style.height = HELP_BUTTON_SIZE;
            mMergeTrackingHelpButton.style.marginLeft = 0;
            mMergeTrackingHelpButton.style.paddingLeft = 0;
            mMergeTrackingHelpButton.style.paddingRight = 0;
            mMergeTrackingHelpButton.style.paddingTop = 0;
            mMergeTrackingHelpButton.style.paddingBottom = 0;

            Image helpIcon = mMergeTrackingHelpButton.Q<Image>();
            helpIcon.style.width = HELP_ICON_SIZE;
            helpIcon.style.height = HELP_ICON_SIZE;

            VisualElement result = EntriesPacker.CreateHPanel(
                mIgnoreMergeTrackingToggle, mMergeTrackingHelpButton);
            result.style.alignItems = Align.Center;
            result.style.marginTop = MERGE_TRACKING_ROW_TOP_MARGIN;
            result.style.marginBottom = MERGE_TRACKING_ROW_BOTTOM_MARGIN;
            return result;
        }

        VisualElement CreateAdvancedArea()
        {
            mAutomaticAncestorRadioButton = CreateRadioButton(
                PlasticLocalization.Name.MergeOptionAutomaticCalculateAncestor.GetString(), null);
            mManualAncestorRadioButton = CreateRadioButton(
                PlasticLocalization.Name.MergeOptionManualSpecifyAncestor.GetString(), null);
            mManualAncestorRadioButton.style.flexShrink = 0;
            mManualAncestorRadioButton.style.marginTop = 0;
            mManualAncestorRadioButton.style.marginBottom = 0;

            mAncestorField = new TextField();
            mAncestorField.style.width = ANCESTOR_FIELD_WIDTH;
            mAncestorField.style.height = ANCESTOR_FIELD_HEIGHT;
            mAncestorField.style.flexShrink = 0;
            mAncestorField.style.marginLeft = 0;
            mAncestorField.style.marginTop = 0;
            mAncestorField.style.marginBottom = 0;

            mAncestorExampleLabel = new Label(
                PlasticLocalization.Name.MergeOptionManualSpecifyAncestorExample.GetString());
            mAncestorExampleLabel.style.flexShrink = 1;

            VisualElement manualAncestorPanel = EntriesPacker.CreateHPanel(
                mManualAncestorRadioButton, mAncestorField, mAncestorExampleLabel);
            manualAncestorPanel.style.alignItems = Align.Center;
            manualAncestorPanel.style.marginTop = MANUAL_ANCESTOR_ROW_TOP_MARGIN;

            return CreateRadioButtonsGroupBox(mAutomaticAncestorRadioButton, manualAncestorPanel);
        }

        static void ShowSkipMergeTrackingHelp()
        {
            GuiMessage.ShowInformation(
                PlasticLocalization.Name.MergeOptionSkipMergeTrackingHelpTitle.GetString(),
                PlasticLocalization.Name.MergeOptionSkipMergeTrackingHelp.GetString());
        }

        static VisualElement CreateSection(string title, VisualElement content, float topMargin)
        {
            Label titleLabel = new Label(title);
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.fontSize = SECTION_TITLE_FONT_SIZE;
            titleLabel.style.whiteSpace = WhiteSpace.Normal;
            titleLabel.style.marginBottom = SECTION_TITLE_BOTTOM_MARGIN;

            content.style.marginLeft = SECTION_CONTENT_INDENT;

            VisualElement result = EntriesPacker.CreateVPanel(titleLabel, content);
            result.style.marginTop = topMargin;
            result.style.marginLeft = ControlBuilder.Margin.DIALOG_LABEL_INDENT;
            return result;
        }

        static RadioButton CreateRadioButton(string text, string tooltip)
        {
            RadioButton result = new RadioButton();
            result.text = text;
            result.tooltip = tooltip;
            result.focusable = false;
            result.style.marginLeft = RADIO_BUTTON_LEFT_MARGIN;
            result.style.fontSize = OPTION_FONT_SIZE;
            result.style.flexShrink = 1;
            SetOptionVerticalMargins(result);
            WrapText(result);
            return result;
        }

        static void SetOptionVerticalMargins(VisualElement option)
        {
            option.style.marginTop = OPTION_TOP_MARGIN;
            option.style.marginBottom = OPTION_BOTTOM_MARGIN;
        }

        static void WrapText(RadioButton radioButton)
        {
            radioButton.Q(className: BaseField<bool>.inputUssClassName).style.flexShrink = 1;

            Label text = radioButton.Q<Label>(className: RadioButton.textUssClassName);
            text.style.whiteSpace = WhiteSpace.Normal;
            text.style.flexShrink = 1;
            text.style.paddingLeft = RADIO_BUTTON_TEXT_LEFT_PADDING;
        }

        static GroupBox CreateRadioButtonsGroupBox(params VisualElement[] children)
        {
            GroupBox result = new GroupBox();
            result.style.marginLeft = 0;
            result.style.marginRight = 0;
            result.style.marginTop = 0;
            result.style.marginBottom = 0;
            result.style.paddingLeft = 0;
            result.style.paddingRight = 0;
            result.style.paddingTop = 0;
            result.style.paddingBottom = 0;

            foreach (VisualElement child in children)
                result.Add(child);

            return result;
        }

        RadioButton mMergeBothRadioButton;
        RadioButton mMergeFromDestinationRadioButton;
        RadioButton mMergeFromSourceRadioButton;
        RadioButton mOnlyOneRadioButton;
        RadioButton mForcedRadioButton;
        Toggle mIgnoreMergeTrackingToggle;
        Button mMergeTrackingHelpButton;
        RadioButton mAutomaticAncestorRadioButton;
        RadioButton mManualAncestorRadioButton;
        TextField mAncestorField;
        Label mAncestorExampleLabel;
        Button mSaveButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        MergeDialogParameters mParameters;

        const float DIALOG_WIDTH = 600f;
        const float FIRST_SECTION_TOP_MARGIN = 8f;
        const float SECTION_TOP_MARGIN = 5f;
        const float SECTION_TITLE_BOTTOM_MARGIN = 5f;
        const float SECTION_CONTENT_INDENT = 15f;
        const float SECTION_TITLE_FONT_SIZE = 13f;
        const float OPTION_FONT_SIZE = 12f;
        const float OPTION_TOP_MARGIN = 4f;
        const float OPTION_BOTTOM_MARGIN = 3f;
        const float RADIO_BUTTON_LEFT_MARGIN = 2f;
        const float RADIO_BUTTON_TEXT_LEFT_PADDING = 2f;
        const float CHECK_BOX_TEXT_LEFT_PADDING = 7f;
        const float MERGE_TRACKING_ROW_TOP_MARGIN = 1f;
        const float MERGE_TRACKING_ROW_BOTTOM_MARGIN = 1f;
        const float MANUAL_ANCESTOR_ROW_TOP_MARGIN = 4f;
        const float ANCESTOR_FIELD_WIDTH = 90f;
        const float ANCESTOR_FIELD_HEIGHT = 18f;
        const float HELP_BUTTON_SIZE = 22f;
        const float HELP_ICON_SIZE = 16f;
    }
}
