using System;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Commands;
using Codice.Client.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views
{
    internal class ShelvePendingChangesQuestionerBuilder :
        IShelvePendingChangesQuestionerBuilder
    {
        internal ShelvePendingChangesQuestionerBuilder(EditorWindow window)
            : this(() => window)
        {
        }

        internal ShelvePendingChangesQuestionerBuilder(IGetUVCSWindow window)
            : this(window.Get)
        {
        }

        ShelvePendingChangesQuestionerBuilder(Func<EditorWindow> windowFunc)
        {
            mWindowFunc = windowFunc;
        }

        public IShelvePendingChangesQuestioner Get()
        {
            return new ShelvePendingChangesQuestioner(mWindowFunc());
        }

        readonly Func<EditorWindow> mWindowFunc;
    }

    internal class ShelvePendingChangesQuestioner : IShelvePendingChangesQuestioner
    {
        internal ShelvePendingChangesQuestioner(EditorWindow window)
        {
            mWindow = window;
        }

        ShelvePendingChangesAction IShelvePendingChangesQuestioner.ShelvePendingChanges(
            string srcObject,
            string dstObject,
            bool canBringPendingChanges,
            bool warnOverwriteExistingShelves)
        {
            ShelvePendingChangesAction result = ShelvePendingChangesAction.Cancel;

            GUIActionRunner.RunGUIAction(() =>
            {
                result = ShelvePendingChangesDialog.ConfirmContinue(
                    mWindow,
                    srcObject,
                    dstObject,
                    canBringPendingChanges,
                    warnOverwriteExistingShelves);
            });

            return result;
        }

        readonly EditorWindow mWindow;
    }

    internal class ShelvePendingChangesDialog : PlasticDialog
    {
        internal RadioButton LeaveChangesRadioButton { get { return mLeaveChangesRadioButton; } }
        internal RadioButton BringChangesRadioButton { get { return mBringChangesRadioButton; } }
        internal RadioButton DiscardChangesRadioButton { get { return mDiscardChangesRadioButton; } }
        internal Label LeaveChangesExplanationLabel { get { return mLeaveChangesExplanationLabel; } }
        internal Label BringChangesExplanationLabel { get { return mBringChangesExplanationLabel; } }
        internal Label DiscardChangesExplanationLabel { get { return mDiscardChangesExplanationLabel; } }
        internal Label OverwriteWarningLabel { get { return mOverwriteWarningLabel; } }
        internal Button SwitchButton { get { return mSwitchButton; } }
        internal Button CancelButton { get { return mCancelButton; } }

        internal static ShelvePendingChangesAction ConfirmContinue(
            EditorWindow window,
            string srcObject,
            string dstObject,
            bool canBringPendingChanges,
            bool warnOverwriteExistingShelves)
        {
            ShelvePendingChangesDialog dialog = Create(
                srcObject,
                dstObject,
                canBringPendingChanges,
                warnOverwriteExistingShelves);

            if (dialog.ShowModal(window) != ResponseType.Ok)
                return ShelvePendingChangesAction.Cancel;

            return dialog.mShelvePendingChangesAction;
        }

        internal static ShelvePendingChangesDialog Create(
            string srcObject,
            string dstObject,
            bool canBringPendingChanges,
            bool warnOverwriteExistingShelves)
        {
            ShelvePendingChangesDialog dialog = CreateInstance<ShelvePendingChangesDialog>();
            dialog.mSrcObject = srcObject;
            dialog.mDstObject = dstObject;
            dialog.mbCanBringPendingChanges = canBringPendingChanges;
            dialog.mbWarnOverwriteExistingShelves = warnOverwriteExistingShelves;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.ShelveAndSwitchDialogTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(PlasticLocalization.Name.ShelveAndSwitchExplanation.GetString());

            mLeaveChangesRadioButton = CreateOptionRadioButton(
                PlasticLocalization.Name.LeaveChangesButton.GetString(mSrcObject));
            mLeaveChangesRadioButton.value = true;

            mLeaveChangesExplanationLabel = CreateOptionExplanationLabel(
                PlasticLocalization.Name.LeaveChangesExplanation.GetString());

            mBringChangesRadioButton = CreateOptionRadioButton(
                PlasticLocalization.Name.BringChangesButton.GetString(mDstObject));
            mBringChangesRadioButton.style.marginTop = OPTIONS_SPACING;
            mBringChangesRadioButton.SetEnabled(mbCanBringPendingChanges);

            mBringChangesExplanationLabel = CreateOptionExplanationLabel(
                PlasticLocalization.Name.BringChangesExplanation.GetString());
            mBringChangesExplanationLabel.SetEnabled(mbCanBringPendingChanges);

            mDiscardChangesRadioButton = CreateOptionRadioButton(
                PlasticLocalization.Name.DiscardLocalChangesButton.GetString());
            mDiscardChangesRadioButton.style.marginTop = OPTIONS_SPACING;

            mDiscardChangesExplanationLabel = CreateOptionExplanationLabel(
                PlasticLocalization.Name.DiscardLocalChangesExplanation.GetString());

            mOverwriteWarningLabel = new Label(
                PlasticLocalization.Name.OverwriteExistingShelvesWarning.GetString());
            mOverwriteWarningLabel.style.fontSize = UnityStyles.MODAL_FONT_SIZE;
            mOverwriteWarningLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            mOverwriteWarningLabel.style.whiteSpace = WhiteSpace.Normal;
            mOverwriteWarningLabel.style.marginLeft = ControlBuilder.Margin.DIALOG_LABEL_INDENT;
            mOverwriteWarningLabel.style.marginBottom = OVERWRITE_WARNING_BOTTOM_MARGIN;
            mOverwriteWarningLabel.style.display = mbWarnOverwriteExistingShelves ?
                DisplayStyle.Flex : DisplayStyle.None;

            AddComponents(
                CreateOptionsGroupBox(
                    mLeaveChangesRadioButton,
                    mLeaveChangesExplanationLabel,
                    mBringChangesRadioButton,
                    mBringChangesExplanationLabel,
                    mDiscardChangesRadioButton,
                    mDiscardChangesExplanationLabel),
                mOverwriteWarningLabel);

            mSwitchButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.SwitchButton.GetString(),
                SwitchButton_Clicked);

            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(),
                CancelButtonAction);

            AddButtons(mSwitchButton, mCancelButton);

            mLeaveChangesRadioButton.RegisterValueChangedCallback(
                LeaveChangesRadioButton_ValueChanged);

            mLeaveChangesRadioButton.schedule.Execute(mLeaveChangesRadioButton.Focus);
        }

        void OnDisable()
        {
            if (mLeaveChangesRadioButton == null)
                return;

            mLeaveChangesRadioButton.UnregisterValueChangedCallback(
                LeaveChangesRadioButton_ValueChanged);
        }

        void LeaveChangesRadioButton_ValueChanged(ChangeEvent<bool> e)
        {
            mOverwriteWarningLabel.style.visibility = e.newValue ?
                Visibility.Visible : Visibility.Hidden;
        }

        void SwitchButton_Clicked()
        {
            if (mbWarnOverwriteExistingShelves &&
                mLeaveChangesRadioButton.value &&
                !AskForOverwriteConfirmation())
                return;

            if (mDiscardChangesRadioButton.value &&
                !AskForDiscardLocalChangesConfirmation())
                return;

            mShelvePendingChangesAction = GetSelectedAction();

            OkButtonAction();
        }

        ShelvePendingChangesAction GetSelectedAction()
        {
            if (mLeaveChangesRadioButton.value)
                return ShelvePendingChangesAction.ShelvePendingChanges;

            if (mDiscardChangesRadioButton.value)
                return ShelvePendingChangesAction.DiscardPendingChanges;

            return ShelvePendingChangesAction.BringPendingChanges;
        }

        static bool AskForDiscardLocalChangesConfirmation()
        {
            return GuiMessage.ShowQuestion(
                PlasticLocalization.Name.DiscardLocalChangesDialogTitle.GetString(),
                PlasticLocalization.Name.DiscardLocalChangesDialogMessage.GetString(),
                PlasticLocalization.Name.DiscardButton.GetString(),
                PlasticLocalization.Name.CancelButton.GetString(),
                null) == GuiMessage.GuiMessageResponseButton.Positive;
        }

        static bool AskForOverwriteConfirmation()
        {
            return GuiMessage.ShowQuestion(
                PlasticLocalization.Name.OverwriteShelveDialogTitle.GetString(),
                PlasticLocalization.Name.OverwriteShelveDialogMessage.GetString(),
                PlasticLocalization.Name.OverwriteShelveDialogOverwriteButton.GetString(),
                PlasticLocalization.Name.CancelButton.GetString(),
                null) == GuiMessage.GuiMessageResponseButton.Positive;
        }

        static RadioButton CreateOptionRadioButton(string text)
        {
            RadioButton result = new RadioButton();
            result.text = text;
            result.style.marginLeft = OPTION_RADIO_LEFT_MARGIN;
            result.style.marginRight = 0;
            result.style.fontSize = UnityStyles.MODAL_FONT_SIZE;
            result.style.unityFontStyleAndWeight = FontStyle.Bold;

            result.Q(className: BaseField<bool>.inputUssClassName).style.flexShrink = 1;

            Label textLabel = result.Q<Label>(className: RadioButton.textUssClassName);
            textLabel.style.whiteSpace = WhiteSpace.Normal;
            textLabel.style.flexShrink = 1;
            textLabel.style.color = UnityStyles.Colors.DefaultText;
            return result;
        }

        static Label CreateOptionExplanationLabel(string text)
        {
            Label result = new Label(text);
            result.style.marginLeft = OPTION_EXPLANATION_INDENT;
            result.style.marginTop = OPTION_EXPLANATION_TOP_MARGIN;
            result.style.fontSize = UnityStyles.MODAL_FONT_SIZE;
            result.style.whiteSpace = WhiteSpace.Normal;
            return result;
        }

        static GroupBox CreateOptionsGroupBox(params VisualElement[] children)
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

        RadioButton mLeaveChangesRadioButton;
        RadioButton mBringChangesRadioButton;
        RadioButton mDiscardChangesRadioButton;
        Label mLeaveChangesExplanationLabel;
        Label mBringChangesExplanationLabel;
        Label mDiscardChangesExplanationLabel;
        Label mOverwriteWarningLabel;
        Button mSwitchButton;
        Button mCancelButton;

        string mSrcObject;
        string mDstObject;
        bool mbCanBringPendingChanges;
        bool mbWarnOverwriteExistingShelves;
        ShelvePendingChangesAction mShelvePendingChangesAction;

        const float DIALOG_WIDTH = 600f;
        const float OPTIONS_SPACING = 18f;
        const float OPTION_RADIO_LEFT_MARGIN = 5f;
        const float OPTION_EXPLANATION_INDENT = 24f;
        const float OPTION_EXPLANATION_TOP_MARGIN = 4f;
        const float OVERWRITE_WARNING_BOTTOM_MARGIN = 2f;
    }
}
