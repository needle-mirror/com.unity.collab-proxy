using System;
using System.Collections.Generic;

using UnityEngine.UIElements;

using Unity.PlasticSCM.Editor.UnityInternals.UnityEditor.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class DropDownTextField : VisualElement
    {
        internal TextField TextField { get { return mTextField; } }
        internal Button DropDownButton { get { return mDropDownButton; } }

        internal DropDownTextField(
            Action<string> itemSelectedAction,
            Action<string> enterKeyAction = null)
        {
            mItemSelectedAction = itemSelectedAction;
            mEnterKeyAction = enterKeyAction;

            mTextField = ControlBuilder.TextField.CreateTextField();
            Styles.DropDownTextField.ApplyTextFieldStyle(mTextField);
            Add(mTextField);

            mText = mTextField.Q(className: TextField.inputUssClassName).Q<TextElement>();
            Styles.DropDownTextField.ApplyUnfocusedTextStyle(mText);

            mDropDownButton = BuildDropDownButton();
            mTextField.Add(mDropDownButton);

            RegisterTextFieldEvents();
            RegisterEvents();
        }

        internal void FillItems(IList<string> items)
        {
            mItems = new List<string>(items);
        }

        internal void OnEnable()
        {
            RegisterTextFieldEvents();
            RegisterEvents();
        }

        internal void OnDisable()
        {
            UnRegisterTextFieldEvents();
            UnRegisterEvents();
        }

        void RegisterTextFieldEvents()
        {
            mTextField.RegisterCallback<FocusInEvent>(TextField_OnFocusIn);
            mTextField.RegisterCallback<FocusOutEvent>(TextField_OnFocusOut);
        }

        void UnRegisterTextFieldEvents()
        {
            mTextField.UnregisterCallback<FocusInEvent>(TextField_OnFocusIn);
            mTextField.UnregisterCallback<FocusOutEvent>(TextField_OnFocusOut);
        }

        void RegisterEvents()
        {
            mDropDownButton.RegisterCallback<ClickEvent>(DropDownButton_OnClick);
            mTextField.RegisterCallback<KeyDownEvent>(
                TextField_OnKeyDown, TrickleDown.TrickleDown);
        }

        void UnRegisterEvents()
        {
            mDropDownButton.UnregisterCallback<ClickEvent>(DropDownButton_OnClick);
            mTextField.UnregisterCallback<KeyDownEvent>(
                TextField_OnKeyDown, TrickleDown.TrickleDown);
        }

        void TextField_OnFocusIn(FocusInEvent evt)
        {
            Styles.DropDownTextField.ApplyFocusedTextStyle(mText);
        }

        void TextField_OnFocusOut(FocusOutEvent evt)
        {
            Styles.DropDownTextField.ApplyUnfocusedTextStyle(mText);
        }

        void DropDownButton_OnClick(ClickEvent evt)
        {
            BuildMenu().DoDisplayEditorMenu(mTextField.worldBound, mTextField);
        }

        void TextField_OnKeyDown(KeyDownEvent evt)
        {
            if (mEnterKeyAction == null || !KeyboardEvents.IsEnterPressed(evt))
                return;

            mEnterKeyAction(mTextField.value);
        }

        DropdownMenu BuildMenu()
        {
            DropdownMenu result = new DropdownMenu();

            foreach (string item in mItems)
            {
                result.AppendAction(
                    GetMenuItemText(item),
                    action => SelectItem(item));
            }

            return result;
        }

        void SelectItem(string item)
        {
            mTextField.value = item;
            mItemSelectedAction(item);
        }

        static string GetMenuItemText(string item)
        {
            return UnityMenuItem.EscapedAmpersand(UnityMenuItem.EscapedText(item));
        }

        static Button BuildDropDownButton()
        {
            Button result = new Button();
            Styles.DropDownTextField.ApplyDropDownButtonStyle(result);

            Image icon = new Image();
            icon.image = Images.GetDropDownIcon();
            icon.pickingMode = PickingMode.Ignore;
            result.Add(icon);

            return result;
        }

        List<string> mItems = new List<string>();

        readonly TextField mTextField;
        readonly TextElement mText;
        readonly Button mDropDownButton;
        readonly Action<string> mEnterKeyAction;
        readonly Action<string> mItemSelectedAction;
    }
}
