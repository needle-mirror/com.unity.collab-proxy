using System;

using UnityEditor;
using UnityEngine.UIElements;

using PlasticGui;
using PlasticGui.WorkspaceWindow.Items;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges.Dialogs
{
    internal class FilterRulesConfirmationDialog : PlasticDialog
    {
        internal TextField RulesField { get { return mRulesField; } }
        internal Toggle ApplyRulesToAllWorkspacesToggle
        {
            get { return mApplyRulesToAllWorkspacesToggle; }
        }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }

        internal static FilterRulesConfirmationData AskForConfirmation(
            string[] rules,
            bool isAddOperation,
            bool isApplicableToAllWorkspaces,
            EditorWindow parentWindow)
        {
            FilterRulesConfirmationDialog dialog = Create(
                rules, isAddOperation, isApplicableToAllWorkspaces);

            ResponseType dialogResult = dialog.ShowModal(parentWindow);

            FilterRulesConfirmationData result = new FilterRulesConfirmationData(
                dialog.mApplyRulesToAllWorkspacesToggle.value, dialog.GetRules());

            result.Result = dialogResult == ResponseType.Ok;
            return result;
        }

        internal static FilterRulesConfirmationDialog Create(
            string[] rules,
            bool isAddOperation,
            bool isApplicableToAllWorkspaces)
        {
            FilterRulesConfirmationDialog dialog =
                CreateInstance<FilterRulesConfirmationDialog>();
            dialog.mRules = rules;
            dialog.mbIsAddOperation = isAddOperation;
            dialog.mbIsApplicableToAllWorkspaces = isApplicableToAllWorkspaces;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.FilterRulesConfirmationTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(mbIsAddOperation ?
                PlasticLocalization.Name.FilterRulesConfirmationAddMessage.GetString() :
                PlasticLocalization.Name.FilterRulesConfirmationRemoveMessage.GetString());

            AddComponents(
                CreateRulesField(),
                CreateApplyRulesToAllWorkspacesToggle());

            mOkButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.OkButton.GetString(), OkButtonAction);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mOkButton, mCancelButton);

            AddControlConsumingEnterKey(mRulesField);
        }

        VisualElement CreateRulesField()
        {
            mRulesField = new TextField();
            mRulesField.multiline = true;
            mRulesField.value = GetRulesText(mRules);
            mRulesField.textSelection.selectAllOnFocus = false;
            mRulesField.textSelection.selectAllOnMouseUp = false;
            mRulesField.verticalScrollerVisibility = ScrollerVisibility.Auto;
            mRulesField.style.height = RULES_FIELD_HEIGHT;

            return mRulesField;
        }

        VisualElement CreateApplyRulesToAllWorkspacesToggle()
        {
            mApplyRulesToAllWorkspacesToggle = new Toggle();
            mApplyRulesToAllWorkspacesToggle.text =
                PlasticLocalization.Name.ApplyRulesToAllWorkspaceCheckButton.GetString();
            mApplyRulesToAllWorkspacesToggle.style.display = mbIsApplicableToAllWorkspaces ?
                DisplayStyle.Flex : DisplayStyle.None;

            return mApplyRulesToAllWorkspacesToggle;
        }

        string[] GetRules()
        {
            if (string.IsNullOrEmpty(mRulesField.value))
                return new string[0];

            return mRulesField.value.Split(
                new string[] { "\r\n", "\n" }, StringSplitOptions.None);
        }

        static string GetRulesText(string[] rules)
        {
            if (rules == null)
                return string.Empty;

            return string.Join(Environment.NewLine, rules)
                 + Environment.NewLine;
        }

        TextField mRulesField;
        Toggle mApplyRulesToAllWorkspacesToggle;
        Button mOkButton;
        Button mCancelButton;

        string[] mRules;
        bool mbIsAddOperation;
        bool mbIsApplicableToAllWorkspaces;

        const float DIALOG_WIDTH = 520f;
        const float RULES_FIELD_HEIGHT = 221f;
    }
}
