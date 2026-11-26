using System;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.Client.Common.EventTracking;
using Codice.CM.Common;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views
{
    internal class EnableSwitchAndShelveFeature :
        SwitchAndShelve.IEnableSwitchAndShelveFeatureDialog
    {
        internal EnableSwitchAndShelveFeature(RepositorySpec repSpec, EditorWindow window)
            : this(repSpec, () => window)
        {
        }

        internal EnableSwitchAndShelveFeature(
            RepositorySpec repSpec,
            IGetUVCSWindow window)
            : this(repSpec, window.Get)
        {
        }

        EnableSwitchAndShelveFeature(
            RepositorySpec repSpec,
            Func<EditorWindow> windowFunc)
        {
            mRepSpec = repSpec;
            mWindowFunc = windowFunc;
        }

        bool SwitchAndShelve.IEnableSwitchAndShelveFeatureDialog.Show()
        {
            bool result = false;

            GUIActionRunner.RunGUIAction(() =>
            {
                result = EnableSwitchAndShelveFeatureDialog.Show(mRepSpec, mWindowFunc());
            });

            return result;
        }

        readonly Func<EditorWindow> mWindowFunc;
        readonly RepositorySpec mRepSpec;
    }

    internal class EnableSwitchAndShelveFeatureDialog : PlasticDialog
    {
        internal Label LeaveChangesLabel { get { return mLeaveChangesLabel; } }
        internal Label BringChangesLabel { get { return mBringChangesLabel; } }
        internal Label QuestionLabel { get { return mQuestionLabel; } }
        internal Button YesButton { get { return mYesButton; } }
        internal Button NotNowButton { get { return mNotNowButton; } }

        internal static bool Show(RepositorySpec repSpec, EditorWindow window)
        {
            EnableSwitchAndShelveFeatureDialog dialog = Create(repSpec);
            return dialog.ShowModal(window) == ResponseType.Ok;
        }

        internal static EnableSwitchAndShelveFeatureDialog Create(RepositorySpec repSpec)
        {
            EnableSwitchAndShelveFeatureDialog dialog =
                CreateInstance<EnableSwitchAndShelveFeatureDialog>();
            dialog.mRepSpec = repSpec;
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.Name.EnableSwitchAndShelveTitle.GetString();
        }

        protected override void BuildComponents()
        {
            SetExplanation(PlasticLocalization.Name.EnableSwitchAndShelveMessage.GetString());

            mLeaveChangesLabel = CreateParagraph(
                PlasticLocalization.Name.EnableSwitchAndShelveLeaveChangesTitle,
                PlasticLocalization.Name.EnableSwitchAndShelveLeaveChangesDescription);

            mBringChangesLabel = CreateParagraph(
                PlasticLocalization.Name.EnableSwitchAndShelveBringChangesTitle,
                PlasticLocalization.Name.EnableSwitchAndShelveBringChangesDescription);

            VisualElement optionsPanel = EntriesPacker.CreateVPanel(
                mLeaveChangesLabel, mBringChangesLabel);
            optionsPanel.style.marginLeft = OPTIONS_INDENT;
            optionsPanel.style.marginTop = OPTIONS_TOP_MARGIN;
            mBringChangesLabel.style.marginBottom = OPTIONS_BOTTOM_MARGIN;

            mQuestionLabel = CreateParagraph(
                PlasticLocalization.Name.EnableSwitchAndShelveQuestionStart,
                PlasticLocalization.Name.EnableSwitchAndShelveQuestionEnd);

            AddComponents(optionsPanel, mQuestionLabel);

            mYesButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.EnableSwitchAndShelveYesEnableItLowerCase.GetString(),
                YesButton_Clicked);

            mNotNowButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.EnableSwitchAndShelveNotNow.GetString(),
                NotNowButton_Clicked);

            AddButtons(mYesButton, mNotNowButton);
        }

        void YesButton_Clicked()
        {
            TrackFeatureUseEvent.For(
                mRepSpec,
                TrackFeatureUseEvent.Features.SwitchAndShelve.EnableFeatureYes);

            OkButtonAction();
        }

        void NotNowButton_Clicked()
        {
            TrackFeatureUseEvent.For(
                mRepSpec,
                TrackFeatureUseEvent.Features.SwitchAndShelve.EnableFeatureNo);

            CancelButtonAction();
        }

        static Label CreateParagraph(
            PlasticLocalization.Name firstPart, PlasticLocalization.Name secondPart)
        {
            return ControlBuilder.Label.CreateParagraphLabel(
                string.Concat(firstPart.GetString(), "\n", secondPart.GetString()));
        }

        Label mLeaveChangesLabel;
        Label mBringChangesLabel;
        Label mQuestionLabel;
        Button mYesButton;
        Button mNotNowButton;

        RepositorySpec mRepSpec;

        const float DIALOG_WIDTH = 600f;
        const float OPTIONS_INDENT = 20f;
        const float OPTIONS_TOP_MARGIN = 5f;
        const float OPTIONS_BOTTOM_MARGIN = 11f;
    }
}
