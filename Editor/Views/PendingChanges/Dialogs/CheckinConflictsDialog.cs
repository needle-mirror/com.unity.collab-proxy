using System;
using System.Collections.Generic;
using System.Text;

using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Codice.CM.Common.Checkin.Partial;
using PlasticGui;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.PendingChanges.Dialogs
{
    internal class CheckinConflictsDialog : PlasticDialog
    {
        internal Label ConflictsTitleLabel { get { return mConflictsTitleLabel; } }
        internal ScrollView ConflictsScrollView { get { return mConflictsScrollView; } }
        internal Label ConflictsLabel { get { return mConflictsLabel; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button CancelButton { get { return mCancelButton; } }

        internal static ResponseType Show(
            IList<CheckinConflict> conflicts,
            PlasticLocalization.Name dialogTitle,
            PlasticLocalization.Name dialogExplanation,
            PlasticLocalization.Name okButtonCaption,
            EditorWindow parentWindow)
        {
            CheckinConflictsDialog dialog = Create(
                conflicts, dialogTitle, dialogExplanation, okButtonCaption);

            return dialog.ShowModal(parentWindow);
        }

        internal static CheckinConflictsDialog Create(
            IList<CheckinConflict> conflicts,
            PlasticLocalization.Name dialogTitle,
            PlasticLocalization.Name dialogExplanation,
            PlasticLocalization.Name okButtonCaption)
        {
            CheckinConflictsDialog dialog = CreateInstance<CheckinConflictsDialog>();
            dialog.mDialogTitle = dialogTitle.GetString();
            dialog.mDialogExplanation = dialogExplanation.GetString();
            dialog.mConflictsText = GetConflictsText(conflicts);
            dialog.mOkButtonText = okButtonCaption.GetString();
            return dialog;
        }

        protected override float DefaultWidth
        {
            get { return DIALOG_WIDTH; }
        }

        protected override string GetTitle()
        {
            return mDialogTitle;
        }

        protected override void BuildComponents()
        {
            SetExplanation(mDialogExplanation);

            AddComponents(CreateConflictsTitle(), CreateConflictsBox());

            mOkButton = ControlBuilder.Button.CreateButton(mOkButtonText, OkButtonAction);
            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mOkButton, mCancelButton);
        }

        VisualElement CreateConflictsTitle()
        {
            mConflictsTitleLabel = new Label(PlasticLocalization.Name.ItemColumn.GetString());
            mConflictsTitleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            mConflictsTitleLabel.style.fontSize = UnityStyles.MODAL_FONT_SIZE;
            mConflictsTitleLabel.style.marginLeft = ControlBuilder.Margin.DIALOG_LABEL_INDENT;

            return mConflictsTitleLabel;
        }

        VisualElement CreateConflictsBox()
        {
            mConflictsLabel = new Label(mConflictsText);
            mConflictsLabel.style.whiteSpace = WhiteSpace.Normal;
            mConflictsLabel.style.paddingLeft = CONFLICTS_TEXT_LEFT_PADDING;

            mConflictsScrollView = new ScrollView(ScrollViewMode.Vertical);
            mConflictsScrollView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            mConflictsScrollView.style.flexGrow = 1;
            mConflictsScrollView.style.height = CONFLICTS_LIST_HEIGHT;
            mConflictsScrollView.Add(mConflictsLabel);

            VisualElement result = new VisualElement();
            result.AddToClassList(HelpBox.ussClassName);
            result.style.alignItems = Align.Stretch;
            result.style.marginTop = CONFLICTS_BOX_VERTICAL_MARGIN;
            result.style.marginBottom = CONFLICTS_BOX_VERTICAL_MARGIN;
            result.Add(mConflictsScrollView);

            return result;
        }

        static string GetConflictsText(IList<CheckinConflict> conflicts)
        {
            StringBuilder sb = new StringBuilder();

            foreach (CheckinConflict conflict in conflicts)
            {
                sb.AppendFormat(
                    "{0} {1}{2}",
                    conflict.Description,
                    conflict.ActionMessage,
                    Environment.NewLine);
            }

            return sb.ToString();
        }

        Label mConflictsTitleLabel;
        ScrollView mConflictsScrollView;
        Label mConflictsLabel;
        Button mOkButton;
        Button mCancelButton;

        string mDialogTitle;
        string mDialogExplanation;
        string mConflictsText;
        string mOkButtonText;

        const float DIALOG_WIDTH = 600f;
        const float CONFLICTS_LIST_HEIGHT = 199f;
        const float CONFLICTS_BOX_VERTICAL_MARGIN = 1f;
        const float CONFLICTS_TEXT_LEFT_PADDING = 9f;
    }
}
