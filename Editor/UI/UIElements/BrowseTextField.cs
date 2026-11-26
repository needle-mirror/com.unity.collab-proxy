using System;

using UnityEngine.UIElements;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class BrowseTextField : VisualElement
    {
        internal TextField TextField { get { return mTextField; } }
        internal Button BrowseButton { get { return mBrowseButton; } }

        internal BrowseTextField(Func<string, string> browseFunc)
        {
            mBrowseFunc = browseFunc;

            mTextField = ControlBuilder.TextField.CreateTextField();
            Add(mTextField);

            mBrowseButton = BuildBrowseButton();
            mTextField.Add(mBrowseButton);

            RegisterBrowseButtonEvents();
        }

        internal void OnDisable()
        {
            UnRegisterBrowseButtonEvents();
        }

        void RegisterBrowseButtonEvents()
        {
            mBrowseButton.RegisterCallback<ClickEvent>(BrowseButton_OnClick);
        }

        void UnRegisterBrowseButtonEvents()
        {
            mBrowseButton.UnregisterCallback<ClickEvent>(BrowseButton_OnClick);
        }

        void BrowseButton_OnClick(ClickEvent evt)
        {
            string browsedValue = mBrowseFunc(mTextField.value);

            if (browsedValue == null)
                return;

            mTextField.value = browsedValue;
        }

        static Button BuildBrowseButton()
        {
            Button result = new Button();
            result.text = BROWSE_BUTTON_TEXT;
            Styles.BrowseTextField.ApplyBrowseButtonStyle(result);

            return result;
        }

        readonly TextField mTextField;
        readonly Button mBrowseButton;
        readonly Func<string, string> mBrowseFunc;

        const string BROWSE_BUTTON_TEXT = "...";
    }
}
