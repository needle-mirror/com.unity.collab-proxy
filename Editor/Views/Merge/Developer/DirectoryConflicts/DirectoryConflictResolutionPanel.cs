using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.BaseCommands.Merge;
using Codice.CM.Common.Merge;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Merge;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

namespace Unity.PlasticSCM.Editor.Views.Merge.Developer.DirectoryConflicts
{
    internal class DirectoryConflictResolutionPanel : VisualElement
    {
        internal Button ResolveDirectoryConflictButton
        {
            get { return mResolveDirectoryConflictButton; }
        }
        internal List<RadioButton> RadioButtons { get { return mRadioButtons; } }
        internal TextField RenameTextField { get { return mRenameTextField; } }
        internal VisualElement ErrorPanel { get { return mErrorPanel; } }
        internal Label ErrorLabel { get { return mErrorLabel; } }
        internal Toggle ApplyActionForNextConflictsToggle
        {
            get { return mApplyActionForNextConflictsToggle; }
        }

        internal DirectoryConflictResolutionPanel(
            MergeChangeInfo conflict,
            DirectoryConflictUserInfo conflictUserInfo,
            DirectoryConflictAction[] conflictActions,
            int pendingConflictsCount,
            ConflictResolutionState state,
            Action<MergeChangeInfo> resolveConflictAction)
        {
            mConflict = conflict;
            mState = state;
            mResolveConflictAction = resolveConflictAction;

            BuildComponents(conflictUserInfo, conflictActions, pendingConflictsCount);

            RegisterEvents();

            UpdateControls();
        }

        internal void OnEnable()
        {
            RegisterEvents();
        }

        internal void OnDisable()
        {
            UnRegisterEvents();
        }

        internal void UpdateControlsEnablement(bool isEnabled)
        {
            mIsEnabled = isEnabled;

            UpdateControls();
        }

        void RegisterEvents()
        {
            foreach (RadioButton radioButton in mRadioButtons)
                radioButton.RegisterValueChangedCallback(RadioButton_ValueChanged);

            if (mRenameTextField != null)
                mRenameTextField.RegisterValueChangedCallback(RenameTextField_ValueChanged);

            if (mApplyActionForNextConflictsToggle != null)
                mApplyActionForNextConflictsToggle.RegisterValueChangedCallback(
                    ApplyActionForNextConflictsToggle_ValueChanged);
        }

        void UnRegisterEvents()
        {
            foreach (RadioButton radioButton in mRadioButtons)
                radioButton.UnregisterValueChangedCallback(RadioButton_ValueChanged);

            if (mRenameTextField != null)
                mRenameTextField.UnregisterValueChangedCallback(RenameTextField_ValueChanged);

            if (mApplyActionForNextConflictsToggle != null)
                mApplyActionForNextConflictsToggle.UnregisterValueChangedCallback(
                    ApplyActionForNextConflictsToggle_ValueChanged);
        }

        void ResolveDirectoryConflictButton_Click()
        {
            mResolveConflictAction(mConflict);
        }

        void RadioButton_ValueChanged(ChangeEvent<bool> evt)
        {
            if (!evt.newValue)
                return;

            mState.ResolveAction = (DirectoryConflictResolveActions)
                ((VisualElement)evt.target).userData;

            UpdateControls();
        }

        void RenameTextField_ValueChanged(ChangeEvent<string> evt)
        {
            mState.RenameValue = evt.newValue;

            UpdateControls();
        }

        void ApplyActionForNextConflictsToggle_ValueChanged(ChangeEvent<bool> evt)
        {
            mState.IsApplyActionsForNextConflictsChecked = evt.newValue;
        }

        void UpdateControls()
        {
            bool isRenameAction = IsRenameAction(mState);

            string errorMessage;
            bool isValidResolution = IsValidResolution(
                mState, mConflict.DirectoryConflict, out errorMessage);

            mResolveDirectoryConflictButton.SetEnabled(mIsEnabled && isValidResolution);

            foreach (RadioButton radioButton in mRadioButtons)
                radioButton.SetEnabled(mIsEnabled);

            UpdateRenameControls(isRenameAction, errorMessage);
            UpdateApplyActionForNextConflictsToggle(isRenameAction);
        }

        void UpdateRenameControls(bool isRenameAction, string errorMessage)
        {
            if (mRenameTextField == null)
                return;

            mRenameTextField.SetEnabled(mIsEnabled && isRenameAction);

            mErrorLabel.text = errorMessage;
            mErrorPanel.SetVisible(!string.IsNullOrEmpty(errorMessage));
        }

        void UpdateApplyActionForNextConflictsToggle(bool isRenameAction)
        {
            if (mApplyActionForNextConflictsToggle == null)
                return;

            mApplyActionForNextConflictsToggle.SetEnabled(mIsEnabled && !isRenameAction);

            if (!isRenameAction)
                return;

            mState.IsApplyActionsForNextConflictsChecked = false;
            mApplyActionForNextConflictsToggle.SetValueWithoutNotify(false);
        }

        void BuildComponents(
            DirectoryConflictUserInfo conflictUserInfo,
            DirectoryConflictAction[] conflictActions,
            int pendingConflictsCount)
        {
            style.paddingLeft = PANEL_HORIZONTAL_PADDING;
            style.paddingRight = PANEL_HORIZONTAL_PADDING;
            style.paddingTop = PANEL_TOP_PADDING;
            style.paddingBottom = PANEL_BOTTOM_PADDING;
            style.flexShrink = 0;

            Add(BuildHeader(conflictUserInfo.ConflictTitle));
            Add(BuildExplanationLabel(conflictUserInfo.ConflictExplanation));
            Add(BuildSourceAndDestinationPanel(
                conflictUserInfo.SourceOperation,
                conflictUserInfo.DestinationOperation));
            Add(BuildResolutionOptionsPanel(conflictActions));

            if (pendingConflictsCount == 0)
                return;

            Add(BuildApplyActionForNextConflictsToggle(pendingConflictsCount));
        }

        VisualElement BuildHeader(string conflictTitle)
        {
            Label titleLabel = new Label(conflictTitle);
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.fontSize = TITLE_FONT_SIZE;

            mResolveDirectoryConflictButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.ResolveDirectoryConflict.GetString(),
                ResolveDirectoryConflictButton_Click);
            Styles.Button.ApplyActionButtonStyle(mResolveDirectoryConflictButton);
            mResolveDirectoryConflictButton.style.marginLeft = RESOLVE_BUTTON_LEFT_MARGIN;
            mResolveDirectoryConflictButton.style.flexShrink = 0;

            VisualElement result = EntriesPacker.CreateHPanel(
                titleLabel, mResolveDirectoryConflictButton);
            result.style.alignItems = Align.Center;

            return result;
        }

        VisualElement BuildResolutionOptionsPanel(DirectoryConflictAction[] conflictActions)
        {
            Label chooseOptionLabel = new Label(
                PlasticLocalization.Name.ResolveDirectoryConflictChooseOption.GetString());

            GroupBox radioButtonsGroupBox = CreateRadioButtonsGroupBox();
            radioButtonsGroupBox.style.marginLeft = RADIO_BUTTONS_INDENT;
            radioButtonsGroupBox.style.marginTop = RADIO_BUTTONS_TOP_MARGIN;

            foreach (DirectoryConflictAction action in conflictActions)
                radioButtonsGroupBox.Add(BuildActionRow(action));

            VisualElement result = EntriesPacker.CreateVPanel(
                chooseOptionLabel, radioButtonsGroupBox);
            result.style.marginTop = OPTIONS_TOP_MARGIN;

            return result;
        }

        VisualElement BuildActionRow(DirectoryConflictAction action)
        {
            RadioButton radioButton = new RadioButton();
            radioButton.text = action.ActionText;
            radioButton.userData = action.ActionKind;
            radioButton.focusable = false;
            radioButton.value = action.ActionKind == mState.ResolveAction;
            radioButton.style.marginTop = 0;
            radioButton.style.marginBottom = 0;
            radioButton.Q<Label>(className: RadioButton.textUssClassName)
                .style.marginLeft = 0;

            mRadioButtons.Add(radioButton);

            if (action.ActionKind != DirectoryConflictResolveActions.Rename)
                return CreateActionRow(radioButton);

            mRenameTextField = ControlBuilder.TextField.CreateTextField();
            mRenameTextField.style.marginLeft = 0;
            mRenameTextField.style.marginRight = 0;
            mRenameTextField.value = mState.RenameValue;
            mRenameTextField.style.width = RENAME_TEXT_FIELD_WIDTH;
            mRenameTextField.style.flexShrink = 0;

            mErrorPanel = BuildErrorPanel();

            return CreateActionRow(radioButton, mRenameTextField, mErrorPanel);
        }

        VisualElement BuildErrorPanel()
        {
            Image icon = new Image();
            icon.image = Images.GetWarnIcon();
            icon.scaleMode = ScaleMode.ScaleToFit;
            icon.style.width = WARNING_ICON_SIZE;
            icon.style.height = WARNING_ICON_SIZE;
            icon.style.flexShrink = 0;

            mErrorLabel = new Label();
            mErrorLabel.style.whiteSpace = WhiteSpace.NoWrap;

            VisualElement result = EntriesPacker.CreateHPanel(icon, mErrorLabel);
            result.style.alignItems = Align.Center;
            result.style.marginLeft = ERROR_PANEL_LEFT_MARGIN;

            return result;
        }

        Toggle BuildApplyActionForNextConflictsToggle(int pendingConflictsCount)
        {
            mApplyActionForNextConflictsToggle = ControlBuilder.Toggle.CreateToggle(
                GetApplyActionForNextConflictsText(pendingConflictsCount));
            mApplyActionForNextConflictsToggle.value =
                mState.IsApplyActionsForNextConflictsChecked;
            mApplyActionForNextConflictsToggle.style.marginTop = APPLY_TOGGLE_TOP_MARGIN;
            mApplyActionForNextConflictsToggle.style.marginBottom = APPLY_TOGGLE_BOTTOM_MARGIN;
            mApplyActionForNextConflictsToggle.style.marginLeft = 0;

            return mApplyActionForNextConflictsToggle;
        }

        static VisualElement CreateActionRow(params VisualElement[] children)
        {
            VisualElement result = EntriesPacker.CreateHPanel(children);
            result.style.height = ACTION_ROW_HEIGHT;
            result.style.alignItems = Align.Center;

            return result;
        }

        static Label BuildExplanationLabel(string conflictExplanation)
        {
            Label result = new Label(conflictExplanation);
            result.style.whiteSpace = WhiteSpace.Normal;
            result.style.marginTop = EXPLANATION_TOP_MARGIN;

            return result;
        }

        static VisualElement BuildSourceAndDestinationPanel(
            string sourceOperation,
            string destinationOperation)
        {
            VisualElement titlesPanel = EntriesPacker.CreateVPanel(
                CreateOperationLabel(PlasticLocalization.Name.Source.GetString(), FontStyle.Bold),
                CreateOperationLabel(
                    PlasticLocalization.Name.Destination.GetString(), FontStyle.Bold));
            titlesPanel.style.flexShrink = 0;

            VisualElement operationsPanel = EntriesPacker.CreateVPanel(
                CreateOperationLabel(sourceOperation, FontStyle.Normal),
                CreateOperationLabel(destinationOperation, FontStyle.Normal));
            operationsPanel.style.flexShrink = 1;

            VisualElement result = EntriesPacker.CreateHPanel(
                titlesPanel, operationsPanel);
            result.style.marginTop = SOURCE_AND_DESTINATION_TOP_MARGIN;
            result.style.marginLeft = SOURCE_AND_DESTINATION_INDENT;

            return result;
        }

        static Label CreateOperationLabel(string text, FontStyle fontStyle)
        {
            Label result = new Label(text);
            result.style.unityFontStyleAndWeight = fontStyle;
            result.style.paddingTop = OPERATION_LABEL_VERTICAL_PADDING;
            result.style.paddingBottom = OPERATION_LABEL_VERTICAL_PADDING;

            return result;
        }

        static GroupBox CreateRadioButtonsGroupBox()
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

            return result;
        }

        static bool IsRenameAction(ConflictResolutionState state)
        {
            return state.ResolveAction == DirectoryConflictResolveActions.Rename;
        }

        static bool IsValidResolution(
            ConflictResolutionState state,
            DirectoryConflict conflict,
            out string errorMessage)
        {
            if (!IsRenameAction(state))
            {
                errorMessage = string.Empty;
                return true;
            }

            return IsValidName(state.RenameValue, conflict, out errorMessage);
        }

        static bool IsValidName(
            string name,
            DirectoryConflict conflict,
            out string errorMessage)
        {
            if (string.IsNullOrEmpty(name))
            {
                errorMessage = PlasticLocalization.Name.InputItemNameMessage.GetString();
                return false;
            }

            if (name == DirectoryConflictResolutionInfo.GetOldItemName(conflict))
            {
                errorMessage = PlasticLocalization.Name
                    .ProvideDifferentItemNameForRenameResolution.GetString();
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        static string GetApplyActionForNextConflictsText(int pendingConflictsCount)
        {
            if (pendingConflictsCount > 1)
                return PlasticLocalization.Name.ApplyActionForNextConflictsCheckButtonPlural
                    .GetString(pendingConflictsCount);

            return PlasticLocalization.Name.ApplyActionForNextConflictsCheckButtonSingular
                .GetString();
        }

        Button mResolveDirectoryConflictButton;
        TextField mRenameTextField;
        VisualElement mErrorPanel;
        Label mErrorLabel;
        Toggle mApplyActionForNextConflictsToggle;
        bool mIsEnabled = true;

        readonly List<RadioButton> mRadioButtons = new List<RadioButton>();
        readonly MergeChangeInfo mConflict;
        readonly ConflictResolutionState mState;
        readonly Action<MergeChangeInfo> mResolveConflictAction;

        const int PANEL_HORIZONTAL_PADDING = 4;
        const int PANEL_TOP_PADDING = 2;
        const int PANEL_BOTTOM_PADDING = 10;
        const int TITLE_FONT_SIZE = 13;
        const int RESOLVE_BUTTON_LEFT_MARGIN = 10;
        const int EXPLANATION_TOP_MARGIN = 7;
        const int SOURCE_AND_DESTINATION_TOP_MARGIN = 8;
        const int SOURCE_AND_DESTINATION_INDENT = 21;
        const int OPERATION_LABEL_VERTICAL_PADDING = 1;
        const int OPTIONS_TOP_MARGIN = 12;
        const int RADIO_BUTTONS_INDENT = 19;
        const int RADIO_BUTTONS_TOP_MARGIN = 3;
        const int ACTION_ROW_HEIGHT = 22;
        const int RENAME_TEXT_FIELD_WIDTH = 250;
        const int WARNING_ICON_SIZE = 16;
        const int ERROR_PANEL_LEFT_MARGIN = 5;
        const int APPLY_TOGGLE_TOP_MARGIN = 5;
        const int APPLY_TOGGLE_BOTTOM_MARGIN = 3;
    }
}
