using System.Collections.Generic;

using UnityEditor;
using UnityEngine.UIElements;

using Codice.CM.Common;
using PlasticGui;

namespace Unity.PlasticSCM.Editor.UI.UIElements.Errors
{
    internal class ErrorsDialog : PlasticDialog
    {
        internal ErrorsPanel ErrorsPanel { get { return mErrorsPanel; } }
        internal Button CloseButton { get { return mCloseButton; } }

        internal static void ShowDialog(
            string title,
            string explanation,
            List<ErrorMessage> errors,
            EditorWindow parentWindow)
        {
            ErrorsDialog dialog = Create(title, explanation, errors);
            dialog.ShowModal(parentWindow);
        }

        internal static ErrorsDialog Create(
            string title,
            string explanation,
            List<ErrorMessage> errors)
        {
            ErrorsDialog dialog = CreateInstance<ErrorsDialog>();
            dialog.mTitle = title;
            dialog.mExplanation = explanation;
            dialog.mErrors = errors;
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

            mErrorsPanel = ErrorsPanel.BuildForErrorsDialog();
            mErrorsPanel.style.height = ERRORS_PANEL_HEIGHT;
            AddComponents(mErrorsPanel);
            mErrorsPanel.Fill(mErrors);

            mCloseButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CloseButton.GetString(), CancelButtonAction);

            AddButtons(positiveButton: null, neutralButton: null, negativeButton: mCloseButton);

            mErrorsPanel.Table.schedule.Execute(mErrorsPanel.Table.FocusTable);
        }

        void OnDisable()
        {
            if (mErrorsPanel == null)
                return;

            mErrorsPanel.OnDisable();
        }

        ErrorsPanel mErrorsPanel;
        Button mCloseButton;

        string mTitle;
        string mExplanation;
        List<ErrorMessage> mErrors;

        const float DIALOG_WIDTH = 810f;
        const float ERRORS_PANEL_HEIGHT = 258f;
    }
}
