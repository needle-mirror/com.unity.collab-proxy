using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;
using Codice.CM.Common;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Attributes;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;
using Unity.PlasticSCM.Editor.UnityInternals.UnityEditor.UIElements;

using DropDownTextField = Unity.PlasticSCM.Editor.UI.UIElements.DropDownTextField;

namespace Unity.PlasticSCM.Editor.Views.Attributes
{
    internal class ApplyAttributeView :
        VisualElement,
        ApplyAttributeDialogOperations.IApplyAttributeDialog
    {
        internal interface IDialogLayout
        {
            void ApplyMarkdownLayout();
            void ApplyPlainLayout();
        }

        internal Button AttributeNameButton { get { return mAttributeNameButton; } }
        internal Label AttributeNameLabel { get { return mAttributeNameLabel; } }
        internal Button NewAttributeButton { get { return mNewAttributeButton; } }
        internal DropDownTextField AttributeValueField { get { return mAttributeValueField; } }
        internal TextField AttributeValueMarkdownField { get { return mAttributeValueMarkdownField; } }
        internal MarkdownAttributeValueEditor MarkdownValueEditor { get { return mMarkdownValueEditor; } }

        internal string SelectedAttributeName { get { return mSelectedAttributeName; } }

        internal ApplyAttributeView(
            RepositorySpec repSpec,
            AttributeRealizationInfo attributeToEdit,
            bool bIsMarkdownMode,
            Button newAttributeButton,
            IProgressControls progressControls,
            IDialogLayout dialogLayout)
        {
            mRepSpec = repSpec;
            mAttributeToEdit = attributeToEdit;
            mbIsMarkdownMode = bIsMarkdownMode;
            mNewAttributeButton = newAttributeButton;
            mProgressControls = progressControls;
            mDialogLayout = dialogLayout;

            BuildComponents();

            RegisterEvents();
        }

        internal void LoadAttributeToEdit()
        {
            AddAttribute(new AttributeInfo()
            {
                Name = mAttributeToEdit.AttributeName,
                FIdAcl = mAttributeToEdit.IdAttribute
            });
        }

        internal void FocusValueField()
        {
            if (!mbIsMarkdownMode)
            {
                TextField valueField = mAttributeValueField.TextField;
                valueField.schedule.Execute(() => valueField.Focus());
                return;
            }

            mAttributeValueMarkdownField.schedule.Execute(FocusMarkdownFieldAtTheEnd);
        }

        internal void OnDisable()
        {
            UnRegisterEvents();

            mAttributeValueField.OnDisable();
            mMarkdownValueEditor.OnDisable();
        }

        internal string GetCurrentValue()
        {
            return mbIsMarkdownMode ?
                mAttributeValueMarkdownField.value :
                mAttributeValueField.TextField.value;
        }

        void ApplyAttributeDialogOperations.IApplyAttributeDialog.AddAttribute(
            AttributeInfo attrInfo)
        {
            AddAttribute(attrInfo);
        }

        void ApplyAttributeDialogOperations.IApplyAttributeDialog.FillAttributes(IList attributes)
        {
            mAttributeNames = new List<string>();

            foreach (AttributeInfo attribute in attributes)
                mAttributeNames.Add(attribute.Name);

            if (attributes.Count == 0)
                return;

            SelectAttributeName(((AttributeInfo)attributes[0]).Name);
        }

        void ApplyAttributeDialogOperations.IApplyAttributeDialog.FillValues(IList values)
        {
            List<string> attributeValues = new List<string>();

            foreach (string value in values)
                attributeValues.Add(value);

            mAttributeValueField.FillItems(attributeValues);

            if (mAttributeToEdit != null)
            {
                if (mbIsMarkdownMode)
                    ShowMarkdownValue(mAttributeToEdit.Value);
                else
                    mAttributeValueField.TextField.value = mAttributeToEdit.Value;
                return;
            }

            if (values.Count == 1 && MarkdownDetector.IsMarkdown((string)values[0]))
            {
                ShowMarkdownValue((string)values[0]);
                return;
            }

            ShowPlainValue();

            if (values.Count > 0)
                mAttributeValueField.TextField.value = (string)values[0];
        }

        void RegisterEvents()
        {
            mAttributeNameButton.clicked += AttributeNameButton_Clicked;

            mAttributeValueField.TextField.RegisterCallback<KeyDownEvent>(
                ValueField_KeyDown, TrickleDown.TrickleDown);
            mAttributeValueField.TextField.RegisterCallback<ExecuteCommandEvent>(
                ValueField_ExecuteCommand, TrickleDown.TrickleDown);
        }

        void UnRegisterEvents()
        {
            mAttributeNameButton.clicked -= AttributeNameButton_Clicked;

            mAttributeValueField.TextField.UnregisterCallback<KeyDownEvent>(
                ValueField_KeyDown, TrickleDown.TrickleDown);
            mAttributeValueField.TextField.UnregisterCallback<ExecuteCommandEvent>(
                ValueField_ExecuteCommand, TrickleDown.TrickleDown);
        }

        void ValueField_KeyDown(KeyDownEvent e)
        {
            if (!KeyboardEvents.MatchesShortcut(e, GetPlasticShortcut.ForPaste()))
                return;

            if (!TryShowPastedMarkdownValue())
                return;

            e.imguiEvent?.Use();
            e.StopPropagation();
        }

        void ValueField_ExecuteCommand(ExecuteCommandEvent e)
        {
            if (e.commandName != PASTE_COMMAND_NAME)
                return;

            if (!TryShowPastedMarkdownValue())
                return;

            e.StopPropagation();
        }

        bool TryShowPastedMarkdownValue()
        {
            string pastedText = GUIUtility.systemCopyBuffer;

            if (!MarkdownDetector.IsMarkdown(pastedText))
                return false;

            if (pastedText.Length > ArgumentsCheck.DB_SIZE_ATTRIBUTE_VALUE_FIELD)
                pastedText = pastedText.Substring(
                    0, ArgumentsCheck.DB_SIZE_ATTRIBUTE_VALUE_FIELD);

            ShowMarkdownValue(pastedText);
            return true;
        }

        void AttributeNameButton_Clicked()
        {
            BuildAttributeNamesMenu().DoDisplayEditorMenu(
                mAttributeNameButton.worldBound, mAttributeNameButton);
        }

        void AddAttribute(AttributeInfo attrInfo)
        {
            mAttributeNames.Add(attrInfo.Name);

            SelectAttributeName(attrInfo.Name);
        }

        void SelectAttributeName(string attributeName)
        {
            mSelectedAttributeName = attributeName;
            mAttributeNameLabel.text = attributeName;

            ApplyAttributeDialogOperations.GetValuesForAttribute(
                mRepSpec, attributeName, mProgressControls, this);
        }

        void ShowMarkdownValue(string value)
        {
            bool bWasMarkdownMode = mbIsMarkdownMode;

            mbIsMarkdownMode = true;

            mAttributeValueField.style.display = DisplayStyle.None;
            mMarkdownValueEditor.style.display = DisplayStyle.Flex;
            mAttributeValueMarkdownField.SetValueWithoutNotify(value);

            mMarkdownValueEditor.UpdatePreview(value);

            if (!bWasMarkdownMode)
                mDialogLayout.ApplyMarkdownLayout();

            FocusValueField();
        }

        void FocusMarkdownFieldAtTheEnd()
        {
            mAttributeValueMarkdownField.Focus();

            int end = mAttributeValueMarkdownField.value.Length;
            mAttributeValueMarkdownField.SelectRange(end, end);
        }

        void ShowPlainValue()
        {
            bool bWasMarkdownMode = mbIsMarkdownMode;

            mbIsMarkdownMode = false;

            mMarkdownValueEditor.style.display = DisplayStyle.None;
            mAttributeValueField.style.display = DisplayStyle.Flex;

            if (!bWasMarkdownMode)
                return;

            mDialogLayout.ApplyPlainLayout();

            FocusValueField();
        }

        DropdownMenu BuildAttributeNamesMenu()
        {
            DropdownMenu result = new DropdownMenu();

            foreach (string attributeName in mAttributeNames)
            {
                result.AppendAction(
                    UnityMenuItem.EscapedAmpersand(UnityMenuItem.EscapedText(attributeName)),
                    action => SelectAttributeName(attributeName));
            }

            return result;
        }

        void BuildComponents()
        {
            mAttributeNameLabel = new Label();
            mAttributeNameLabel.style.flexGrow = 1;
            mAttributeNameLabel.style.flexShrink = 1;
            mAttributeNameLabel.style.minWidth = 0;
            mAttributeNameLabel.style.marginLeft = 0;
            mAttributeNameLabel.style.paddingLeft = 0;
            mAttributeNameLabel.style.whiteSpace = WhiteSpace.NoWrap;
            mAttributeNameLabel.style.overflow = Overflow.Hidden;
            mAttributeNameLabel.style.textOverflow = TextOverflow.Ellipsis;
            mAttributeNameLabel.style.unityTextAlign = TextAnchor.MiddleLeft;

            VisualElement arrow = new VisualElement();
            arrow.AddToClassList(Styles.DROPDOWN_ARROW_CLASS_NAME);
            arrow.style.marginLeft = ControlBuilder.Margin.DEFAULT;

            mAttributeNameButton = new Button();
            mAttributeNameButton.style.flexDirection = FlexDirection.Row;
            mAttributeNameButton.style.alignItems = Align.Center;
            mAttributeNameButton.style.flexShrink = 1;
            mAttributeNameButton.style.minWidth = 0;
            mAttributeNameButton.style.marginLeft = 0;
            mAttributeNameButton.Add(mAttributeNameLabel);
            mAttributeNameButton.Add(arrow);
            mAttributeNameButton.SetEnabled(mAttributeToEdit == null);

            mNewAttributeButton.style.marginRight = 0;
            mNewAttributeButton.style.display = mAttributeToEdit == null ?
                DisplayStyle.Flex : DisplayStyle.None;

            mAttributeValueField = ControlBuilder.TextField.CreateDropDownTextField(
                item => { });
            mAttributeValueField.TextField.maxLength =
                ArgumentsCheck.DB_SIZE_ATTRIBUTE_VALUE_FIELD;
            mAttributeValueField.style.display = mbIsMarkdownMode ?
                DisplayStyle.None : DisplayStyle.Flex;

            mAttributeValueMarkdownField = ControlBuilder.TextField.CreateTextFieldMultiline();
            mAttributeValueMarkdownField.textSelection.selectAllOnFocus = false;
            mAttributeValueMarkdownField.textSelection.selectAllOnMouseUp = false;
            mAttributeValueMarkdownField.maxLength =
                ArgumentsCheck.DB_SIZE_ATTRIBUTE_VALUE_FIELD;

            VisualElement valueContainer = new VisualElement();
            valueContainer.style.flexShrink = 1;
            valueContainer.style.minWidth = 0;
            valueContainer.Add(mAttributeValueField);

            Add(EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.AttributeNameLabel.GetString()),
                LABEL_WIDTH,
                mAttributeNameButton,
                mNewAttributeButton));

            VisualElement valuePanel = EntriesPacker.CreateEntriesHPanel(
                new Label(PlasticLocalization.Name.AttributeValueLabel.GetString()),
                LABEL_WIDTH,
                valueContainer);

            Add(valuePanel);

            mMarkdownValueEditor = new MarkdownAttributeValueEditor(
                mAttributeValueMarkdownField);
            mMarkdownValueEditor.style.display = mbIsMarkdownMode ?
                DisplayStyle.Flex : DisplayStyle.None;

            valueContainer.style.alignSelf = Align.Stretch;
            valueContainer.Add(mMarkdownValueEditor);
            valuePanel.style.flexGrow = 1;
            style.flexGrow = 1;
        }

        Button mAttributeNameButton;
        Label mAttributeNameLabel;
        DropDownTextField mAttributeValueField;
        TextField mAttributeValueMarkdownField;
        MarkdownAttributeValueEditor mMarkdownValueEditor;

        bool mbIsMarkdownMode;
        string mSelectedAttributeName;
        List<string> mAttributeNames = new List<string>();

        readonly RepositorySpec mRepSpec;
        readonly AttributeRealizationInfo mAttributeToEdit;
        readonly Button mNewAttributeButton;
        readonly IProgressControls mProgressControls;
        readonly IDialogLayout mDialogLayout;

        const float LABEL_WIDTH = 100f;
        const string PASTE_COMMAND_NAME = "Paste";
    }
}
