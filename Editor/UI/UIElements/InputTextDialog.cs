using UnityEditor;
using UnityEngine.UIElements;

using PlasticGui;

namespace Unity.PlasticSCM.Editor.UI.UIElements
{
    internal class InputTextDialog : PlasticDialog
    {
        internal delegate void OkEventHandler(
            string text,
            IPlasticDialogCloser closer,
            ProgressControlsForDialogs progressControls);

        internal TextField NameEntry { get { return mNameEntry; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static InputTextDialogResult GetInputText(
            string title,
            string explanation,
            string labelText,
            string defaultValue,
            string okButtonText,
            OkEventHandler onOk,
            EditorWindow parentWindow,
            int width)
        {
            InputTextDialog dialog = Create(
                title,
                explanation,
                labelText,
                defaultValue,
                okButtonText,
                onOk,
                width);

            ResponseType dialogResult = dialog.ShowModal(parentWindow);

            InputTextDialogResult result = new InputTextDialogResult
            {
                Result = dialogResult == ResponseType.Ok,
                Text = dialog.mNameEntry.value
            };

            return result;
        }

        internal static InputTextDialog Create(
            string title,
            string explanation,
            string labelText,
            string defaultValue,
            string okButtonText,
            OkEventHandler onOk,
            int width)
        {
            InputTextDialog dialog = CreateInstance<InputTextDialog>();
            dialog.mTitle = title;
            dialog.mExplanation = explanation;
            dialog.mLabelText = labelText;
            dialog.mDefaultValue = defaultValue;
            dialog.mOkButtonText = okButtonText;
            dialog.mOnOk = onOk;
            dialog.mWidth = width;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return mWidth; }
        }

        protected override string GetTitle()
        {
            return mTitle;
        }

        protected override void BuildComponents()
        {
            if (!string.IsNullOrEmpty(mExplanation))
                SetExplanation(mExplanation);

            AddComponents(CreateInputArea());

            mOkButton = ControlBuilder.Button.CreateButton(
                mOkButtonText, OkButtonWithValidationAction);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mOkButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mOkButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            AddFillPanelInButtonsArea(mProgressControls);

            mNameEntry.schedule.Execute(() =>
            {
                mNameEntry.Focus();
                mNameEntry.SelectAll();
            });
        }

        VisualElement CreateInputArea()
        {
            Label label = new Label(mLabelText);
            label.style.marginLeft = ControlBuilder.Margin.DIALOG_PARAGRAPH_INDENT;
            label.style.marginRight = INPUT_LABEL_SEPARATION;

            mNameEntry = ControlBuilder.TextField.CreateTextField();
            mNameEntry.value = mDefaultValue;
            mNameEntry.style.flexGrow = 1;

            VisualElement inputArea = EntriesPacker.CreateHPanel(label, mNameEntry);
            inputArea.style.alignItems = Align.Center;

            return inputArea;
        }

        void OkButtonWithValidationAction()
        {
            mNameEntry.value = mNameEntry.value.Trim();
            mOnOk?.Invoke(mNameEntry.value, this, mProgressControls);
        }

        TextField mNameEntry;
        Button mOkButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        string mTitle;
        string mExplanation;
        string mLabelText;
        string mDefaultValue;
        string mOkButtonText;
        int mWidth;

        OkEventHandler mOnOk;

        const float INPUT_LABEL_SEPARATION = 10f;
    }

    internal class InputTextDialogResult
    {
        internal bool Result { get; set; }
        internal string Text { get; set; }
    }
}
