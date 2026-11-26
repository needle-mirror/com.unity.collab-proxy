using System.IO;

using UnityEditor;
using UnityEngine.UIElements;

using PlasticGui;
using PlasticGui.WorkspaceWindow;
using PlasticGui.WorkspaceWindow.Diff;
using Unity.PlasticSCM.Editor.AssetUtils;
using Unity.PlasticSCM.Editor.UI;
using Unity.PlasticSCM.Editor.UI.UIElements;

using PlasticDialog = Unity.PlasticSCM.Editor.UI.UIElements.PlasticDialog;

namespace Unity.PlasticSCM.Editor.Views.Diff.Dialogs
{
    internal class GetRestorePathDialog : PlasticDialog
    {
        internal Label RestorePathLabel { get { return mRestorePathLabel; } }
        internal BrowseTextField RestorePathField { get { return mRestorePathField; } }
        internal Button OkButton { get { return mOkButton; } }
        internal Button SkipButton { get { return mSkipButton; } }
        internal Button CancelButton { get { return mCancelButton; } }
        internal ProgressControlsForDialogs ProgressControls { get { return mProgressControls; } }

        internal static GetRestorePathData GetRestorePath(
            string wkPath,
            string restorePath,
            string explanation,
            bool isDirectory,
            bool showSkipButton,
            EditorWindow parentWindow)
        {
            GetRestorePathDialog dialog = Create(
                wkPath,
                GetProposedRestorePath.For(restorePath),
                explanation,
                isDirectory,
                showSkipButton,
                new EditorSavePanels());

            ResponseType dialogResult = dialog.ShowModal(parentWindow);

            GetRestorePathData result = dialog.GetRestorePathResult();

            result.Result = GetRestorePathResultType(dialogResult);
            return result;
        }

        internal static GetRestorePathDialog Create(
            string wkPath,
            string restorePath,
            string explanation,
            bool isDirectory,
            bool showSkipButton,
            ISavePanels savePanels)
        {
            GetRestorePathDialog instance = CreateInstance<GetRestorePathDialog>();
            instance.mWkPath = wkPath;
            instance.mRestorePath = restorePath;
            instance.mExplanation = explanation;
            instance.mbIsDirectory = isDirectory;
            instance.mbShowSkipButton = showSkipButton;
            instance.mSavePanels = savePanels;
            return instance;
        }

        protected override string GetTitle()
        {
            return PlasticLocalization.GetString(
                PlasticLocalization.Name.EnterRestorePathFormTitle);
        }

        protected override void BuildComponents()
        {
            if (!string.IsNullOrEmpty(mExplanation))
                SetExplanation(mExplanation);

            mRestorePathLabel = new Label(PlasticLocalization.GetString(
                PlasticLocalization.Name.EnterRestorePathFormTextBoxExplanation));
            mRestorePathLabel.style.marginLeft = ControlBuilder.Margin.DIALOG_LABEL_INDENT;

            mRestorePathField = ControlBuilder.TextField.CreateBrowseTextField(
                ChooseTargetRestorePath);
            mRestorePathField.TextField.value = mRestorePath;

            AddComponents(mRestorePathLabel, mRestorePathField);

            mOkButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.OkButton.GetString(), OkButton_Click);

            if (mbShowSkipButton)
            {
                mSkipButton = ControlBuilder.Button.CreateButton(
                    PlasticLocalization.Name.SkipRestoreButton.GetString(), SkipButton_Click);
            }

            mCancelButton = ControlBuilder.Button.CreateButton(
                PlasticLocalization.Name.CancelButton.GetString(), CancelButtonAction);

            AddButtons(mOkButton, mSkipButton, mCancelButton);

            mProgressControls = new ProgressControlsForDialogs(
                new VisualElement[] { mOkButton, mSkipButton, mCancelButton },
                ProgressControlsForDialogs.StatusDisplay.HelpBox);

            mProgressControls.style.minHeight = ProgressControlsForDialogs.HELP_BOX_MIN_HEIGHT;

            AddFillPanelInButtonsArea(mProgressControls);
        }

        void OnDisable()
        {
            if (mRestorePathField == null)
                return;

            mRestorePathField.OnDisable();
        }

        string ChooseTargetRestorePath(string restorePath)
        {
            return mbIsDirectory ?
                DoOpenFolderPanel(mSavePanels, restorePath) :
                DoOpenFilePanel(mSavePanels, restorePath);
        }

        void OkButton_Click()
        {
            GetRestorePathValidation.Validation(
                mWkPath, GetRestorePathResult(),
                this, mProgressControls);
        }

        void SkipButton_Click()
        {
            CloseButtonAction();
        }

        GetRestorePathData GetRestorePathResult()
        {
            return new GetRestorePathData(mRestorePathField.TextField.value);
        }

        static string DoOpenFolderPanel(ISavePanels savePanels, string actualPath)
        {
            string parentDirectory = null;
            string directoryName = null;

            if (!string.IsNullOrEmpty(actualPath))
            {
                parentDirectory = Path.GetDirectoryName(actualPath);
                directoryName = Path.GetFileName(actualPath);
            }

            string result = savePanels.SaveFolderPanel(
                PlasticLocalization.GetString(PlasticLocalization.Name.SelectPathToRestore),
                parentDirectory,
                directoryName);

            if (string.IsNullOrEmpty(result))
                return actualPath;

            return AssetsPath.GetFullPath.ForPath(result);
        }

        static string DoOpenFilePanel(ISavePanels savePanels, string actualPath)
        {
            string parentDirectory = null;
            string fileName = null;
            string extension = null;

            if (!string.IsNullOrEmpty(actualPath))
            {
                parentDirectory = Path.GetDirectoryName(actualPath);
                fileName = Path.GetFileName(actualPath);
                extension = Path.GetExtension(actualPath);
            }

            string result = savePanels.SaveFilePanel(
                PlasticLocalization.GetString(PlasticLocalization.Name.SelectPathToRestore),
                parentDirectory,
                fileName,
                extension);

            if (string.IsNullOrEmpty(result))
                return actualPath;

            return AssetsPath.GetFullPath.ForPath(result);
        }

        static GetRestorePathData.ResultType GetRestorePathResultType(
            ResponseType dialogResult)
        {
            switch (dialogResult)
            {
                case ResponseType.None:
                    return GetRestorePathData.ResultType.Skip;
                case ResponseType.Ok:
                    return GetRestorePathData.ResultType.OK;
                case ResponseType.Cancel:
                    return GetRestorePathData.ResultType.Cancel;
            }

            return GetRestorePathData.ResultType.Cancel;
        }

        Label mRestorePathLabel;
        BrowseTextField mRestorePathField;
        Button mOkButton;
        Button mSkipButton;
        Button mCancelButton;
        ProgressControlsForDialogs mProgressControls;

        bool mbIsDirectory;
        bool mbShowSkipButton;
        string mExplanation = string.Empty;
        string mRestorePath = string.Empty;
        string mWkPath = string.Empty;
        ISavePanels mSavePanels;
    }
}
