using System;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.Client.Common;

using Codice.Client.Commands;
using PlasticGui;
using PlasticGui.WorkspaceWindow.Update;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views
{
    internal class ContinueWithPendingChangesQuestionerBuilder :
        SwitchController.IContinueWithPendingChangesQuestionerBuilder
    {
        internal ContinueWithPendingChangesQuestionerBuilder(
            IViewSwitcher viewSwitcher,
            EditorWindow parentWindow)
            : this(viewSwitcher, () => parentWindow)
        {
        }

        internal ContinueWithPendingChangesQuestionerBuilder(
            IViewSwitcher viewSwitcher,
            IGetUVCSWindow parentWindow)
            : this(viewSwitcher, parentWindow.Get)
        {
        }

        ContinueWithPendingChangesQuestionerBuilder(
            IViewSwitcher viewSwitcher,
            Func<EditorWindow> parentWindowFunc)
        {
            mViewSwitcher = viewSwitcher;
            mParentWindowFunc = parentWindowFunc;
        }

        public IContinueWithPendingChangesQuestioner Get(string title, string explanation)
        {
            return new ContinueWithPendingChangesQuestioner(
                title,
                explanation,
                mViewSwitcher,
                mParentWindowFunc());
        }

        IViewSwitcher mViewSwitcher;
        readonly Func<EditorWindow> mParentWindowFunc;
    }

    internal class ContinueWithPendingChangesQuestioner : IContinueWithPendingChangesQuestioner
    {
        internal ContinueWithPendingChangesQuestioner(
            string title,
            string explanation,
            IViewSwitcher viewSwitcher,
            EditorWindow parentWindow)
        {
            mTitle = title;
            mExplanation = explanation;
            mViewSwitcher = viewSwitcher;
            mParentWindow = parentWindow;
        }

        public bool ContinueWithPendingChanges()
        {
            bool result = false;

            GUIActionRunner.RunGUIAction(() =>
            {
                result = ConfirmContinueWithPendingChangesDialog.ConfirmContinue(
                    mTitle,
                    mExplanation,
                    mViewSwitcher,
                    mParentWindow);
            });

            return result;
        }

        string mTitle;
        string mExplanation;
        IViewSwitcher mViewSwitcher;
        EditorWindow mParentWindow;
    }

    internal class ConfirmContinueWithPendingChangesDialog : PlasticDialog
    {
        internal Toggle DontShowAgainToggle { get { return mDontShowAgainToggle; } }
        internal Button ContinueButton { get { return mContinueButton; } }
        internal Button CancelAndViewPendingChangesButton
        {
            get { return mCancelAndViewPendingChangesButton; }
        }
        internal Button CancelButton { get { return mCancelButton; } }

        internal static bool ConfirmContinue(
            string title,
            string explanation,
            IViewSwitcher viewSwitcher,
            EditorWindow parentWindow)
        {
            ConfirmContinueWithPendingChangesDialog dialog = Create(
                title,
                explanation,
                viewSwitcher);

            if (dialog.ShowModal(parentWindow) != ResponseType.Ok)
                return false;

            if (dialog.mDontShowAgainToggle.value)
                SavePreference();

            return true;
        }

        internal static ConfirmContinueWithPendingChangesDialog Create(
            string title,
            string explanation,
            IViewSwitcher viewSwitcher)
        {
            ConfirmContinueWithPendingChangesDialog dialog =
                CreateInstance<ConfirmContinueWithPendingChangesDialog>();
            dialog.mTitle = title;
            dialog.mExplanation = explanation;
            dialog.mViewSwitcher = viewSwitcher;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return mTitle;
        }

        protected override void BuildComponents()
        {
            SetExplanation(mExplanation);

            mDontShowAgainToggle = new Toggle();
            mDontShowAgainToggle.text =
                PlasticLocalization.Name.SwitchToConfirmationCheckButton.GetString();
            mDontShowAgainToggle.style.alignSelf = Align.FlexEnd;
            mDontShowAgainToggle.style.unityFontStyleAndWeight = FontStyle.Bold;
            mDontShowAgainToggle.style.fontSize = UnityStyles.MODAL_FONT_SIZE;
            mDontShowAgainToggle.style.marginRight = DONT_SHOW_AGAIN_RIGHT_MARGIN;
            mDontShowAgainToggle.style.marginBottom = ControlBuilder.Margin.DIALOG_TOGGLE_BOTTOM;

            AddComponents(mDontShowAgainToggle);

            mContinueButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.SwitchToConfirmationContinueButton.GetString(),
                OkButtonAction);

            mCancelAndViewPendingChangesButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.SwitchToConfirmationCancelViewChangesButton.GetString(),
                CancelAndViewPendingChangesButton_Clicked);

            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(),
                CancelButtonAction);

            AddButtons(mContinueButton, mCancelAndViewPendingChangesButton, mCancelButton);

            mDontShowAgainToggle.schedule.Execute(mDontShowAgainToggle.Focus);
        }

        void CancelAndViewPendingChangesButton_Clicked()
        {
            mViewSwitcher.ShowPendingChanges();
            CancelButtonAction();
        }

        static void SavePreference()
        {
            ClientConfigData data = ClientConfig.Get().GetClientConfigData();
            data.SetPendingChangesOnSwitchAction(UserAction.None);
            ClientConfig.Get().Save(data);
        }

        Toggle mDontShowAgainToggle;
        Button mContinueButton;
        Button mCancelAndViewPendingChangesButton;
        Button mCancelButton;

        string mTitle;
        string mExplanation;
        IViewSwitcher mViewSwitcher;

        const float DIALOG_WIDTH = 500f;
        const float DONT_SHOW_AGAIN_RIGHT_MARGIN = 10f;
    }
}
